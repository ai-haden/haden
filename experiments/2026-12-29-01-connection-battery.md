# Experiment 01: Connection and battery reading

- **Date:** 2026-12-29
- **Note recorded:** 16:24 CET (Europe/Amsterdam)
- **Experiment time:** Earlier the same day; exact time was not recorded.
- **Robot:** Haden (ROBOT17), LEGO NXT

## What we are testing

Whether the host can communicate with Haden over Bluetooth and obtain a battery
voltage using the NXT `GetBatteryLevel` command.

## Expected result

An RFCOMM connection opens on channel 1, the robot returns a successful battery
response containing a plausible voltage, and the connection closes cleanly.

## Observed result

The connection succeeded and the robot returned `05 00 02 0b 00 66 20`: a
successful response reporting **8,294 mV (8.294 V)**. The connection was closed
after the reading.

Haden uses a rechargeable lithium battery pack and was charging during the
measurement. The voltage therefore cannot be used to determine a reliable
charge percentage.

## Outcome

Pass: Bluetooth communication and the battery voltage query worked. This check
did not test sensors, motors, or autonomous behavior.
