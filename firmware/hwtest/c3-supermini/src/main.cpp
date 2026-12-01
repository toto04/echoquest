// EchoQuest prototype controller (ESP32-C3 Super Mini): wiring test.
//
// Serial-only sanity check for the breadboard and the first solder pass.
// No Bluetooth, no HID: this is not the controller firmware.
// Pin map, wiring diagram and how to read the results:
// docs/hardware-prototype-c3.md
//
// At boot it runs a self-test (pin levels, shorts between pins, I2C, MPU-6050,
// INMP441) and prints PASS / WARN / FAIL per check. Then type a letter in
// `pio device monitor`:
//   r  run the self-test again        g  guided button test (finds swapped wires)
//   i  IMU stream on/off              a  IMU axis wizard (proposes IMU_AXIS_MAP)
//   m  mic level stream on/off        p  raw pin levels
//   h  help
// Button presses are always logged, with timestamps and bounce statistics.

#include <Arduino.h>
#include <ESP_I2S.h>
#include <Wire.h>
#include <esp_timer.h>
#include <math.h>
#include <stdarg.h>

// ---------------------------------------------------------------------------
// Pin map: taken from the controller firmware's BOARD_C3_SUPERMINI profile in
// firmware/include/config.h, so the two can't drift apart.
// ---------------------------------------------------------------------------

#include "config.h"

static_assert(BOARD == BOARD_C3_SUPERMINI, "build with -DBOARD=BOARD_C3_SUPERMINI");

struct ButtonDef {
    const char* name;
    uint8_t pin;
};

// Order = HID button order: Notes 1-4 = buttons 1-4, Yes = 5, No = 6.
static_assert(BUTTON_COUNT == 6, "this test expects 4 notes + Yes + No");
constexpr ButtonDef BUTTONS[BUTTON_COUNT] = {
    {"Note 1", BUTTON_PINS[0]}, {"Note 2", BUTTON_PINS[1]}, {"Note 3", BUTTON_PINS[2]},
    {"Note 4", BUTTON_PINS[3]}, {"Yes", BUTTON_PINS[4]},    {"No", BUTTON_PINS[5]},
};

constexpr uint8_t PIN_I2C_SDA = I2C_PIN_SDA;
constexpr uint8_t PIN_I2C_SCL = I2C_PIN_SCL;
constexpr uint8_t PIN_MIC_SCK = MIC_PIN_SCK;  // INMP441 SCK (bit clock, ESP -> mic)
constexpr uint8_t PIN_MIC_WS = MIC_PIN_WS;    // INMP441 WS (word select, ESP -> mic); also the onboard LED
constexpr uint8_t PIN_MIC_SD = MIC_PIN_SD;    // INMP441 SD (audio data, mic -> ESP)
constexpr uint8_t PIN_SPARE = 2;              // strapping pin, nothing connected
constexpr uint8_t PIN_LED = 8;                // onboard blue LED, active low

// ---------------------------------------------------------------------------
// Tuning
// ---------------------------------------------------------------------------

constexpr uint32_t BOUNCE_QUIET_US = 15000;  // an edge burst is over after this much silence
constexpr uint32_t MIN_REPRESS_MS = 100;     // presses closer than this get flagged
constexpr uint32_t I2C_HZ = 400000;
constexpr uint8_t MPU_ADDR = MPU6050_I2C_ADDR; // AD0 tied to GND
constexpr uint8_t MPU_ADDR_ALT = 0x69;       // AD0 high
constexpr uint32_t MIC_RATE_HZ = 16000;      // SCK = 64 x 16 kHz = 1.024 MHz
constexpr float MIC_FULL_SCALE = 8388608.0f; // 2^23: INMP441 samples are 24-bit

// ---------------------------------------------------------------------------
// Check results
// ---------------------------------------------------------------------------

enum class Result : uint8_t { Pass, Warn, Fail };

struct Check {
    const char* name;
    Result result;
    char detail[160];
};

Check checks[16];
size_t checkCount = 0;

const char* resultName(Result r) {
    switch (r) {
        case Result::Pass: return "PASS";
        case Result::Warn: return "WARN";
        default: return "FAIL";
    }
}

void addCheck(const char* name, Result r, const char* fmt, ...) {
    Check& c = checks[checkCount < 16 ? checkCount++ : 15];
    c.name = name;
    c.result = r;
    va_list args;
    va_start(args, fmt);
    vsnprintf(c.detail, sizeof(c.detail), fmt, args);
    va_end(args);
    Serial.printf("  [%s] %s: %s\n", resultName(r), name, c.detail);
}

void section(const char* title) { Serial.printf("\n== %s\n", title); }

double secondsNow() { return esp_timer_get_time() / 1e6; }

// ---------------------------------------------------------------------------
// Buttons: edge interrupts timestamp every transition; loop() turns each burst
// of edges into one press/release and reports how much the switch bounced.
// ---------------------------------------------------------------------------

struct EdgeLog {
    volatile uint32_t edges;
    volatile int64_t firstUs;
    volatile int64_t lastUs;
};

struct ButtonState {
    bool pressed = false;
    int64_t pressedAtUs = 0;
    int64_t lastPressUs = 0;
    uint32_t presses = 0;
    uint32_t maxBounceEdges = 0;  // extra edges in one press/release
    uint32_t maxBounceUs = 0;     // first to last edge of one press/release
    uint32_t noiseBursts = 0;     // edge bursts that ended at the same level
};

struct ButtonEvent {
    size_t index;
    bool pressed;
};

EdgeLog edgeLog[BUTTON_COUNT];
ButtonState buttonState[BUTTON_COUNT];
portMUX_TYPE edgeMux = portMUX_INITIALIZER_UNLOCKED;
bool buttonIrqAttached = false;

void IRAM_ATTR onButtonEdge(void* arg) {
    EdgeLog* e = static_cast<EdgeLog*>(arg);
    int64_t now = esp_timer_get_time();
    portENTER_CRITICAL_ISR(&edgeMux);
    if (e->edges == 0) e->firstUs = now;
    e->lastUs = now;
    e->edges = e->edges + 1;
    portEXIT_CRITICAL_ISR(&edgeMux);
}

bool buttonRawPressed(size_t i) { return digitalRead(BUTTONS[i].pin) == LOW; }

void attachButtons() {
    for (size_t i = 0; i < BUTTON_COUNT; i++) {
        pinMode(BUTTONS[i].pin, INPUT_PULLUP);
    }
    delay(2);
    portENTER_CRITICAL(&edgeMux);
    for (size_t i = 0; i < BUTTON_COUNT; i++) edgeLog[i].edges = 0;
    portEXIT_CRITICAL(&edgeMux);
    for (size_t i = 0; i < BUTTON_COUNT; i++) {
        buttonState[i].pressed = buttonRawPressed(i);
        attachInterruptArg(BUTTONS[i].pin, onButtonEdge, &edgeLog[i], CHANGE);
    }
    buttonIrqAttached = true;
}

void detachButtons() {
    if (!buttonIrqAttached) return;
    for (size_t i = 0; i < BUTTON_COUNT; i++) detachInterrupt(BUTTONS[i].pin);
    buttonIrqAttached = false;
}

// Returns true and fills `ev` when a button finished changing state.
bool pollButton(size_t i, ButtonEvent& ev) {
    uint32_t edges;
    int64_t first, last;
    portENTER_CRITICAL(&edgeMux);
    edges = edgeLog[i].edges;
    first = edgeLog[i].firstUs;
    last = edgeLog[i].lastUs;
    bool settled = edges > 0 && (esp_timer_get_time() - last) >= BOUNCE_QUIET_US;
    if (settled) edgeLog[i].edges = 0;
    portEXIT_CRITICAL(&edgeMux);
    if (!settled) return false;

    ButtonState& st = buttonState[i];
    const ButtonDef& b = BUTTONS[i];
    bool level = buttonRawPressed(i);
    uint32_t bounceUs = (uint32_t)(last - first);
    if (level == st.pressed) {
        st.noiseBursts++;
        Serial.printf("[%11.6f] %-6s (GPIO%u) noise: %lu edges in %lu us, level unchanged\n", first / 1e6, b.name,
                      b.pin, (unsigned long)edges, (unsigned long)bounceUs);
        return false;
    }
    st.pressed = level;
    if (edges - 1 > st.maxBounceEdges) st.maxBounceEdges = edges - 1;
    if (bounceUs > st.maxBounceUs) st.maxBounceUs = bounceUs;

    char bounce[48];
    if (edges <= 1) {
        snprintf(bounce, sizeof(bounce), "clean edge");
    } else {
        snprintf(bounce, sizeof(bounce), "bounce: %lu extra edges in %lu us", (unsigned long)(edges - 1),
                 (unsigned long)bounceUs);
    }

    if (level) {
        char gap[96] = "";
        if (st.presses > 0) {
            uint32_t sinceMs = (uint32_t)((first - st.lastPressUs) / 1000);
            snprintf(gap, sizeof(gap), "  %lu ms after the previous press%s", (unsigned long)sinceMs,
                     sinceMs < MIN_REPRESS_MS ? " (<100 ms: double tap, or a bounce over 15 ms?)" : "");
        }
        st.presses++;
        st.pressedAtUs = first;
        st.lastPressUs = first;
        Serial.printf("[%11.6f] %-6s (GPIO%u) DOWN  %s%s\n", first / 1e6, b.name, b.pin, bounce, gap);
    } else {
        uint32_t heldMs = (uint32_t)((first - st.pressedAtUs) / 1000);
        Serial.printf("[%11.6f] %-6s (GPIO%u) UP    %s  held %lu ms\n", first / 1e6, b.name, b.pin, bounce,
                      (unsigned long)heldMs);
    }
    ev.index = i;
    ev.pressed = level;
    return true;
}

// ---------------------------------------------------------------------------
// Pin-level tests: idle levels, shorts between any two wired pins, I2C pull-ups
// ---------------------------------------------------------------------------

struct NamedPin {
    uint8_t pin;
    const char* name;
};

NamedPin wiredPins[BUTTON_COUNT + 6];
size_t wiredPinCount = 0;

void buildPinList() {
    for (size_t i = 0; i < BUTTON_COUNT; i++) wiredPins[wiredPinCount++] = {BUTTONS[i].pin, BUTTONS[i].name};
    wiredPins[wiredPinCount++] = {PIN_I2C_SDA, "I2C SDA"};
    wiredPins[wiredPinCount++] = {PIN_I2C_SCL, "I2C SCL"};
    wiredPins[wiredPinCount++] = {PIN_MIC_SCK, "Mic SCK"};
    wiredPins[wiredPinCount++] = {PIN_MIC_WS, "Mic WS/LED"};
    wiredPins[wiredPinCount++] = {PIN_MIC_SD, "Mic SD"};
    wiredPins[wiredPinCount++] = {PIN_SPARE, "spare"};
}

void testButtonIdle() {
    section("1. Buttons at rest (don't touch anything)");
    for (size_t i = 0; i < BUTTON_COUNT; i++) pinMode(BUTTONS[i].pin, INPUT_PULLUP);
    delay(5);
    char stuck[120] = "";
    for (size_t i = 0; i < BUTTON_COUNT; i++) {
        if (buttonRawPressed(i)) {
            size_t len = strlen(stuck);
            snprintf(stuck + len, sizeof(stuck) - len, "%s%s (GPIO%u)", len ? ", " : "", BUTTONS[i].name,
                     BUTTONS[i].pin);
        }
    }
    if (stuck[0]) {
        addCheck("buttons idle", Result::Fail,
                 "reads pressed: %s. Turn the switch 90 deg (each pair of facing legs is always connected) "
                 "or look for a short to GND",
                 stuck);
    } else {
        addCheck("buttons idle", Result::Pass, "all %u read released", (unsigned)BUTTON_COUNT);
    }
}

void testShorts() {
    section("2. Shorts between pins (each pin pulled low in turn)");
    bool baseline[BUTTON_COUNT + 6];
    for (size_t i = 0; i < wiredPinCount; i++) pinMode(wiredPins[i].pin, INPUT_PULLUP);
    delay(5);
    for (size_t i = 0; i < wiredPinCount; i++) baseline[i] = digitalRead(wiredPins[i].pin) == HIGH;

    int problems = 0;
    char untestable[96] = "";
    for (size_t v = 0; v < wiredPinCount; v++) {
        // The mic's SD output may sit low through a pull-down; that's fine.
        if (!baseline[v] && wiredPins[v].pin != PIN_MIC_SD) {
            size_t len = strlen(untestable);
            snprintf(untestable + len, sizeof(untestable) - len, "%s%s", len ? ", " : "", wiredPins[v].name);
        }
    }

    for (size_t d = 0; d < wiredPinCount; d++) {
        uint8_t dp = wiredPins[d].pin;
        pinMode(dp, OUTPUT);
        digitalWrite(dp, LOW);
        delayMicroseconds(300);
        if (digitalRead(dp) == HIGH) {
            Serial.printf("  %s (GPIO%u) can't be pulled low: shorted to 3V3?\n", wiredPins[d].name, dp);
            problems++;
        }
        for (size_t v = d + 1; v < wiredPinCount; v++) {
            if (!baseline[v]) continue;
            if (digitalRead(wiredPins[v].pin) == LOW) {
                Serial.printf("  short: %s (GPIO%u) <-> %s (GPIO%u)\n", wiredPins[d].name, dp, wiredPins[v].name,
                              wiredPins[v].pin);
                problems++;
            }
        }
        pinMode(dp, INPUT_PULLUP);
        delayMicroseconds(300);
    }
    if (problems) {
        addCheck("shorts", Result::Fail, "%d problem(s), listed above", problems);
    } else if (untestable[0]) {
        addCheck("shorts", Result::Warn, "none found, but these idle low and couldn't be checked: %s", untestable);
    } else {
        addCheck("shorts", Result::Pass, "no shorts between the %u wired pins", (unsigned)wiredPinCount);
    }
}

void testI2cPullups() {
    section("3. I2C pull-ups (from the GY-521 board)");
    pinMode(PIN_I2C_SDA, INPUT_PULLDOWN);
    pinMode(PIN_I2C_SCL, INPUT_PULLDOWN);
    delay(2);
    bool sda = digitalRead(PIN_I2C_SDA) == HIGH;
    bool scl = digitalRead(PIN_I2C_SCL) == HIGH;
    pinMode(PIN_I2C_SDA, INPUT);
    pinMode(PIN_I2C_SCL, INPUT);
    if (sda && scl) {
        addCheck("I2C pull-ups", Result::Pass, "SDA (GPIO%u) and SCL (GPIO%u) are pulled up", PIN_I2C_SDA,
                 PIN_I2C_SCL);
    } else {
        addCheck("I2C pull-ups", Result::Fail,
                 "no pull-up on%s%s: is the GY-521 powered (VCC->3V3, GND->GND) and is that wire connected?",
                 sda ? "" : " SDA", scl ? "" : " SCL");
    }
}

// ---------------------------------------------------------------------------
// MPU-6050 (or a compatible clone)
// ---------------------------------------------------------------------------

uint8_t mpuAddr = 0;
uint8_t mpuWhoAmI = 0;
bool imuReady = false;

struct ImuSample {
    float a[3];  // g
    float g[3];  // deg/s
    float tempC;
    int16_t raw[7];
};

bool mpuWrite(uint8_t reg, uint8_t val) {
    Wire.beginTransmission(mpuAddr);
    Wire.write(reg);
    Wire.write(val);
    return Wire.endTransmission() == 0;
}

bool mpuRead(uint8_t reg, uint8_t* buf, size_t n) {
    Wire.beginTransmission(mpuAddr);
    Wire.write(reg);
    if (Wire.endTransmission(false) != 0) return false;
    if (Wire.requestFrom(mpuAddr, n) != n) return false;
    for (size_t i = 0; i < n; i++) buf[i] = Wire.read();
    return true;
}

const char* chipName(uint8_t who) {
    switch (who) {
        case 0x68: return "MPU-6050";
        case 0x70: return "MPU-6500 (sold as MPU-6050)";
        case 0x71: return "MPU-9250";
        case 0x72: return "MPU-6050 clone (0x72)";
        case 0x73: return "MPU-9255";
        case 0x98: return "MPU-6050 clone (0x98)";
        default: return nullptr;
    }
}

bool mpuConfigure() {
    // Reset, then clock from the X gyro PLL, 100 Hz output, 44 Hz low-pass,
    // gyro +-500 deg/s (65.5 LSB per deg/s), accel +-4 g (8192 LSB per g).
    if (!mpuWrite(0x6B, 0x80)) return false;
    delay(100);
    return mpuWrite(0x6B, 0x01) && mpuWrite(0x19, 9) && mpuWrite(0x1A, 0x03) && mpuWrite(0x1B, 0x08) &&
           mpuWrite(0x1C, 0x08);
}

bool mpuSample(ImuSample& s) {
    uint8_t b[14];
    if (!mpuRead(0x3B, b, sizeof(b))) return false;
    for (int i = 0; i < 7; i++) s.raw[i] = (int16_t)((b[2 * i] << 8) | b[2 * i + 1]);
    for (int k = 0; k < 3; k++) {
        s.a[k] = s.raw[k] / 8192.0f;
        s.g[k] = s.raw[4 + k] / 65.5f;
    }
    s.tempC = mpuWhoAmI == 0x68 ? s.raw[3] / 340.0f + 36.53f : s.raw[3] / 333.87f + 21.0f;
    return true;
}

void testI2cScan() {
    section("4. I2C scan");
    Wire.begin(PIN_I2C_SDA, PIN_I2C_SCL, I2C_HZ);
    Wire.setTimeOut(20);
    char found[96] = "";
    bool has68 = false, has69 = false;
    for (uint8_t addr = 0x08; addr < 0x78; addr++) {
        Wire.beginTransmission(addr);
        if (Wire.endTransmission() == 0) {
            size_t len = strlen(found);
            snprintf(found + len, sizeof(found) - len, "%s0x%02X", len ? " " : "", addr);
            has68 |= addr == MPU_ADDR;
            has69 |= addr == MPU_ADDR_ALT;
        }
    }
    mpuAddr = has68 ? MPU_ADDR : (has69 ? MPU_ADDR_ALT : 0);
    if (has68) {
        addCheck("I2C scan", Result::Pass, "found %s", found);
    } else if (has69) {
        addCheck("I2C scan", Result::Warn, "found %s: IMU at 0x69, so AD0 is high. Tie AD0 to GND", found);
    } else if (found[0]) {
        addCheck("I2C scan", Result::Fail, "found %s but no IMU at 0x68/0x69", found);
    } else {
        addCheck("I2C scan", Result::Fail, "nothing answered: SDA/SCL swapped, or the IMU has no power");
    }
}

void testImuIdentity() {
    section("5. IMU identity");
    imuReady = false;
    if (!mpuAddr) {
        addCheck("IMU identity", Result::Fail, "skipped: no IMU on the bus");
        return;
    }
    uint8_t who = 0;
    if (!mpuRead(0x75, &who, 1)) {
        addCheck("IMU identity", Result::Fail, "WHO_AM_I read failed");
        return;
    }
    mpuWhoAmI = who;
    const char* name = chipName(who);
    if (!mpuConfigure()) {
        addCheck("IMU identity", Result::Fail, "WHO_AM_I 0x%02X, but configuring it failed", who);
        return;
    }
    imuReady = true;
    if (who == 0x68) {
        addCheck("IMU identity", Result::Pass, "WHO_AM_I 0x68: %s", name);
    } else if (name) {
        addCheck("IMU identity", Result::Warn, "WHO_AM_I 0x%02X: %s. Works the same; the driver must accept it",
                 who, name);
    } else {
        addCheck("IMU identity", Result::Warn, "WHO_AM_I 0x%02X: unknown chip, data test below decides", who);
    }
}

void testImuRest() {
    section("6. IMU at rest (keep the board still for 1 s)");
    if (!imuReady) {
        addCheck("IMU data", Result::Fail, "skipped: IMU not ready");
        return;
    }
    delay(200);
    const int n = 100;
    double sumA[3] = {}, sumA2[3] = {}, sumG[3] = {}, sumG2[3] = {}, sumMag = 0, sumT = 0;
    int identical = 0, ok = 0;
    int16_t prev[7] = {};
    for (int i = 0; i < n; i++) {
        ImuSample s;
        if (mpuSample(s)) {
            ok++;
            if (ok > 1 && memcmp(prev, s.raw, sizeof(prev)) == 0) identical++;
            memcpy(prev, s.raw, sizeof(prev));
            for (int k = 0; k < 3; k++) {
                sumA[k] += s.a[k];
                sumA2[k] += s.a[k] * s.a[k];
                sumG[k] += s.g[k];
                sumG2[k] += s.g[k] * s.g[k];
            }
            sumMag += sqrtf(s.a[0] * s.a[0] + s.a[1] * s.a[1] + s.a[2] * s.a[2]);
            sumT += s.tempC;
        }
        delay(10);
    }
    if (ok < n * 9 / 10) {
        addCheck("IMU data", Result::Fail, "only %d of %d reads succeeded: loose SDA/SCL wire?", ok, n);
        return;
    }
    if (identical >= ok - 2) {
        addCheck("IMU data", Result::Fail, "values never change: sensor asleep or not sampling");
        return;
    }
    double mag = sumMag / ok, temp = sumT / ok, gyroBias = 0, gyroNoise = 0, accNoise = 0;
    double meanA[3];
    for (int k = 0; k < 3; k++) {
        meanA[k] = sumA[k] / ok;
        double mg = sumG[k] / ok;
        gyroBias = fmax(gyroBias, fabs(mg));
        gyroNoise = fmax(gyroNoise, sqrt(fmax(0, sumG2[k] / ok - mg * mg)));
        accNoise = fmax(accNoise, sqrt(fmax(0, sumA2[k] / ok - meanA[k] * meanA[k])));
    }
    Serial.printf("  accel mean %+.3f %+.3f %+.3f g, |a| %.3f g, noise %.4f g\n", meanA[0], meanA[1], meanA[2],
                  mag, accNoise);
    Serial.printf("  gyro worst-axis bias %.2f deg/s, noise %.3f deg/s, temperature %.1f C\n", gyroBias,
                  gyroNoise, temp);

    if (mag < 0.85 || mag > 1.15) {
        addCheck("IMU data", Result::Fail, "gravity reads %.2f g instead of ~1 g", mag);
    } else if (gyroNoise > 0.5 || accNoise > 0.03) {
        addCheck("IMU data", Result::Warn, "noisy (gyro %.2f deg/s, accel %.3f g): was it moving? Press r to retry",
                 gyroNoise, accNoise);
    } else if (gyroBias > 20) {
        addCheck("IMU data", Result::Warn, "gyro bias %.1f deg/s is above the MPU-6050 spec (20)", gyroBias);
    } else if (temp < 0 || temp > 70) {
        addCheck("IMU data", Result::Warn, "temperature %.1f C looks wrong", temp);
    } else {
        addCheck("IMU data", Result::Pass, "1 g of gravity, gyro bias %.1f deg/s, quiet", gyroBias);
    }
}

// Index of the axis with the largest |value|, ignoring `skip` (-1 = none).
int dominantAxis(const double v[3], int skip = -1) {
    int best = -1;
    for (int k = 0; k < 3; k++) {
        if (k == skip) continue;
        if (best < 0 || fabs(v[k]) > fabs(v[best])) best = k;
    }
    return best;
}

void printImuLine() {
    ImuSample s;
    if (!mpuSample(s)) {
        Serial.println("imu  read failed");
        return;
    }
    double a[3] = {s.a[0], s.a[1], s.a[2]};
    int up = dominantAxis(a);
    Serial.printf("imu  a[g] %+.2f %+.2f %+.2f  |a| %.2f   g[dps] %+7.1f %+7.1f %+7.1f   %.1fC   up: %c%c\n",
                  s.a[0], s.a[1], s.a[2], sqrtf(s.a[0] * s.a[0] + s.a[1] * s.a[1] + s.a[2] * s.a[2]), s.g[0],
                  s.g[1], s.g[2], s.tempC, a[up] >= 0 ? '+' : '-', "XYZ"[up]);
}

bool averageAccel(double out[3]) {
    double sum[3] = {};
    int ok = 0;
    for (int i = 0; i < 50; i++) {
        ImuSample s;
        if (mpuSample(s)) {
            ok++;
            for (int k = 0; k < 3; k++) sum[k] += s.a[k];
        }
        delay(10);
    }
    if (ok < 40) return false;
    for (int k = 0; k < 3; k++) out[k] = sum[k] / ok;
    return true;
}

// ---------------------------------------------------------------------------
// INMP441 microphone
// ---------------------------------------------------------------------------

I2SClass i2s;
bool micRunning = false;

struct SlotStats {
    uint32_t n = 0;
    int32_t first = 0;
    bool constant = true;
    double sum = 0, sumSq = 0;
    int32_t peak = 0;

    void add(int32_t v) {
        if (n == 0) first = v;
        else if (v != first) constant = false;
        n++;
        sum += v;
        sumSq += (double)v * v;
        int32_t mag = v < 0 ? -v : v;
        if (mag > peak) peak = mag;
    }
    double acRms() const {
        if (n == 0) return 0;
        double mean = sum / n;
        return sqrt(fmax(0, sumSq / n - mean * mean));
    }
    bool live() const { return n > 0 && !constant && acRms() > 4; }
};

double toDbfs(double v) { return 20.0 * log10(fmax(v, 1.0) / MIC_FULL_SCALE); }

bool micStart() {
    if (micRunning) return true;
    i2s.setPins(PIN_MIC_SCK, PIN_MIC_WS, -1, PIN_MIC_SD);
    i2s.setTimeout(200);
    if (!i2s.begin(I2S_MODE_STD, MIC_RATE_HZ, I2S_DATA_BIT_WIDTH_32BIT, I2S_SLOT_MODE_STEREO)) return false;
    micRunning = true;
    // The INMP441 needs 2^18 SCK cycles (~0.26 s) to wake up; drop that audio.
    int32_t junk[256];
    uint32_t until = millis() + 350;
    while ((int32_t)(millis() - until) < 0) i2s.readBytes((char*)junk, sizeof(junk));
    return true;
}

void micStop() {
    if (!micRunning) return;
    i2s.end();
    micRunning = false;
    pinMode(PIN_LED, INPUT);
}

// Reads `frames` stereo frames into per-slot stats (0 = left, 1 = right).
bool micRead(uint32_t frames, SlotStats out[2]) {
    int32_t buf[2 * 128];
    while (frames > 0) {
        uint32_t chunk = frames > 128 ? 128 : frames;
        size_t got = i2s.readBytes((char*)buf, chunk * 8);
        if (got == 0) return false;
        for (size_t i = 0; i + 1 < got / 4; i += 2) {
            out[0].add(buf[i] >> 8);  // 24-bit sample, left-justified in 32 bits
            out[1].add(buf[i + 1] >> 8);
        }
        frames -= got / 8;
    }
    return true;
}

void testMic() {
    section("7. Microphone (INMP441)");
    if (!micStart()) {
        addCheck("mic", Result::Fail, "I2S driver failed to start");
        return;
    }
    SlotStats s[2];
    bool ok = micRead(MIC_RATE_HZ / 2, s);  // 0.5 s
    micStop();
    if (!ok) {
        addCheck("mic", Result::Fail, "I2S read timed out");
        return;
    }
    for (int k = 0; k < 2; k++) {
        if (s[k].live()) {
            Serial.printf("  %s slot: level %.1f dBFS, peak %.1f dBFS\n", k ? "right" : "left",
                          toDbfs(s[k].acRms()), toDbfs(s[k].peak));
        } else {
            Serial.printf("  %s slot: constant 0x%06lX (no signal)\n", k ? "right" : "left",
                          (unsigned long)(s[k].first & 0xFFFFFF));
        }
    }
    bool left = s[0].live(), right = s[1].live();
    if (left && !right) {
        addCheck("mic", Result::Pass, "audio on the left slot (L/R to GND). Press m and clap to see the level move");
    } else if (right && !left) {
        addCheck("mic", Result::Warn, "audio on the right slot: L/R is high or floating. Tie L/R to GND");
    } else if (left && right) {
        addCheck("mic", Result::Warn, "both slots carry data: L/R may be floating. Tie L/R to GND");
    } else if (s[0].first == 0 && s[1].first == 0) {
        addCheck("mic", Result::Fail,
                 "all zeros: check SD->GPIO%u, SCK->GPIO%u, WS->GPIO%u, VDD->3V3, GND", PIN_MIC_SD, PIN_MIC_SCK,
                 PIN_MIC_WS);
    } else {
        addCheck("mic", Result::Fail, "data line stuck at a constant value: check SD->GPIO%u and the mic's power",
                 PIN_MIC_SD);
    }
}

// Mic stream: audio is read in small chunks (~8 ms) so loop() keeps polling
// buttons; one level line is printed every 100 ms.
SlotStats micAcc[2];
uint32_t micAccStartMs = 0;

void micStreamStep() {
    if (!micRead(128, micAcc)) {
        Serial.println("mic  read timed out");
        return;
    }
    if (millis() - micAccStartMs < 100) return;
    // Bar from -90 dBFS (quiet room) to -10 dBFS (shouting into it).
    double db = toDbfs(micAcc[0].acRms());
    int width = 40, filled = (int)((db + 90) / 80 * width);
    filled = filled < 0 ? 0 : (filled > width ? width : filled);
    char bar[41];
    for (int i = 0; i < width; i++) bar[i] = i < filled ? '#' : '.';
    bar[width] = 0;
    Serial.printf("mic  L %6.1f dBFS |%s| peak %6.1f   R %s\n", db, bar, toDbfs(micAcc[0].peak),
                  micAcc[1].live() ? "has signal (L/R floating?)" : "silent");
    micAcc[0] = SlotStats();
    micAcc[1] = SlotStats();
    micAccStartMs = millis();
}

// ---------------------------------------------------------------------------
// Onboard LED (shares GPIO 8 with mic WS)
// ---------------------------------------------------------------------------

void blinkLed() {
    pinMode(PIN_LED, OUTPUT);
    for (int i = 0; i < 3; i++) {
        digitalWrite(PIN_LED, LOW);
        delay(120);
        digitalWrite(PIN_LED, HIGH);
        delay(120);
    }
    pinMode(PIN_LED, INPUT);
}

// ---------------------------------------------------------------------------
// Self-test, interactive modes, command handling
// ---------------------------------------------------------------------------

enum class Mode { Idle, GuidedButtons, AxisRest, AxisTilt };
Mode mode = Mode::Idle;
bool imuStream = false, micStream = false;
uint32_t lastStreamMs = 0;

size_t guidedNext = 0;
Result guidedResult[BUTTON_COUNT];
double axisRest[3];

void printHelp() {
    Serial.println("\nCommands: r self-test | g guided buttons | i IMU stream | a IMU axis wizard");
    Serial.println("          m mic stream | p raw pin levels | h help");
    Serial.println("Button presses are always logged.");
}

void runSelfTest() {
    micStream = imuStream = false;
    micStop();
    detachButtons();
    Wire.end();
    checkCount = 0;

    Serial.printf("\n######## EchoQuest C3 Super Mini wiring test ########\n");
    Serial.printf("chip %s rev %u, %u MHz, flash %lu MB, MAC %012llX\n", ESP.getChipModel(), ESP.getChipRevision(),
                  (unsigned)ESP.getCpuFreqMHz(), (unsigned long)(ESP.getFlashChipSize() >> 20),
                  (unsigned long long)ESP.getEfuseMac());
    Serial.println("Onboard blue LED blinks 3 times now (GPIO8).");
    blinkLed();

    testButtonIdle();
    testShorts();
    testI2cPullups();
    testI2cScan();
    testImuIdentity();
    testImuRest();
    testMic();
    attachButtons();

    int fails = 0, warns = 0;
    Serial.println("\n== Summary");
    for (size_t i = 0; i < checkCount; i++) {
        Serial.printf("  %-4s  %s\n", resultName(checks[i].result), checks[i].name);
        fails += checks[i].result == Result::Fail;
        warns += checks[i].result == Result::Warn;
    }
    Serial.printf("%s: %d fail, %d warn. Next: press g to check each button.\n",
                  fails ? "WIRING PROBLEMS" : (warns ? "OK WITH WARNINGS" : "ALL GOOD"), fails, warns);
    printHelp();
}

void printPins() {
    Serial.print("pins ");
    for (size_t i = 0; i < BUTTON_COUNT; i++) {
        Serial.printf("%s(G%u)=%s  ", BUTTONS[i].name, BUTTONS[i].pin, buttonRawPressed(i) ? "PRESSED" : "up");
    }
    Serial.printf("SDA=%d SCL=%d\n", digitalRead(PIN_I2C_SDA), digitalRead(PIN_I2C_SCL));
}

void guidedPrompt() {
    if (guidedNext < BUTTON_COUNT) {
        Serial.printf("\n>> Press and release %s (GPIO%u). s = skip, x = stop\n", BUTTONS[guidedNext].name,
                      BUTTONS[guidedNext].pin);
        return;
    }
    Serial.println("\n== Guided button test result");
    int fails = 0;
    for (size_t i = 0; i < BUTTON_COUNT; i++) {
        const ButtonState& st = buttonState[i];
        Serial.printf("  %-4s  %-6s (GPIO%u)  worst bounce: %lu extra edges in %lu us\n",
                      resultName(guidedResult[i]), BUTTONS[i].name, BUTTONS[i].pin, (unsigned long)st.maxBounceEdges,
                      (unsigned long)st.maxBounceUs);
        fails += guidedResult[i] != Result::Pass;
    }
    Serial.println(fails ? "Some buttons failed: see the hints above." : "All buttons wired to the right pins.");
    mode = Mode::Idle;
}

void onButtonEvent(const ButtonEvent& ev) {
    if (mode != Mode::GuidedButtons || !ev.pressed) return;
    if (ev.index == guidedNext) {
        guidedResult[guidedNext] = Result::Pass;
        Serial.printf("   OK: %s responds on GPIO%u\n", BUTTONS[ev.index].name, BUTTONS[ev.index].pin);
        guidedNext++;
        guidedPrompt();
    } else {
        Serial.printf("   Expected %s (GPIO%u), but GPIO%u (%s) responded. If you pressed %s, its wire goes to "
                      "GPIO%u. Try again, or s to skip.\n",
                      BUTTONS[guidedNext].name, BUTTONS[guidedNext].pin, BUTTONS[ev.index].pin,
                      BUTTONS[ev.index].name, BUTTONS[guidedNext].name, BUTTONS[ev.index].pin);
        guidedResult[guidedNext] = Result::Fail;
    }
}

// Signed axis code (+1/+2/+3 = sensor +X/+Y/+Z, negative = inverted) <-> unit vector.
void axisToVec(int code, int v[3]) {
    v[0] = v[1] = v[2] = 0;
    v[abs(code) - 1] = code > 0 ? 1 : -1;
}

int vecToAxis(const int v[3]) {
    for (int k = 0; k < 3; k++)
        if (v[k]) return v[k] > 0 ? k + 1 : -(k + 1);
    return 0;
}

const char* axisName(int code) {
    static const char* names[] = {"-Z", "-Y", "-X", "?", "+X", "+Y", "+Z"};
    return names[code + 3];
}

void axisStep() {
    if (mode == Mode::AxisRest) {
        if (!averageAccel(axisRest)) {
            Serial.println("   IMU read failed.");
            mode = Mode::Idle;
            return;
        }
        int up = dominantAxis(axisRest);
        double tiltDeg = acos(fmin(1.0, fabs(axisRest[up]) /
                                           sqrt(axisRest[0] * axisRest[0] + axisRest[1] * axisRest[1] +
                                                axisRest[2] * axisRest[2]))) * 180 / M_PI;
        Serial.printf("   rest: %+.2f %+.2f %+.2f g -> up is sensor %c%c (%.0f deg off that axis)\n", axisRest[0],
                      axisRest[1], axisRest[2], axisRest[up] >= 0 ? '+' : '-', "XYZ"[up], tiltDeg);
        Serial.println("\n>> Step 2: tip the FORWARD end up by about 45 deg (forward = away from the wrist,");
        Serial.println("   i.e. away from the GY-521 pin header), hold it still, press Enter. x = cancel");
        mode = Mode::AxisTilt;
        return;
    }
    double tilt[3];
    if (!averageAccel(tilt)) {
        Serial.println("   IMU read failed.");
        mode = Mode::Idle;
        return;
    }
    int up = dominantAxis(axisRest);
    double delta[3] = {tilt[0] - axisRest[0], tilt[1] - axisRest[1], tilt[2] - axisRest[2]};
    int fwd = dominantAxis(delta, up);
    if (fabs(delta[fwd]) < 0.25) {
        Serial.println("   Not enough tilt. Tip the forward end up more (~45 deg) and press Enter again.");
        return;
    }
    int upCode = axisRest[up] >= 0 ? up + 1 : -(up + 1);
    int fwdCode = delta[fwd] >= 0 ? fwd + 1 : -(fwd + 1);
    // Body frame: X forward, Y left, Z up (right-handed), so left = up x forward.
    int u[3], f[3], l[3];
    axisToVec(upCode, u);
    axisToVec(fwdCode, f);
    l[0] = u[1] * f[2] - u[2] * f[1];
    l[1] = u[2] * f[0] - u[0] * f[2];
    l[2] = u[0] * f[1] - u[1] * f[0];
    int leftCode = vecToAxis(l);
    Serial.printf("   forward = sensor %s, left = sensor %s, up = sensor %s\n", axisName(fwdCode),
                  axisName(leftCode), axisName(upCode));
    Serial.printf("   For config.h:  constexpr int8_t IMU_AXIS_MAP[3] = {%+d, %+d, %+d};\n", fwdCode, leftCode,
                  upCode);
    Serial.println("   (Provisional until the rest pose and 'forward' are agreed; see the docs.)");
    mode = Mode::Idle;
}

void handleKey(char c) {
    static uint32_t lastEnterMs = 0;
    if (c == '\r' || c == '\n') {
        if (millis() - lastEnterMs < 200) return;  // CR+LF counts once
        lastEnterMs = millis();
        if (mode == Mode::AxisRest || mode == Mode::AxisTilt) axisStep();
        return;
    }
    c = tolower(c);
    if (mode != Mode::Idle) {
        if (c == 'x') {
            Serial.println("   Stopped.");
            mode = Mode::Idle;
        } else if (c == 's' && mode == Mode::GuidedButtons) {
            Serial.printf("   Skipped %s.\n", BUTTONS[guidedNext].name);
            guidedResult[guidedNext] = Result::Fail;
            guidedNext++;
            guidedPrompt();
        }
        return;
    }
    switch (c) {
        case 'r': runSelfTest(); break;
        case 'h': printHelp(); break;
        case 'p': printPins(); break;
        case 'i':
            imuStream = !imuStream && imuReady;
            Serial.println(imuStream ? "IMU stream on (i to stop)" : (imuReady ? "IMU stream off" : "IMU not ready"));
            break;
        case 'm':
            micStream = !micStream;
            if (micStream) {
                micStream = micStart();
                micAcc[0] = micAcc[1] = SlotStats();
                micAccStartMs = millis();
            } else {
                micStop();
            }
            Serial.println(micStream ? "Mic stream on (m to stop). Clap, talk, blow on it." : "Mic stream off");
            break;
        case 'g':
            imuStream = micStream = false;
            micStop();
            for (size_t i = 0; i < BUTTON_COUNT; i++) {
                guidedResult[i] = Result::Fail;
                buttonState[i].maxBounceEdges = buttonState[i].maxBounceUs = 0;
            }
            guidedNext = 0;
            mode = Mode::GuidedButtons;
            Serial.println("\n== Guided button test: press each button once when asked.");
            guidedPrompt();
            break;
        case 'a':
            if (!imuReady) {
                Serial.println("IMU not ready; run r first.");
                break;
            }
            imuStream = micStream = false;
            micStop();
            mode = Mode::AxisRest;
            Serial.println("\n== IMU axis wizard");
            Serial.println(">> Step 1: hold the controller in its rest pose (as a child holds it, nothing");
            Serial.println("   pressed), keep it still, press Enter. x = cancel");
            break;
        default: break;
    }
}

void setup() {
    Serial.begin(115200);
    // Wait up to 5 s for the serial monitor so the boot report isn't lost.
    uint32_t start = millis();
    while (!Serial && millis() - start < 5000) delay(10);
    delay(300);
    buildPinList();
    runSelfTest();
}

void loop() {
    while (Serial.available()) handleKey((char)Serial.read());

    for (size_t i = 0; i < BUTTON_COUNT; i++) {
        ButtonEvent ev;
        if (pollButton(i, ev)) onButtonEvent(ev);
    }

    if (micStream) {
        micStreamStep();
    } else if (imuStream && millis() - lastStreamMs >= 100) {
        lastStreamMs = millis();
        printImuLine();
    } else {
        delay(1);
    }
}
