using System;
using System.IO;
using Haden.HardwareSmoke;
using NUnit.Framework;

namespace Haden.ConsoleTests
{
    [TestFixture]
    public class ScanRangeCalibrationTests
    {
        [Test]
        public void ConfirmedEndpointsRoundTripAndCalculateRange()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "range.json");
            try
            {
                var range = new ScanRangeCalibration { LeftMotorCount = -12, RightMotorCount = 78, MotorPort = 0, RecordedUtc = DateTime.UtcNow };
                range.Save(path);
                var loaded = ScanRangeCalibration.Load(path);
                Assert.That(loaded.Travel, Is.EqualTo(90));
                Assert.That(loaded.Midpoint, Is.EqualTo(33));
            }
            finally { Directory.Delete(Path.GetDirectoryName(path), true); }
        }

        [TestCase(10, 10)]
        [TestCase(100, 0)]
        [TestCase(-5000, 100)]
        public void RejectsUnusableEndpoints(int left, int right)
        {
            var range = new ScanRangeCalibration { LeftMotorCount = left, RightMotorCount = right, MotorPort = 0 };
            Assert.Throws<InvalidDataException>(() => range.Validate());
        }

        [Test]
        public void PulseAssessmentRejectsStallWrongDirectionAndOvershoot()
        {
            Assert.That(ScanPulseAssessment.Problem(0, 0, 1, 20), Does.Contain("No measurable"));
            Assert.That(ScanPulseAssessment.Problem(0, -5, 1, 20), Does.Contain("opposite"));
            Assert.That(ScanPulseAssessment.Problem(0, 40, 1, 20), Does.Contain("exceeded"));
            Assert.That(ScanPulseAssessment.Problem(0, 15, 1, 20), Is.Null);
        }
    }
}
