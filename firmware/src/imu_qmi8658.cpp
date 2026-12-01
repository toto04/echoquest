// QMI8658(A) driver: register-level, polled, on the shared I2C bus. Fusion and
// calibration live in FusedImu (imu_fused.cpp).
// Register values follow Waveshare's ESP32-C6-Touch-LCD-1.47 factory firmware
// and the QMI8658A datasheet.
#include <Arduino.h>

#include "config.h"
#include "i2c_bus.h"
#include "imu.h"
#include "log.h"

namespace {

constexpr uint8_t REG_WHO_AM_I = 0x00;   // reads 0x05
constexpr uint8_t REG_CTRL1 = 0x02;      // serial interface
constexpr uint8_t REG_CTRL2 = 0x03;      // accel full scale + ODR
constexpr uint8_t REG_CTRL3 = 0x04;      // gyro full scale + ODR
constexpr uint8_t REG_CTRL7 = 0x08;      // sensor enable
constexpr uint8_t REG_STATUS0 = 0x2E;    // bit0 accel ready, bit1 gyro ready
constexpr uint8_t REG_AX_L = 0x35;       // AX..AZ, GX..GZ: 12 bytes little-endian
constexpr uint8_t REG_RESET = 0x60;

constexpr uint8_t WHO_AM_I_VALUE = 0x05;
constexpr uint8_t CTRL1_ADDR_AUTO_INCREMENT = 0x40;   // little-endian, auto-increment
constexpr uint8_t CTRL2_ACCEL_4G_224HZ = 0x15;        // aFS = +-4 g, ODR ~224 Hz
constexpr uint8_t CTRL3_GYRO_512DPS_224HZ = 0x55;     // gFS = +-512 dps, ODR ~224 Hz
constexpr uint8_t CTRL7_ACCEL_GYRO_ON = 0x03;
constexpr uint8_t RESET_COMMAND = 0xB0;

constexpr float ACCEL_LSB_PER_G = 8192.0f;   // +-4 g
constexpr float GYRO_LSB_PER_DPS = 64.0f;    // +-512 dps

}  // namespace

bool Qmi8658Imu::initSensor() {
    uint8_t id = 0;
    if (!i2c_bus::readRegs(QMI8658_I2C_ADDR, REG_WHO_AM_I, &id, 1)) {
        LOG("imu", "QMI8658 not responding at 0x%02X", QMI8658_I2C_ADDR);
        return false;
    }
    if (id != WHO_AM_I_VALUE) {
        LOG("imu", "unexpected WHO_AM_I 0x%02X (want 0x%02X)", id, WHO_AM_I_VALUE);
        return false;
    }
    i2c_bus::writeReg(QMI8658_I2C_ADDR, REG_RESET, RESET_COMMAND);
    delay(20);
    bool ok = i2c_bus::writeReg(QMI8658_I2C_ADDR, REG_CTRL1, CTRL1_ADDR_AUTO_INCREMENT) &&
              i2c_bus::writeReg(QMI8658_I2C_ADDR, REG_CTRL2, CTRL2_ACCEL_4G_224HZ) &&
              i2c_bus::writeReg(QMI8658_I2C_ADDR, REG_CTRL3, CTRL3_GYRO_512DPS_224HZ) &&
              i2c_bus::writeReg(QMI8658_I2C_ADDR, REG_CTRL7, CTRL7_ACCEL_GYRO_ON);
    if (!ok) LOG("imu", "QMI8658 configuration write failed");
    return ok;
}

bool Qmi8658Imu::sampleReady(bool& ready) {
    uint8_t status = 0;
    if (!i2c_bus::readRegs(QMI8658_I2C_ADDR, REG_STATUS0, &status, 1)) return false;
    ready = status & 0x02;   // new gyro sample
    return true;
}

bool Qmi8658Imu::readSensor(float accel[3], float gyroDps[3]) {
    uint8_t raw[12];
    if (!i2c_bus::readRegs(QMI8658_I2C_ADDR, REG_AX_L, raw, sizeof(raw))) return false;
    for (int i = 0; i < 3; i++) {
        accel[i] = (int16_t)(raw[i * 2] | (raw[i * 2 + 1] << 8)) / ACCEL_LSB_PER_G;
        gyroDps[i] = (int16_t)(raw[6 + i * 2] | (raw[7 + i * 2] << 8)) / GYRO_LSB_PER_DPS;
    }
    return true;
}
