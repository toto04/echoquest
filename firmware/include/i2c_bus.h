// Shared I2C bus (Wire on I2C_PIN_SDA/SCL). Used only from the loop task, so
// no locking. Register reads end the write phase with a STOP before reading:
// the AXS5106L touch controller is unreliable with a repeated start.
#pragma once

#include <Arduino.h>
#include <Wire.h>

#include "config.h"
#include "log.h"

namespace i2c_bus {

// Bus clear (I2C spec 3.1.16). If the chip resets in the middle of a read
// (flashing does that), a sensor that kept its power can be left driving SDA
// low, waiting for the clocks to finish its byte, and every transfer after
// boot fails. Up to 9 clocks let it finish; a STOP then resets its state.
// Returns true if SDA was stuck.
inline bool clearBus() {
    pinMode(I2C_PIN_SDA, INPUT_PULLUP);
    pinMode(I2C_PIN_SCL, OUTPUT_OPEN_DRAIN);
    digitalWrite(I2C_PIN_SCL, HIGH);
    delayMicroseconds(10);
    const bool stuck = digitalRead(I2C_PIN_SDA) == LOW;
    for (int i = 0; i < 9 && digitalRead(I2C_PIN_SDA) == LOW; i++) {
        digitalWrite(I2C_PIN_SCL, LOW);
        delayMicroseconds(10);
        digitalWrite(I2C_PIN_SCL, HIGH);
        delayMicroseconds(10);
    }
    // STOP: SDA rises while SCL is high.
    pinMode(I2C_PIN_SDA, OUTPUT_OPEN_DRAIN);
    digitalWrite(I2C_PIN_SCL, LOW);
    delayMicroseconds(10);
    digitalWrite(I2C_PIN_SDA, LOW);
    delayMicroseconds(10);
    digitalWrite(I2C_PIN_SCL, HIGH);
    delayMicroseconds(10);
    digitalWrite(I2C_PIN_SDA, HIGH);
    delayMicroseconds(10);
    pinMode(I2C_PIN_SDA, INPUT);
    pinMode(I2C_PIN_SCL, INPUT);
    return stuck;
}

inline void begin() {
    static bool started = false;
    if (started) return;
    started = true;
    if (clearBus()) LOG("i2c", "SDA was held low at boot (reset mid-transfer); bus cleared");
    Wire.begin(I2C_PIN_SDA, I2C_PIN_SCL, 400000);
    Wire.setTimeOut(20);
}

inline bool readRegs(uint8_t addr, uint8_t reg, uint8_t* buf, size_t len) {
    Wire.beginTransmission(addr);
    Wire.write(reg);
    if (Wire.endTransmission(true) != 0) return false;
    if (Wire.requestFrom(addr, len) != len) return false;
    for (size_t i = 0; i < len; i++) buf[i] = (uint8_t)Wire.read();
    return true;
}

inline bool writeReg(uint8_t addr, uint8_t reg, uint8_t value) {
    Wire.beginTransmission(addr);
    Wire.write(reg);
    Wire.write(value);
    return Wire.endTransmission(true) == 0;
}

}  // namespace i2c_bus
