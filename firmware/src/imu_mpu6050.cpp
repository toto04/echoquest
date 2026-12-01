// MPU-6050 driver: register-level, polled, on the shared I2C bus. Fusion and
// calibration live in FusedImu (imu_fused.cpp).
//
// Most "MPU-6050" breakouts carry a clone or an MPU-6500. They share every
// register used here, so any known WHO_AM_I is accepted; an unknown one only
// logs a warning, and the calibration then shows whether the data is sane.
#include <Arduino.h>

#include "config.h"
#include "i2c_bus.h"
#include "imu.h"
#include "log.h"

namespace {

constexpr uint8_t REG_SMPLRT_DIV = 0x19;     // sample rate = gyro rate / (1 + div)
constexpr uint8_t REG_CONFIG = 0x1A;         // DLPF_CFG in bits 2:0
constexpr uint8_t REG_GYRO_CONFIG = 0x1B;    // FS_SEL in bits 4:3
constexpr uint8_t REG_ACCEL_CONFIG = 0x1C;   // AFS_SEL in bits 4:3
constexpr uint8_t REG_ACCEL_CONFIG2 = 0x1D;  // MPU-6500 family only: accel low-pass
constexpr uint8_t REG_INT_ENABLE = 0x38;
constexpr uint8_t REG_INT_STATUS = 0x3A;     // bit0 data ready, cleared by reading
constexpr uint8_t REG_ACCEL_XOUT_H = 0x3B;   // accel XYZ, temp, gyro XYZ: 14 bytes big-endian
constexpr uint8_t REG_PWR_MGMT_1 = 0x6B;
constexpr uint8_t REG_WHO_AM_I = 0x75;

constexpr uint8_t PWR_RESET = 0x80;
constexpr uint8_t PWR_CLOCK_PLL_GYRO_X = 0x01;   // awake, clocked from the X gyro PLL
constexpr uint8_t DLPF_98HZ = 0x02;              // gyro 98 Hz / accel 94 Hz, gyro rate 1 kHz, ~3 ms delay
constexpr uint8_t SMPLRT_DIV_200HZ = 4;          // 1 kHz / 5 = 200 Hz
constexpr uint8_t GYRO_FS_1000DPS = 0x10;        // fast shakes by a child stay in range
constexpr uint8_t ACCEL_FS_4G = 0x08;
constexpr uint8_t ACCEL_CONFIG2_99HZ = 0x02;
constexpr uint8_t INT_DATA_READY = 0x01;

constexpr float ACCEL_LSB_PER_G = 8192.0f;   // +-4 g
constexpr float GYRO_LSB_PER_DPS = 32.8f;    // +-1000 dps

const char* chipName(uint8_t who) {
    switch (who) {
        case 0x68: return "MPU-6050";
        case 0x70: return "MPU-6500";
        case 0x71: return "MPU-9250";
        case 0x72: return "MPU-6050 clone (0x72)";
        case 0x73: return "MPU-9255";
        case 0x98: return "MPU-6050 clone (0x98)";
        default: return nullptr;
    }
}

}  // namespace

bool Mpu6050Imu::initSensor() {
    uint8_t who = 0;
    if (!i2c_bus::readRegs(MPU6050_I2C_ADDR, REG_WHO_AM_I, &who, 1)) {
        LOG("imu", "MPU-6050 not responding at 0x%02X", MPU6050_I2C_ADDR);
        return false;
    }
    const char* chip = chipName(who);
    if (chip) {
        LOG("imu", "WHO_AM_I 0x%02X: %s", who, chip);
    } else {
        LOG("imu", "WARNING: unknown WHO_AM_I 0x%02X, treating it as an MPU-6050", who);
    }
    if (who == 0x68) name_ = "MPU-6050 + Mahony";
    else if (who == 0x70) name_ = "MPU-6500 + Mahony";
    else name_ = "MPU-6050 clone + Mahony";

    i2c_bus::writeReg(MPU6050_I2C_ADDR, REG_PWR_MGMT_1, PWR_RESET);
    delay(100);
    bool ok = i2c_bus::writeReg(MPU6050_I2C_ADDR, REG_PWR_MGMT_1, PWR_CLOCK_PLL_GYRO_X) &&
              i2c_bus::writeReg(MPU6050_I2C_ADDR, REG_CONFIG, DLPF_98HZ) &&
              i2c_bus::writeReg(MPU6050_I2C_ADDR, REG_SMPLRT_DIV, SMPLRT_DIV_200HZ) &&
              i2c_bus::writeReg(MPU6050_I2C_ADDR, REG_GYRO_CONFIG, GYRO_FS_1000DPS) &&
              i2c_bus::writeReg(MPU6050_I2C_ADDR, REG_ACCEL_CONFIG, ACCEL_FS_4G) &&
              i2c_bus::writeReg(MPU6050_I2C_ADDR, REG_INT_ENABLE, INT_DATA_READY);
    // On a genuine MPU-6050 0x1D is a different (motion-detection) register.
    if (ok && who != 0x68) ok = i2c_bus::writeReg(MPU6050_I2C_ADDR, REG_ACCEL_CONFIG2, ACCEL_CONFIG2_99HZ);
    if (!ok) LOG("imu", "MPU-6050 configuration write failed");
    return ok;
}

bool Mpu6050Imu::sampleReady(bool& ready) {
    uint8_t status = 0;
    if (!i2c_bus::readRegs(MPU6050_I2C_ADDR, REG_INT_STATUS, &status, 1)) return false;
    ready = status & INT_DATA_READY;
    return true;
}

bool Mpu6050Imu::readSensor(float accel[3], float gyroDps[3]) {
    uint8_t raw[14];
    if (!i2c_bus::readRegs(MPU6050_I2C_ADDR, REG_ACCEL_XOUT_H, raw, sizeof(raw))) return false;
    for (int i = 0; i < 3; i++) {
        accel[i] = (int16_t)((raw[i * 2] << 8) | raw[i * 2 + 1]) / ACCEL_LSB_PER_G;
        gyroDps[i] = (int16_t)((raw[8 + i * 2] << 8) | raw[9 + i * 2]) / GYRO_LSB_PER_DPS;
    }
    return true;
}
