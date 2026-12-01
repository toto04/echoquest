// FusedImu: what every real 6-axis sensor shares. Gyro-bias calibration at
// boot, bias tracking at rest, axis remap and Mahony fusion. The drivers
// (imu_qmi8658.cpp, imu_mpu6050.cpp) only talk to their chip.
#include <Arduino.h>

#include "config.h"
#include "i2c_bus.h"
#include "imu.h"
#include "log.h"

namespace {

constexpr uint32_t MAX_DT_US = 50000;   // ignore longer gaps (e.g. after a stall)
// The gyro output settles after power-up; samples in this window are discarded.
constexpr uint32_t GYRO_SETTLE_MS = 300;

}  // namespace

bool FusedImu::readSample(float accel[3], float gyroDps[3]) {
    float sensorAccel[3], sensorGyro[3];
    if (!readSensor(sensorAccel, sensorGyro)) return false;
    orientation::remapAxes(IMU_AXIS_MAP, sensorAccel, accel);
    orientation::remapAxes(IMU_AXIS_MAP, sensorGyro, gyroDps);
    return true;
}

bool FusedImu::waitSample(float accel[3], float gyroDps[3], uint32_t timeoutMs) {
    for (uint32_t t0 = millis(); millis() - t0 < timeoutMs;) {
        bool ready = false;
        if (!sampleReady(ready)) return false;
        if (ready) return readSample(accel, gyroDps);
        delayMicroseconds(500);
    }
    return false;
}

bool FusedImu::begin() {
    i2c_bus::begin();
    filter_ = orientation::MahonyFilter(IMU_FILTER_KP);
    if (!initSensor()) return false;

    // Discard samples while the gyro settles after power-up.
    float a[3], g[3];
    for (uint32_t t0 = millis(); millis() - t0 < GYRO_SETTLE_MS;) waitSample(a, g, 20);

    // Gyro bias: average a window of samples while the board is still. Retry a
    // few windows if it moved; fall back to the stillest window. Any residual
    // error is removed later by the bias tracker whenever the board rests.
    float bestBias[3] = {0, 0, 0}, bestAccel[3] = {0, 0, 1};
    float bestSpread = 1e9f;
    for (uint8_t attempt = 0; attempt < IMU_CALIBRATION_ATTEMPTS; attempt++) {
        float sumG[3] = {0, 0, 0}, sumA[3] = {0, 0, 0};
        float minG[3] = {1e9f, 1e9f, 1e9f}, maxG[3] = {-1e9f, -1e9f, -1e9f};
        uint16_t n = 0;
        for (uint16_t tries = 0; n < IMU_CALIBRATION_SAMPLES && tries < IMU_CALIBRATION_SAMPLES * 2; tries++) {
            if (!waitSample(a, g, 20)) continue;
            for (int i = 0; i < 3; i++) {
                sumA[i] += a[i];
                sumG[i] += g[i];
                if (g[i] < minG[i]) minG[i] = g[i];
                if (g[i] > maxG[i]) maxG[i] = g[i];
            }
            n++;
        }
        if (n < IMU_CALIBRATION_SAMPLES / 2) {
            LOG("imu", "%s produced only %u samples during calibration", name(), n);
            return false;
        }
        float spread = 0;
        for (int i = 0; i < 3; i++)
            if (maxG[i] - minG[i] > spread) spread = maxG[i] - minG[i];
        if (spread < bestSpread) {
            bestSpread = spread;
            for (int i = 0; i < 3; i++) {
                bestBias[i] = sumG[i] / n;
                bestAccel[i] = sumA[i] / n;
            }
        }
        LOG("imu", "calibration %u: bias %.2f %.2f %.2f dps (spread %.1f dps)%s", attempt + 1, sumG[0] / n,
            sumG[1] / n, sumG[2] / n, spread, spread <= IMU_CALIBRATION_MAX_SPREAD_DPS ? "" : ", moving: retrying");
        if (spread <= IMU_CALIBRATION_MAX_SPREAD_DPS) break;
    }
    // A window taken while moving is no bias estimate at all (tens of dps off);
    // zero is closer. The tracker measures the real one at the first rest.
    biasTrusted_ = bestSpread <= IMU_CALIBRATION_MAX_SPREAD_DPS;
    if (!biasTrusted_) {
        LOG("imu", "WARNING: board never still during calibration; bias will be measured the first time it rests");
        for (int i = 0; i < 3; i++) bestBias[i] = 0;
    }
    biasTracker_.reset(bestBias, biasTrusted_);
    filter_.initFromAccel(bestAccel[0], bestAccel[1], bestAccel[2]);
    lastSampleUs_ = micros();
    ok_ = true;
    return true;
}

bool FusedImu::read(uint32_t, Orientation& out) {
    if (!ok_) return false;
    bool ready = false;
    if (!sampleReady(ready)) {
        if (errorCount_++ % 1000 == 0) LOG("imu", "I2C read error (%lu so far)", (unsigned long)errorCount_);
        return false;
    }
    if (!ready) return false;

    float a[3], g[3];
    if (!readSample(a, g)) return false;

    uint32_t nowUs = micros();
    uint32_t dtUs = nowUs - lastSampleUs_;
    lastSampleUs_ = nowUs;
    if (dtUs > MAX_DT_US) dtUs = MAX_DT_US;

    const float dt = dtUs * 1e-6f;
    // At rest: learn the bias and don't integrate the gyro, so yaw can't creep.
    // The accelerometer still corrects pitch/roll.
    const bool still = biasTracker_.update(g, a, dt);
    const float* bias = biasTracker_.bias();
    if (!biasTrusted_ && biasTracker_.trusted()) {
        biasTrusted_ = true;
        LOG("imu", "bias measured at rest: %.2f %.2f %.2f dps", bias[0], bias[1], bias[2]);
    }
    float rate[3];
    for (int i = 0; i < 3; i++) rate[i] = still ? 0.0f : (g[i] - bias[i]) * orientation::DEG_TO_RAD_F;
    filter_.update(rate[0], rate[1], rate[2], a[0], a[1], a[2], dt);

    orientation::Euler e = filter_.euler();
    out.yawDeg = e.yawDeg;
    out.pitchDeg = e.pitchDeg;
    out.rollDeg = e.rollDeg;
    out.still = still;

#if ECHO_DEBUG
    const uint32_t nowMs = millis();
    if (nowMs - lastLogMs_ >= LOG_INPUT_INTERVAL_MS) {
        lastLogMs_ = nowMs;
        LOG("imu", "%s bias %.3f %.3f %.3f dps | gyro-bias %.2f %.2f %.2f dps | |a| %.3f g",
            still ? "STILL " : "moving", bias[0], bias[1], bias[2], g[0] - bias[0], g[1] - bias[1], g[2] - bias[2],
            sqrtf(a[0] * a[0] + a[1] * a[1] + a[2] * a[2]));
    }
#endif
    return true;
}
