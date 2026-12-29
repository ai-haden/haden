using System;
using System.Collections.Generic;
using Haden.NxtSDK;
using NUnit.Framework;

namespace Haden.ConsoleTests
{
    [TestFixture]
    public class NxtSdkProtocolTests
    {
        [Test]
        public void ReadLightSensorValue_SendsExpectedCommandsAndParsesScaledValue()
        {
            var transport = new FakeTransport();
            transport.EnqueueReply(Packet(0x02, (byte)NxtCommand.SetInputMode, 0x00));
            transport.EnqueueReply(Packet(
                0x02,
                (byte)NxtCommand.GetInputValues,
                0x00,
                (byte)NxtSensorPort.Port3,
                0x01,
                0x01,
                (byte)NxtSensorType.LightInactive,
                (byte)NxtSensorMode.Percentage,
                0x34,
                0x12,
                0x78,
                0x56,
                0x19,
                0x00,
                0x00,
                0x00,
                0x00));

            var client = new NxtBrickClient(transport);
            client.Connect();

            int value = client.ReadLightSensorValue(NxtSensorPort.Port3, activeLight: false);

            Assert.That(value, Is.EqualTo(25));
            Assert.That(transport.Writes.Count, Is.EqualTo(2));

            byte[] setInputMode = transport.Writes[0];
            Assert.That(setInputMode[2], Is.EqualTo(0x00));
            Assert.That(setInputMode[3], Is.EqualTo((byte)NxtCommand.SetInputMode));
            Assert.That(setInputMode[4], Is.EqualTo((byte)NxtSensorPort.Port3));

            byte[] getInput = transport.Writes[1];
            Assert.That(getInput[3], Is.EqualTo((byte)NxtCommand.GetInputValues));
        }

        [Test]
        public void ReadTouchSensorPressed_SendsSwitchBooleanInputModeAndParsesPress()
        {
            var transport = new FakeTransport();
            transport.EnqueueReply(Packet(0x02, (byte)NxtCommand.SetInputMode, 0x00));
            transport.EnqueueReply(Packet(
                0x02,
                (byte)NxtCommand.GetInputValues,
                0x00,
                (byte)NxtSensorPort.Port1,
                0x01,
                0x01,
                (byte)NxtSensorType.Switch,
                (byte)NxtSensorMode.Boolean,
                0x00,
                0x00,
                0x00,
                0x00,
                0x01,
                0x00,
                0x00,
                0x00,
                0x00));

            var client = new NxtBrickClient(transport);
            client.Connect();

            bool pressed = client.ReadTouchSensorPressed(NxtSensorPort.Port1);

            Assert.That(pressed, Is.True);
            Assert.That(transport.Writes.Count, Is.EqualTo(2));

            byte[] setInputMode = transport.Writes[0];
            Assert.That(setInputMode[4], Is.EqualTo((byte)NxtSensorPort.Port1));
            Assert.That(setInputMode[5], Is.EqualTo((byte)NxtSensorType.Switch));
            Assert.That(setInputMode[6], Is.EqualTo((byte)NxtSensorMode.Boolean));
        }

        [Test]
        public void TurnMotor_EncodesTachoLimitInLittleEndian()
        {
            var transport = new FakeTransport();
            var client = new NxtBrickClient(transport);
            client.Connect();

            client.TurnMotor(NxtMotorPort.PortA, speed: 20, degrees: 90);

            Assert.That(transport.Writes.Count, Is.EqualTo(1));
            byte[] message = transport.Writes[0];

            Assert.That(message[2], Is.EqualTo(0x80));
            Assert.That(message[3], Is.EqualTo((byte)NxtCommand.SetOutputState));
            Assert.That(message[4], Is.EqualTo((byte)NxtMotorPort.PortA));
            Assert.That(message[10], Is.EqualTo(0x5A));
            Assert.That(message[11], Is.EqualTo(0x00));
            Assert.That(message[12], Is.EqualTo(0x00));
            Assert.That(message[13], Is.EqualTo(0x00));
        }

        [Test]
        public void TurnMotor_WithReplyRequestsAndChecksAcknowledgement()
        {
            var transport = new FakeTransport();
            transport.EnqueueReply(Packet(0x02, (byte)NxtCommand.SetOutputState, 0x00));
            var client = new NxtBrickClient(transport);
            client.Connect();
            client.TurnMotor(NxtMotorPort.PortA, 22, 20, requireReply: true);
            Assert.That(transport.Writes[0][2], Is.EqualTo(0x00));
        }

        [Test]
        public void TurnMotor_WithReplyRejectsFailureStatus()
        {
            var transport = new FakeTransport();
            transport.EnqueueReply(Packet(0x02, (byte)NxtCommand.SetOutputState, 0xFF));
            var client = new NxtBrickClient(transport);
            client.Connect();
            Assert.Throws<NxtProtocolException>(() => client.TurnMotor(NxtMotorPort.PortA, 22, 20, requireReply: true));
        }

        [Test]
        public void SetBrickName_TruncatesTo14BytesAndSendsNoResponseCommand()
        {
            var transport = new FakeTransport();
            var client = new NxtBrickClient(transport);
            client.Connect();

            client.SetBrickName("ABCDEFGHIJKLMNOPQRSTUVWXYZ");

            Assert.That(transport.Writes.Count, Is.EqualTo(1));
            byte[] msg = transport.Writes[0];
            Assert.That(msg[2], Is.EqualTo(0x81));
            Assert.That(msg[3], Is.EqualTo((byte)NxtCommand.SetBrickName));
            string sent = System.Text.Encoding.ASCII.GetString(msg, 4, 14);
            Assert.That(sent, Is.EqualTo("ABCDEFGHIJKLMN"));
        }

        [Test]
        public void MessageWrite_Int_UsesLittleEndianPayload()
        {
            var transport = new FakeTransport();
            var client = new NxtBrickClient(transport);
            client.Connect();

            client.MessageWrite(mailbox: 1, value: 0x01020304);

            byte[] msg = transport.Writes[0];
            Assert.That(msg[2], Is.EqualTo(0x80));
            Assert.That(msg[3], Is.EqualTo((byte)NxtCommand.MessageWrite));
            Assert.That(msg[4], Is.EqualTo(0x01));
            Assert.That(msg[5], Is.EqualTo(0x05));
            Assert.That(msg[6], Is.EqualTo(0x04));
            Assert.That(msg[7], Is.EqualTo(0x03));
            Assert.That(msg[8], Is.EqualTo(0x02));
            Assert.That(msg[9], Is.EqualTo(0x01));
        }

        [Test]
        public void MessageReadString_ReturnsAsciiWithoutTrailingNull()
        {
            var transport = new FakeTransport();
            transport.EnqueueReply(Packet(
                0x02,
                (byte)NxtCommand.MessageRead,
                0x00,
                0x00,
                0x03,
                (byte)'O',
                (byte)'K',
                0x00));

            var client = new NxtBrickClient(transport);
            client.Connect();

            string value = client.MessageReadString(mailbox: 0);
            Assert.That(value, Is.EqualTo("OK"));
        }

        [Test]
        public void LsWrite_RejectsOutOfRangePayloadLength()
        {
            var transport = new FakeTransport();
            var client = new NxtBrickClient(transport);
            client.Connect();

            Assert.Throws<InvalidOperationException>(
                () => client.LsWrite(NxtSensorPort.Port1, new byte[0], 1));
            Assert.Throws<InvalidOperationException>(
                () => client.LsWrite(NxtSensorPort.Port1, new byte[17], 1));
        }

        [Test]
        public void I2CGetByte_WritesStatusPollAndReadsResult()
        {
            var transport = new FakeTransport();
            transport.EnqueueReply(Packet(0x02, (byte)NxtCommand.LsWrite, 0x00));
            transport.EnqueueReply(Packet(0x02, (byte)NxtCommand.LsGetStatus, 0x00, 0x01));
            transport.EnqueueReply(Packet(0x02, (byte)NxtCommand.LsRead, 0x00, 0x01, 0x2A));

            var client = new NxtBrickClient(transport);
            client.Connect();

            byte result = client.I2CGetByte(NxtSensorPort.Port4, 0x42);

            Assert.That(result, Is.EqualTo(0x2A));
            Assert.That(transport.Writes.Count, Is.EqualTo(3));
            Assert.That(transport.Writes[0][3], Is.EqualTo((byte)NxtCommand.LsWrite));
            Assert.That(transport.Writes[1][3], Is.EqualTo((byte)NxtCommand.LsGetStatus));
            Assert.That(transport.Writes[2][3], Is.EqualTo((byte)NxtCommand.LsRead));
        }

        [Test]
        public void ConnectWithRetry_RetriesUntilSuccess()
        {
            var transport = new FakeTransport { FailOpenAttempts = 2 };
            var client = new NxtBrickClient(transport);

            client.ConnectWithRetry(maxAttempts: 3, delayMs: 0);

            Assert.That(transport.OpenCalls, Is.EqualTo(3));
            Assert.That(client.IsConnected, Is.True);
        }

        [Test]
        public void ConnectWithRetry_ThrowsAfterMaxAttempts()
        {
            var transport = new FakeTransport { FailOpenAttempts = 5 };
            var client = new NxtBrickClient(transport);

            Assert.Throws<InvalidOperationException>(
                () => client.ConnectWithRetry(maxAttempts: 3, delayMs: 0));
            Assert.That(transport.OpenCalls, Is.EqualTo(3));
        }

        private static byte[] Packet(params byte[] payload)
        {
            var packet = new byte[payload.Length + 2];
            packet[0] = (byte)(payload.Length & 0xFF);
            packet[1] = (byte)((payload.Length >> 8) & 0xFF);
            Array.Copy(payload, 0, packet, 2, payload.Length);
            return packet;
        }

        private sealed class FakeTransport : INxtTransport
        {
            private readonly Queue<byte> _readBytes = new Queue<byte>();
            private int _remainingOpenFailures;

            public List<byte[]> Writes { get; } = new List<byte[]>();

            public bool IsOpen { get; private set; }

            public int ReadTimeout { get; set; }
            public int OpenCalls { get; private set; }

            public int FailOpenAttempts
            {
                get => _remainingOpenFailures;
                set => _remainingOpenFailures = value;
            }

            public void Open()
            {
                OpenCalls++;
                if (_remainingOpenFailures > 0)
                {
                    _remainingOpenFailures--;
                    throw new InvalidOperationException("Open failed for test.");
                }
                IsOpen = true;
            }

            public void Close()
            {
                IsOpen = false;
            }

            public void Write(byte[] buffer, int offset, int count)
            {
                var written = new byte[count];
                Array.Copy(buffer, offset, written, 0, count);
                Writes.Add(written);
            }

            public int ReadByte()
            {
                if (_readBytes.Count == 0)
                {
                    return -1;
                }

                return _readBytes.Dequeue();
            }

            public int Read(byte[] buffer, int offset, int count)
            {
                int read = 0;
                while (read < count && _readBytes.Count > 0)
                {
                    buffer[offset + read] = _readBytes.Dequeue();
                    read++;
                }

                return read;
            }

            public void EnqueueReply(byte[] framedPacket)
            {
                foreach (byte b in framedPacket)
                {
                    _readBytes.Enqueue(b);
                }
            }

            public void Dispose()
            {
                Close();
            }
        }
    }
}
