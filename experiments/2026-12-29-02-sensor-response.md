# Experiment 02: Light and touch sensor response

- **Date:** 2026-12-29
- **Baseline recorded:** approximately 16:25 CET (Europe/Amsterdam)
- **Robot:** Haden (ROBOT17), LEGO NXT
- **Status:** Complete.

## What we are testing

Whether the light sensor on input port 3 and touch sensor on input port 1
report changes when the light sensor is covered and the touch sensor is pressed.
These are the default ports configured by the hardware smoke program.

## Expected result

Both readings are valid. Covering the light sensor changes its reading, and
pressing and releasing the touch sensor changes its Boolean value accordingly.

## Baseline

The sensors were configured for inactive-light percentage and touch Boolean
mode. Both returned valid readings: light **16** (scaled value; raw 784) and
touch **0** (scaled value; raw 1023). Physical sensor conditions were not
confirmed at the time of this baseline.

## Comparison

With the light sensor covered and the touch sensor pressed, both readings were
valid. Light dropped from **16 to 1** (raw 885), and touch changed from **0 to
1** (raw 190).

After the light sensor was uncovered and the touch sensor released, both
readings remained valid. Light rose to **9** (raw 829), and touch returned to
**0** (raw 1023).

## Outcome

Pass: both sensors responded to the applied changes, and the touch sensor
returned to its original state on release. The light reading rose on uncovering;
its precise value differed from the baseline.
