# Experiment 03: Individual motor response

- **Date planned:** 2026-12-29, 16:27 CET (Europe/Amsterdam)
- **Robot:** Haden (ROBOT17), LEGO NXT
- **Status:** In progress.

## What we are testing

Whether each motor responds independently to a brief, low-power command, stops
afterward, and turns in the direction we expect. The project defaults assign
the scan head to motor A, the left wheel to B, and the right wheel to C; these
assignments need physical confirmation.

## Setup

Disconnect the charger and support Haden securely with both wheels off the
surface. Give the scan head room to move and check that it is not against a
mechanical stop. Keep hands, cables, and obstructions clear. Have a way to
disconnect power if needed; the software all-stop command requires Bluetooth.

## Procedure

1. Confirm Bluetooth communication and that Haden is safely supported.
2. Briefly run motor B at low power, then stop it. Observe which wheel moves
   and its direction.
3. Repeat for motor C, then for motor A, one motor at a time. Stop immediately
   if movement is obstructed or unexpected.
4. Record the commanded direction, observed part and direction, and whether
   each motor stops. Do not infer direction from a command alone.

## Expected result

Only the selected motor moves during each pulse and stops afterward. B and C
move the left and right wheels respectively, and A moves the scan head. The
observed directions establish how command polarity maps to physical movement.

## Results

Motor B received a positive power 15 command with a 20-degree tacho limit, then
an off command after 0.7 seconds. The reported rotation count was 1 degree both
before and after; the subsequent output state reported zero power and idle.
The observer reported no movement. A second pulse at positive power 25 with
the same 20-degree limit was followed by an off command after 1 second. The
reported rotation count again remained at 1 degree and the subsequent output
state reported zero power and idle. The observer also reported no movement on
the second pulse. Motors A and C have not been tested.

The motor B test is inconclusive: no movement was observed, but these results do
not identify whether the cause is the connection, motor, command, or test power.
Pause further motor pulses until the setup and command are checked.

Power review: the SDK accepts speeds from -100 to 100; these pulses used +15
and +25. The hardware program's default wheel base power is 35. The pulses
also differed from the SDK's `TurnMotor` command: they used unregulated motor
mode, while `TurnMotor` enables speed regulation. This difference is a possible
factor and should be checked before interpreting the result as a power issue.

Follow-up using the existing SDK `TurnMotor` method: motor B was commanded at
power +35 with a 20-degree limit, then sent the project's idle/off settings
after 1 second. Its reported rotation count increased from 1 to 80 degrees
(+79 degrees); afterward it reported power 0 and idle. The reported movement
exceeded the requested limit, so do not assume the limit was enforced. The
observer confirmed that the left wheel moved in the direction that would turn
Haden to the right on the floor.

Motor C follow-up: the SDK `TurnMotor` method was used at power +35 with a
20-degree requested limit, followed by idle/off after a 250 ms host-side delay.
The reported rotation count changed from 4 to 72 degrees (+68 degrees), again
exceeding the requested limit. The subsequent state reported zero power and
idle. The observer confirmed that the right wheel moved; its direction remains
unconfirmed. Motor A has not been tested; keep it paused while the limit
behavior is unresolved.

A repeated motor C pulse with the same settings reported rotation 94 degrees
both before and after, with zero power and idle afterward. The initial count
was 22 degrees higher than the preceding trial's final reading; the reason is
unknown. The observer saw no movement on this repeated pulse. The direction
of motor C remains unresolved.

A further repeat with the same settings again reported rotation 94 degrees
before and after, with zero power and idle afterward. The observer saw no
movement.

Calibration follow-up: after resetting motor C's relative position, a +35,
20-degree target pulse reported rotation 94 before and after. A subsequent
reset and +35, 90-degree target pulse, stopped after a 250 ms host-side delay,
reported rotation 94 to 149 (+55 degrees) and zero power/idle afterward. Thus
the quarter-turn target was not reached according to the reported count. The
observer confirmed that the right wheel moved in the direction that would turn
Haden left.

Motor B was then tested with the same reset, +35 power, 90-degree target, and
250 ms host-side delay. Its rotation count changed from 80 to 134 (+54 degrees)
and it reported zero power and idle afterward. The observer confirmed that it
moved in the direction that would turn Haden right.

Current mapping: positive B alone turns right; positive C alone turns left,
assuming floor contact. These are individual supported-wheel observations;
repeatability and actual floor turns are not yet established. Neither latest
trial reached the requested 90-degree rotation according to its reported count.

Scan-head check: motor A received a relative position reset, followed by the SDK
`TurnMotor` command at +22 with a 20-degree target and idle/off after a 100 ms
host-side delay. Rotation remained 0 degrees in the readings before and after;
the subsequent state reported zero power and idle. Physical observation is
confirmed that no movement was visible.

A second motor A pulse used the SDK at +35 with a 90-degree target and idle/off
after a 250 ms host-side delay, matching the latest wheel-test settings. Its
reported rotation increased from 0 to 69 degrees; it then reported zero power
and idle. The observer confirmed that the light sensor pivoted to the right.

A reverse motor A pulse used the SDK at -35 with a 90-degree target and
idle/off after a 250 ms host-side delay. The reported rotation changed from 68
to -15 degrees (-83 degrees), and the motor reported zero power and idle. The
observer confirmed that the light sensor pivoted left.

The observer recommends lower power for the scan-head motor than for the wheel
motors because it moves less weight. The +22, 100 ms pulse above did not visibly
move it; a reliable lower-power setting remains to be calibrated. Avoid assuming
that the requested rotation limit is reliably enforced.

The observer noted that the scan head has mechanical stops. A subsequent +22
SDK increment with a 20-degree target and a 250 ms host-side delay changed the
reported rotation from 3 to 39 degrees (+36); it reported zero power and idle
afterward. The reported movement exceeded the target. The observer confirmed
that it moved right without reaching the end.

A matching -22 leftward pulse (20-degree target, 250 ms host-side delay)
changed the reported rotation from 42 to -3 degrees (-45) and reported zero
power and idle afterward. The observer confirmed it moved left without reaching
the stop. The 3-degree
difference between consecutive readings also shows that the readings do not
yet establish a precise scan angle.

A further leftward increment at -22 with a 20-degree target and a 100 ms
host-side delay reported rotation -4 degrees both before and after, with zero
power and idle afterward. Whether the sensor reached a stop is not established;
the observer confirmed there was no visible movement.

A further SDK pulse at -22 with a 20-degree target and a 250 ms host-side delay
changed reported rotation from -4 to -7 degrees (-3); afterward the motor
reported zero power and idle. The observer confirmed that the sensor hit the
left mechanical stop and bounced back. The reported count was -7 degrees after
the command; because the head bounced and position readings have drifted, this
is not a precise or stable endpoint calibration. Do not drive farther left.

Rightward sweep attempt from the left-stop region: a +22 SDK pulse with a
20-degree target and a 250 ms host-side delay changed reported rotation from
-1 to 1 degrees (+2), then reported zero power and idle. The sweep was paused
because the reported movement was small; the observer confirmed a small
rightward movement.

Four further +22 increments under the same settings reported rotation changes
of 1 to 33, 35 to 53, 53 to 77, and 77 to 84 degrees. Each subsequent state
reported zero power and idle. The sweep was paused after the last increment's
smaller change, and the observer confirmed the head reached its right stop,
the limit of its viewing travel in that direction. The reported rotation was
approximately -1 at the sweep's first reading and 84 at the final reading:
roughly 85 motor degrees of indicated travel. Drift, bounce, and the uncertain
head position at the first reading make this approximate; motor degrees are not
necessarily the sensor's viewing angle. Do not drive farther right.

Leftward sweep from the observed right stop: a -22 SDK increment reported 83
to 39 degrees. At the start of the next increment the reading was 10 degrees,
and it remained 10 afterward; both post-command states reported zero power and
idle. The 29-degree change between readings indicates delayed movement or
measurement drift, so the final position and travel are uncertain. The sweep
was paused; the observer reported that only the first pulse moved the head and
that it had not reached the left stop. A further identical pulse reported 10
degrees both before and after, and zero power and idle afterward. Its physical
result is pending. These motor counts do not establish the sensor's viewing
angle. The observer saw no movement on that further pulse. A subsequent
read-only SDK query reported power 0, idle state, limit 0, tacho 10, block 0,
and rotation 10; this does not explain the intermittent behavior.

Supervised program calibration: the observer confirmed the left stop at motor
count -5 and the right stop at 79, after rightward pulses reported 32, 52, 69,
and 79. The program saved 84 motor degrees of travel and midpoint 37 to
`output/scan-range.json`. These are motor counts, not a measured viewing angle;
their origin may not persist after restart. The motor was stopped and the
connection closed after calibration.

Confirmation run: the right stop again read 79. A leftward pulse read 79 to 15,
and the observer confirmed the head had not reached the left stop. Two further
leftward pulses each reported 15 to 15; the observer saw no movement on the
first of those. The run was cancelled without replacing the saved calibration;
the 84-degree range was not independently confirmed.

A later supervised sweep reached the visually confirmed right stop at count 78.
The first left pulse reported 78 to 14, but the observer said the head had not
reached the left stop. A second left pulse reported 13 to 13, with no visible
movement. The run was cancelled and the previous calibration was preserved.
