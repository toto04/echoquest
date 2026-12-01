// Orientation source. Pick the implementation with IMU_DRIVER in config.h.
//   FakeImu     slow sine sweep, so the HID path works without hardware
//   Qmi8658Imu  QMI8658(A) accel + gyro over I2C, fused with a Mahony filter
//   Mpu6050Imu  MPU-6050 (or a register-compatible clone) over I2C, same fusion
#pragma once

#include <stdint.h>

#include "gyro_bias.h"
#include "orientation_filter.h"

struct Orientation {
    float yawDeg = 0;     // -180..180, positive = turn right (clockwise seen from above)
    float pitchDeg = 0;   // -90..90, positive = nose up
    float rollDeg = 0;    // -180..180, positive = right side down
    bool still = false;   // diagnostic only (not sent): IMU detected the board at rest
};

class ImuSource {
   public:
    virtual ~ImuSource() = default;
    virtual bool begin() = 0;
    // Call every loop iteration. Returns false if no fresh sample was
    // available (out keeps the last value).
    virtual bool read(uint32_t nowMs, Orientation& out) = 0;
    virtual const char* name() const = 0;
};

class FakeImu : public ImuSource {
   public:
    bool begin() override { return true; }
    bool read(uint32_t nowMs, Orientation& out) override;
    const char* name() const override { return "FakeImu (sine sweep)"; }
};

// Shared by the real 6-axis sensors: gyro-bias calibration at boot, bias
// tracking at rest, axis remap (IMU_AXIS_MAP) and Mahony fusion. A driver only
// implements the three chip-specific hooks.
class FusedImu : public ImuSource {
   public:
    // Configures the sensor, then measures gyro bias. Waits up to a few
    // seconds for the board to be still; the bias keeps being refined
    // afterwards whenever the board rests (see gyro_bias.h).
    bool begin() override;
    bool read(uint32_t nowMs, Orientation& out) override;

   protected:
    // Checks the chip's identity, resets and configures it. Logs and returns
    // false on failure. The I2C bus is already started.
    virtual bool initSensor() = 0;
    // Sets `ready` when a new sample is waiting. Returns false on an I2C error.
    virtual bool sampleReady(bool& ready) = 0;
    // Reads one sample in the sensor's own axes: accel in g, gyro in deg/s.
    virtual bool readSensor(float accel[3], float gyroDps[3]) = 0;

   private:
    // readSensor() remapped to the body frame.
    bool readSample(float accel[3], float gyroDps[3]);
    // Waits for a new sample (up to timeoutMs). Returns false on timeout or I2C error.
    bool waitSample(float accel[3], float gyroDps[3], uint32_t timeoutMs);

    orientation::MahonyFilter filter_;
    orientation::GyroBiasTracker biasTracker_;
    uint32_t lastSampleUs_ = 0;
    uint32_t lastLogMs_ = 0;
    bool ok_ = false;
    bool biasTrusted_ = false;   // boot calibration or tracker has measured the bias at rest
    uint32_t errorCount_ = 0;
};

class Qmi8658Imu : public FusedImu {
   public:
    const char* name() const override { return "QMI8658 + Mahony"; }

   protected:
    bool initSensor() override;
    bool sampleReady(bool& ready) override;
    bool readSensor(float accel[3], float gyroDps[3]) override;
};

class Mpu6050Imu : public FusedImu {
   public:
    const char* name() const override { return name_; }

   protected:
    bool initSensor() override;
    bool sampleReady(bool& ready) override;
    bool readSensor(float accel[3], float gyroDps[3]) override;

   private:
    const char* name_ = "MPU-6050 + Mahony";
};

// Returns the implementation selected by IMU_DRIVER. Never returns null.
ImuSource& createImu();
