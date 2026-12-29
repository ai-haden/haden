# ROBOT17 Bluetooth Connection

ROBOT17 is the paired LEGO NXT brick used by this repository.

This guide is for agents and operators working with the physical robot. Follow
the repository's `AGENTS.md` rules before changing code.

| Setting | Value |
| --- | --- |
| Bluetooth address | `00:16:53:17:9B:47` |
| Bluetooth service | Serial Port Profile (SPP) |
| RFCOMM channel | `1` |

## Battery sanity check

ROBOT17 uses a rechargeable lithium battery pack. Voltage alone does not
provide a reliable charge percentage without a calibrated discharge curve.

Query the NXT directly using Python's Bluetooth RFCOMM socket. This does not
require `sudo` or creation of a `/dev/rfcomm*` device.

```bash
python3 -c "import socket; s=socket.socket(socket.AF_BLUETOOTH,socket.SOCK_STREAM,socket.BTPROTO_RFCOMM); s.settimeout(10); s.connect(('00:16:53:17:9B:47',1)); s.sendall(bytes((2,0,0,11))); data=s.recv(64); print(data.hex()); s.close()"
```

The request payload is the NXT direct-command frame for `GetBatteryLevel`
(`0x0B`). A successful response has this form:

```text
05 00 02 0b 00 LL HH
```

- `05 00`: little-endian response payload length
- `02 0b 00`: reply, `GetBatteryLevel`, success
- `LL HH`: little-endian battery voltage in millivolts

Example result recorded during the connection check:

```text
0500020b008220
```

This decodes to `0x2082`, or **8,322 mV (8.322 V)**.

The brick must already be paired with the host before running the query.

## Repeatable connection and SDK workflow

1. Make sure Haden is powered on and paired. Use the battery query above as a
   connection check; close that connection before starting another RFCOMM
   session. Bluetooth socket access may require an approved sandbox escalation.
   A charging voltage is not a reliable battery percentage.
2. The SDK's `NxtBrickClient(string)` uses a serial device. If a usable
   `/dev/rfcomm0` is already available, run:

   ```bash
   dotnet run --project Haden.HardwareSmoke/Haden.HardwareSmoke.csproj -- /dev/rfcomm0
   ```

   This default smoke mode queries the battery and also sends best-effort
   motor-off commands. The documented host setup in `NXTRobot Setup.md` uses
   `sudo rfcomm connect /dev/rfcomm0 00:16:53:17:9B:47 1`; it stays running
   while connected. Sudo may require the user's password, and device creation
   and access depend on host permissions. Do not release an existing binding
   without checking whether it is in use.
3. If Bluetooth sockets are available but the host cannot provide an RFCOMM
   device, a temporary pseudoterminal bridge can expose the paired Bluetooth
   socket to the existing SDK. The following bridge was used successfully on
   this host. It opens one connection, starts the actual hardware program in
   the current terminal, and closes the socket and pseudoterminal on exit:

   ```bash
   cat > /tmp/haden-calibration-bridge.py <<'PY'
   import os, pty, select, socket, subprocess, threading

   sock = socket.socket(socket.AF_BLUETOOTH, socket.SOCK_STREAM, socket.BTPROTO_RFCOMM)
   sock.settimeout(10)
   sock.connect(('00:16:53:17:9B:47', 1))
   sock.settimeout(None)
   master, slave = pty.openpty()

   def bridge():
       try:
           while True:
               ready, _, _ = select.select([master, sock], [], [])
               if master in ready:
                   data = os.read(master, 4096)
                   if not data:
                       break
                   sock.sendall(data)
               if sock in ready:
                   data = sock.recv(4096)
                   if not data:
                       break
                   os.write(master, data)
       except OSError:
           pass

   threading.Thread(target=bridge, daemon=True).start()
   try:
       result = subprocess.run([
           'dotnet', 'Haden.HardwareSmoke/bin/Debug/net10.0/Haden.HardwareSmoke.dll',
           '--home-scan-head', os.ttyname(slave)
       ])
       raise SystemExit(result.returncode)
   finally:
       sock.close()
       os.close(master)
       os.close(slave)
   PY
   dotnet build Haden.HardwareSmoke/Haden.HardwareSmoke.csproj --no-restore -m:1
   python3 /tmp/haden-calibration-bridge.py
   ```

   Run from the repository root in an interactive terminal. If direct socket
   access is sandbox-blocked, request the appropriate escalation for the bridge
   command; do not bypass the approval mechanism. Rebuild before repeating
   after a code change. The bridge is temporary, not a repository dependency.

## Supervised scan calibration

With a serial device, start `dotnet run --project
Haden.HardwareSmoke/Haden.HardwareSmoke.csproj -- --home-scan-head /dev/rfcomm0`.
The bridge above starts the same mode. Keep a person watching the sensor and
give them time to report its position after each pulse. Commands are:

- `l` / `r`: one left / right motor A pulse, then an acknowledged stop.
- `L` / `R`: confirm the visually observed left / right stop; do not infer a
  stop from a stalled command.
- `q`: cancel without replacing the saved calibration.

Do not deliberately command the motor farther into a stop. Acknowledgements
and observed-count checks do not guarantee that the requested movement limit
will be honored; Bluetooth latency also affects motion. The calibration aborts
on an unacknowledged command, no measurable movement, wrong-direction movement,
excess rotation, or a motor that does not report idle. An abort needs diagnosis,
not repeated attempts to force the motor. The motor-off path is best effort;
keep a way to disconnect power.

The latest saved calibration was left `-5`, right `79`, travel `84`, midpoint
`37` motor degrees. A repeat stalled before the left stop, so the range was
**not independently confirmed**. `output/scan-range.json` stores the result;
its counts are not necessarily stable across restarts and are not the sensor's
physical viewing angle. Saved values currently do not constrain scan motion,
and `--seek-max-light` is disabled pending reliable movement limits.

## Observed hardware mapping

- Motor A is the light-sensor head: positive power moved right, negative moved
  left. It has mechanical stops. Use lower power than for the wheels.
- Motor B is the left wheel: positive power would turn the robot right when
  that wheel moves alone. Motor C is the right wheel: positive power would turn
  the robot left when that wheel moves alone. These were observed with the
  wheels supported off the floor; full floor turns are not yet calibrated.
- Touch sensor: input 1. Light sensor: input 3. See the `experiments/` notes
  for observations, limits, and incomplete tests.
