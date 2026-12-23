# Controller prototype 1: ESP32-C3 Super Mini

The first prototype of the real, hand-held controller. It replaces the
development boards (see [architecture.md](architecture.md#hardware)) for space
reasons. This page records what has been decided, the wiring, how to check the
wiring before soldering, and what is still open.

Status (2026-12-01): parts chosen, wiring agreed and checked on the breadboard
with the serial wiring test (`firmware/hwtest/c3-supermini/`). Controller
firmware written (env `c3-supermini`); it builds, but it has not been tested
on the board yet, and the IMU axis map is provisional.

## Parts

| Part | Notes |
|---|---|
| ESP32-C3 Super Mini | RISC-V, BLE 5, native USB (USB-Serial/JTAG), 4 MB flash. 13 usable GPIOs: 0–10, 20, 21 |
| MPU-6050 on a GY-521 breakout | 8 pins: VCC GND SCL SDA XDA XCL AD0 INT. 6-axis IMU, onboard 3.3 V regulator and I2C pull-ups. Discontinued; many boards carry clones (MPU-6500 etc.) |
| INMP441 I2S microphone breakout | 6 pins: SCK WS L/R SD VDD GND. Wired now, not used by the firmware yet |
| 6 × 6×6 mm tactile switches | 4 notes + Yes + No. Wires up to ~5 cm |

## Decisions (2026-12-01)

| Topic | Decision |
|---|---|
| Power | **USB only** for this prototype: no battery, no charger, no power switch. On whenever USB is plugged in |
| Haptics | **None** in this prototype; motors are still being sourced. The HID protocol keeps its haptic output report unchanged |
| Battery monitoring | Not applicable (no battery) |
| Grip | **One hand.** The board lies along the palm, turned sideways. Four fingers rest on the four note buttons along the upper edge; Yes and No sit on the underside, under the thumb |
| Button sides | Notes on the board edge with GPIO 0–4 (the same edge as 5V/GND/3V3). Yes/No on the opposite edge |
| HID mapping | Notes 1–4 = HID buttons 1–4, Yes = 5, No = 6. No hat. Same report layout as today, so **no descriptor change, no PID bump, no re-pairing** |
| Debounce | Generous software debounce. Required: press timing as accurate as possible. A child can't press the same button again faster than ~100 ms, so a long lockout after an edge is acceptable |
| IMU mounting | GY-521 fixed firmly, parallel to the Super Mini (and to the palm), its pin header pointing toward the wrist |
| Microphone | INMP441 wired and checked by the wiring test, ignored by the controller firmware for now. Its opening in the case is handled by the enclosure designers |
| Pairing reset | Not needed for this prototype (BOOT is reachable on the bare board) |
| Build | Wires soldered directly to the modules, no connectors. One unit |

## Pin map

The four quirky pins each get a job their quirk can't break:

- **GPIO 2** is a strapping pin. Nothing is connected to it.
- **GPIO 8** is a strapping pin and drives the onboard LED. It carries the mic's
  WS line, which is idle (input, pulled high) at reset.
- **GPIO 9** is a strapping pin wired to the BOOT button. It stays free.
- **GPIO 20 and 21** are UART0. Logging goes over native USB instead, so they are
  free. GPIO 21 toggles at boot, which only clocks the mic briefly.

| GPIO | Function | Board edge | Notes |
|---|---|---|---|
| 4 | Note 4 (HID button 4) | fingers | |
| 3 | Note 3 (HID button 3) | fingers | |
| 2 | spare, leave unconnected | fingers | strapping pin |
| 1 | Note 2 (HID button 2) | fingers | |
| 0 | Note 1 (HID button 1) | fingers | |
| 5 | Yes (HID button 5) | thumb | |
| 6 | No (HID button 6) | thumb | |
| 7 | I2C SDA → GY-521 SDA | thumb | |
| 8 | I2S WS → INMP441 WS | thumb | also the onboard blue LED |
| 9 | BOOT button | thumb | not wired |
| 10 | I2C SCL → GY-521 SCL | thumb | |
| 20 | I2S SD ← INMP441 SD | thumb | |
| 21 | I2S SCK → INMP441 SCK | thumb | |

Note 1 is on GPIO 0, at the far end of the row from USB; Notes 2–4 follow
toward the USB end (GPIO 1, 3, 4). This is the reverse of the first draft,
changed in software to match how the prototype is wired. To flip the order
again, reverse the four note pins in `BUTTON_PINS` (`config.h`); there's no
need to rewire.

## Wiring diagram

```
                ESP32-C3 Super Mini (top view, USB-C up)
                          ┌──[USB-C]──┐
       GY-521 / mic ── 5V ┤ 5V    G5  ├── Yes ──┐
   all GND returns ── GND ┤ GND   G6  ├── No  ──┤ (thumb edge)
  GY-521 VCC, mic VDD ─── ┤ 3V3   G7  ├── GY-521 SDA
            Note 4 ────── ┤ G4    G8  ├── INMP441 WS   (onboard LED)
            Note 3 ────── ┤ G3    G9  ├── (BOOT, leave free)
       (unconnected)      ┤ G2    G10 ├── GY-521 SCL
            Note 2 ────── ┤ G1    G20 ├── INMP441 SD
            Note 1 ────── ┤ G0    G21 ├── INMP441 SCK
      (finger edge)       └───────────┘
   Check the silkscreen: some Super Mini clones order the pins differently.

 Buttons (×6)   GPIO ──[switch]── GND
   Internal pull-ups, no resistors. Use two DIAGONALLY opposite legs of each
   6×6 switch: the two legs on the same side are always connected inside, so a
   wrong pair reads "pressed" forever. One shared ground wire for all six.

 GY-521         VCC → 3V3    GND → GND    SDA → G7    SCL → G10
                AD0 → GND (address 0x68)  INT, XDA, XCL → not connected
   The breakout has its own I2C pull-ups. The firmware polls the IMU; INT isn't needed.

 INMP441        VDD → 3V3    GND → GND    L/R → GND (left channel)
                SCK → G21    WS → G8      SD → G20
```

The 5V pin is not used in this prototype; everything runs from 3V3. A
GY-521 with VCC on 3V3 runs fine: its regulator drops a little, and the
MPU-6050 works down to 2.4 V.

## Checking the wiring before soldering

`firmware/hwtest/c3-supermini/` is a small standalone PlatformIO project. It
talks over serial only (no Bluetooth). Build it on a breadboard, then:

```sh
cd firmware/hwtest/c3-supermini
pio run -t upload -t monitor
```

If the board doesn't enumerate: hold BOOT, tap RESET, release BOOT, upload again.

At boot it runs a self-test and prints `PASS` / `WARN` / `FAIL` per check.
**Don't touch anything while it runs** (about 3 s):

| # | Check | What it catches |
|---|---|---|
| 1 | Buttons at rest | a switch wired on the always-connected pair of legs, a short to GND |
| 2 | Shorts between pins | solder bridges or crossed wires between any two wired pins, a pin shorted to 3V3. Each pin is pulled low in turn while the others are read |
| 3 | I2C pull-ups | GY-521 unpowered or SDA/SCL not connected |
| 4 | I2C scan | IMU missing, SDA/SCL swapped, AD0 high (0x69) |
| 5 | IMU identity | WHO_AM_I: 0x68 = genuine MPU-6050, other values = a clone (WARN; it still works) |
| 6 | IMU at rest | ~1 g of gravity, gyro bias within spec, low noise, data updating |
| 7 | Microphone | audio on the left slot. All zeros = SD/SCK/WS/power wiring; audio on the right slot = L/R not tied to GND |

The onboard LED blinks three times at the start of the test, which shows that
GPIO 8 works. Then type a letter (no Enter needed):

| Key | What it does |
|---|---|
| `g` | **Guided button test.** Asks for each button in turn. If a different pin responds, it says which wire goes where. Ends with the worst bounce measured per button |
| `i` | IMU stream, 10 lines/s: acceleration (g), rotation (°/s), temperature, which sensor axis points up |
| `a` | IMU axis wizard: hold the rest pose, press Enter; tip the forward end up, press Enter. Prints a proposed `IMU_AXIS_MAP` |
| `m` | Mic level meter, 10 lines/s, in dBFS. Clap, talk or blow on it: the bar should jump |
| `p` | Raw levels of all button pins |
| `r` | Run the self-test again |

Every press and release is always logged with a microsecond timestamp. The log
also shows how many extra edges the switch produced (bounce) and how long they
lasted. Repeat presses closer than 100 ms are flagged. Use these numbers to
choose the debounce lockout in the controller firmware.

Do the whole check on the breadboard, then again after soldering. Solder
bridges only show up in the second run.

The wiring test takes its pins from the `BOARD_C3_SUPERMINI` profile in
`firmware/include/config.h`, so the test and the controller firmware can't drift apart.

## Controller firmware for this board

Env `c3-supermini` in `firmware/platformio.ini` (board `nologo_esp32c3_super_mini`,
same pinned platform), profile `BOARD_C3_SUPERMINI` in `config.h`:

```sh
cd firmware
pio run -e c3-supermini -t upload -t monitor
```

It is the same BLE HID gamepad as the development boards, with the same reports:
the six buttons are HID buttons 1–6, the hat reads centered, and yaw/pitch/roll come from the MPU-6050.
The microphone is not used.

| Part | How it's done |
|---|---|
| IMU | `Mpu6050Imu` (`src/imu_mpu6050.cpp`): 200 Hz, gyro ±1000 °/s (fast shakes stay in range), accel ±4 g, ~98 Hz low-pass, polled through the data-ready flag. Accepts clone WHO_AM_I values (MPU-6500 etc.). Calibration, bias tracking and fusion are shared with the QMI8658 in `FusedImu` (`src/imu_fused.cpp`) |
| Debounce | `FirstEdgeDebouncer` (`include/debouncer.h`, unit-tested): the press or release is accepted on its first edge, then the pin is ignored for `DEBOUNCE_LOCKOUT_MS` (40 ms). A tap shorter than the lockout is still reported, with its release at the end of the lockout |
| Report timing | A button change is sent immediately, not at the next 10 ms tick (true for every board). BLE then adds its connection interval |
| Haptics | Stub only: the onboard blue LED (GPIO 8, active low) is lit while a haptic command plays, so Unity haptics can be tested. GPIO 8 also goes to the mic's WS input, which is harmless while the mic has no clock |
| Pairing reset | Hold BOOT for 3 s, as on the other boards |

Still to do on the hardware:

- [ ] Body frame: proposal is forward = away from the wrist (opposite the GY-521 pin header) and
  up = straight up in the rest pose (that pose gives pitch = roll = 0). Agree on the rest pose, then run
  the axis wizard (key `a` in the wiring test) on the assembled controller, paste its line into
  `IMU_AXIS_MAP` in `config.h` (it is `{+1, +2, +3}` for now), and check the signs as in
  [controller setup](controller-setup.md).
- [ ] Check `DEBOUNCE_LOCKOUT_MS` against the worst bounce from the guided button test (`g`).
- [ ] Check that NimBLE HID behaves on the C3 as on the C6: pairing, reconnection, `hid_probe.py monitor`,
  Unity, and range in the closed case.

## Open for future prototypes

- **Pairing reset without a reachable BOOT button.** In the closed controller,
  BOOT can't be reached and there will be no dedicated button. Erasing pairings
  will need a **button combination** (for example, holding Yes + No for 5 s,
  maybe only within a few seconds of power-on). It also needs feedback a blind
  user can perceive, such as a vibration or a sound from the host.
  This is required before the first closed enclosure.
- **Haptics.** Motor type (coin ERM, LRA), how many (the protocol allows several, the firmware assumes 2),
  where they go, and the driver. Only GPIO 2 (a strapping pin) is left free, so an I2C driver such as the
  DRV2605L (address 0x5A, one per I2C bus; built-in effect library that could back pattern IDs 1+) costs
  no pins. A transistor per motor would need a pin each.
- **Power.** Battery size, charging (for example a protected TP4056 module), and
  on/off: a slide switch, or sleep when idle and wake on a button press.
  On the C3, only GPIO 0–5 can wake the chip from deep sleep; Notes 1–4 and Yes are already on wake-capable pins.
  A battery-level reading needs an ADC pin (GPIO 0–4, all in use) or an I2C fuel gauge (for example MAX17048).
  The level would go out over the standard BLE Battery Service, with no HID change.
- **Status without sight.** The onboard LED is a developer aid only. Connected, pairing and low battery
  must be conveyed by sound or vibration (see [vision.md](vision.md)).
- **Microphone in the firmware.** Blow detection for the flute mechanic ([capitoli-4-5.md](capitoli-4-5.md)).
  How a breath level reaches the host is not decided. Options: one of the spare axes in the input report
  (layout unchanged, but a new meaning to document), or a new report (descriptor change: PID and version bump).
- **IMU part.** The MPU-6050 is discontinued and mostly sold as clones. A later revision may switch to a
  current IMU; the `ImuSource` interface keeps that change local.
- **Radio.** Some Super Mini batches have a weak antenna. Check BLE range inside the closed case, and keep the
  antenna end away from the battery and motors.
- **Custom PCB** once the layout settles, as a new `BOARD_*` profile.
