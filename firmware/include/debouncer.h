// Button debouncers. Pure logic, unit-tested in test/test_logic.
//   Debouncer           a new level is accepted once it has been stable for
//                       `debounceMs` (adds that much latency to every change)
//   FirstEdgeDebouncer  a change is accepted on its first edge, then the input
//                       is ignored for `lockoutMs` (no latency; bounce and a
//                       too-fast repeat inside the lockout are swallowed)
// Both take the raw level (true = pressed) and the time in ms, and return the
// debounced level.
#pragma once

#include <stdint.h>

class Debouncer {
   public:
    explicit Debouncer(uint32_t debounceMs = 10) : debounceMs_(debounceMs) {}

    // Feed the raw level (true = pressed) and the current time. Returns the debounced level.
    bool update(bool raw, uint32_t nowMs) {
        if (raw != lastRaw_) {
            lastRaw_ = raw;
            changedAtMs_ = nowMs;
        } else if (raw != stable_ && (uint32_t)(nowMs - changedAtMs_) >= debounceMs_) {
            stable_ = raw;
        }
        return stable_;
    }

    bool pressed() const { return stable_; }

   private:
    uint32_t debounceMs_;
    uint32_t changedAtMs_ = 0;
    bool lastRaw_ = false;
    bool stable_ = false;
};

class FirstEdgeDebouncer {
   public:
    explicit FirstEdgeDebouncer(uint32_t lockoutMs = 40) : lockoutMs_(lockoutMs) {}

    bool update(bool raw, uint32_t nowMs) {
        if (raw == stable_) return stable_;
        // Inside the lockout after the last accepted change: bounce, ignore it.
        // If the level is still different when the lockout ends (a tap shorter
        // than the lockout), it is accepted then, so no press or release is lost.
        if (changed_ && (uint32_t)(nowMs - changedAtMs_) < lockoutMs_) return stable_;
        stable_ = raw;
        changedAtMs_ = nowMs;
        changed_ = true;
        return stable_;
    }

    bool pressed() const { return stable_; }

   private:
    uint32_t lockoutMs_;
    uint32_t changedAtMs_ = 0;
    bool changed_ = false;   // no change accepted yet: the first edge is never locked out
    bool stable_ = false;
};
