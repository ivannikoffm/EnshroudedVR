// r4_fovrestore.h — R4 owner-bound original FOV snapshot and safe restore helper.
// Intended production location: src/proxy/r4_fovrestore.h, next to xr.cpp.
//
// Pure-CPU C++17 header-only policy with zero Windows / OpenXR / Vulkan / game-memory
// dependencies: both xr.cpp and standalone CPU unit tests compile this exact implementation.
#ifndef R4_FOVRESTORE_H
#define R4_FOVRESTORE_H

#include <algorithm>
#include <cmath>
#include <cstdint>

namespace r4fov {

constexpr float kRad2Deg = 57.29578f;
constexpr float kMinGameFov = 0.3f;
constexpr float kMaxGameFov = 2.8f;
constexpr float kMinWantFov = 0.3f;
constexpr float kMaxWantFov = 2.7f;

inline bool is_valid_game_fov(float v) {
    return std::isfinite(v) && v > kMinGameFov && v < kMaxGameFov;
}

inline bool is_valid_want(float v) {
    return std::isfinite(v) && v > kMinWantFov && v <= kMaxWantFov;
}

struct Ops {
    bool (*read_f)(uint64_t addr, float* out, void* ctx) = nullptr;
    void (*write_f)(uint64_t addr, float val, void* ctx) = nullptr;
    void (*set_render_fov)(float val, void* ctx) = nullptr;
    void (*set_write)(int slot, uint32_t off, float val, void* ctx) = nullptr;
    void* ctx = nullptr;
};

struct State {
    bool has_snapshot = false;
    uint64_t owner_obj = 0;
    uint32_t owner_fov_off = 0;
    float orig_fov = 0.f;
    bool wrote_render = false;
    bool wrote_mem = false;
    bool wrote_deg = false;
    uint32_t deg_off = 0;
    bool wrote_copies[3] = {false, false, false};
    uint32_t copy_offs[3] = {0, 0, 0};
};

struct Input {
    bool fov_ovr = false;
    bool hmd_fov_ok = false;
    bool camhook_fov_ok = false;
    uint64_t obj = 0;
    uint32_t fov_off = 0;
    float want = 0.f;
    int fov_mode = 0;
    bool cf_matches_fov_off = false;
    uint32_t cf_deg_off = 0;
    uint32_t cf_copy_offs[3] = {0, 0, 0};
};

struct StepResult {
    bool override_active = false;
    float effective_fov = 0.f;
    bool snapshot_acquired = false;
    bool restored = false;
    bool failed_closed = false;
    bool owner_reset = false;
};

namespace detail {

inline bool any_copy_written(const State& s) {
    return s.wrote_copies[0] || s.wrote_copies[1] || s.wrote_copies[2];
}

inline bool any_mem_written(const State& s) {
    return s.wrote_mem || s.wrote_deg || any_copy_written(s);
}

inline bool has_active_state(const State& s) {
    return s.has_snapshot || s.wrote_render || any_mem_written(s);
}

inline void clear_mem_flags(State& s) {
    s.wrote_mem = false;
    s.wrote_deg = false;
    s.deg_off = 0;
    for (int i = 0; i < 3; ++i) {
        s.wrote_copies[i] = false;
        s.copy_offs[i] = 0;
    }
}

inline void reset_state(State& s) {
    s.has_snapshot = false;
    s.owner_obj = 0;
    s.owner_fov_off = 0;
    s.orig_fov = 0.f;
    s.wrote_render = false;
    clear_mem_flags(s);
}

inline void kill_writers(const Ops& ops) {
    if (ops.set_render_fov) {
        ops.set_render_fov(0.f, ops.ctx);
    }
    if (ops.set_write) {
        ops.set_write(0, 0u, 0.f, ops.ctx);
        ops.set_write(1, 0u, 0.f, ops.ctx);
    }
}

inline bool restore_written_fields(const State& s, uint64_t obj, uint32_t fov_off,
                                   const Ops& ops, float* out_game_fov) {
    if (!s.has_snapshot || !is_valid_game_fov(s.orig_fov)) {
        return false;
    }
    if (!any_mem_written(s)) {
        return false;
    }
    if (obj == 0 || obj != s.owner_obj || fov_off == 0 || fov_off != s.owner_fov_off) {
        return false;
    }
    if (ops.write_f) {
        if (s.wrote_mem) {
            ops.write_f(obj + fov_off, s.orig_fov, ops.ctx);
        }
        if (s.wrote_deg && s.deg_off != 0) {
            ops.write_f(obj + s.deg_off, s.orig_fov * kRad2Deg, ops.ctx);
        }
        for (int i = 0; i < 3; ++i) {
            if (s.wrote_copies[i] && s.copy_offs[i] != 0) {
                ops.write_f(obj + s.copy_offs[i], s.orig_fov, ops.ctx);
            }
        }
    }
    if (out_game_fov) {
        *out_game_fov = s.orig_fov;
    }
    return true;
}

inline bool passive_read(uint64_t obj, uint32_t fov_off, const Ops& ops, float* out_game_fov) {
    if (obj == 0 || fov_off == 0 || !ops.read_f) {
        return false;
    }
    float gf = 0.f;
    if (ops.read_f(obj + fov_off, &gf, ops.ctx) && is_valid_game_fov(gf)) {
        if (out_game_fov) {
            *out_game_fov = gf;
        }
        return true;
    }
    return false;
}

inline bool disable_and_restore(State& state, uint64_t obj, uint32_t fov_off,
                                const Ops& ops, float* out_game_fov) {
    kill_writers(ops);
    const bool had_mem = any_mem_written(state);
    const bool had_snap = state.has_snapshot;
    const float prev_orig = state.orig_fov;
    const uint64_t prev_owner = state.owner_obj;
    const uint32_t prev_off = state.owner_fov_off;

    const bool restored = restore_written_fields(state, obj, fov_off, ops, out_game_fov);
    if (!restored && !had_mem) {
        const bool read_ok = passive_read(obj, fov_off, ops, out_game_fov);
        if (!read_ok && had_snap && obj != 0 && obj == prev_owner &&
            fov_off == prev_off && is_valid_game_fov(prev_orig) && out_game_fov) {
            *out_game_fov = prev_orig;
        }
    }
    reset_state(state);
    return restored;
}

}  // namespace detail

inline bool on_disengage(State& state, uint64_t obj, uint32_t fov_off,
                         const Ops& ops, float* out_game_fov) {
    detail::kill_writers(ops);
    const bool restored = detail::restore_written_fields(state, obj, fov_off, ops, out_game_fov);
    if (!restored && state.has_snapshot && !detail::any_mem_written(state) &&
        obj != 0 && obj == state.owner_obj && fov_off != 0 && fov_off == state.owner_fov_off &&
        is_valid_game_fov(state.orig_fov)) {
        if (out_game_fov) {
            *out_game_fov = state.orig_fov;
        }
    }
    detail::reset_state(state);
    return restored;
}

inline StepResult step(State& state, const Input& in, const Ops& ops, float* out_game_fov) {
    StepResult res{};

    // 1. Owner change: never restore old orig_fov onto a different or null object/offset.
    if (detail::has_active_state(state) &&
        (in.obj != state.owner_obj || in.fov_off != state.owner_fov_off)) {
        detail::kill_writers(ops);
        detail::reset_state(state);
        res.owner_reset = true;
        if (in.obj == 0 || in.fov_off == 0) {
            res.failed_closed = in.fov_ovr && in.hmd_fov_ok && (in.fov_off != 0);
            return res;
        }
    }

    // 2. Override disabled or prerequisites missing -> disarm writers, restore matching owner if written, else passive read.
    if (!in.fov_ovr || !in.hmd_fov_ok || in.fov_off == 0) {
        res.restored = detail::disable_and_restore(state, in.obj, in.fov_off, ops, out_game_fov);
        return res;
    }

    // 3. Invalid desired FOV -> fail closed, kill writers, safely restore only if memory was overwritten on same owner.
    if (!is_valid_want(in.want)) {
        res.restored = detail::disable_and_restore(state, in.obj, in.fov_off, ops, out_game_fov);
        res.failed_closed = true;
        return res;
    }

    // 4. Render-hook path (S8b): CamObj memory remains untouched.
    if (in.camhook_fov_ok) {
        if (detail::any_mem_written(state)) {
            res.restored = detail::restore_written_fields(state, in.obj, in.fov_off, ops, out_game_fov);
            if (ops.set_write) {
                ops.set_write(0, 0u, 0.f, ops.ctx);
                ops.set_write(1, 0u, 0.f, ops.ctx);
            }
            detail::clear_mem_flags(state);
        }
        if (in.obj != 0 && !state.has_snapshot) {
            float gf = 0.f;
            if (ops.read_f && ops.read_f(in.obj + in.fov_off, &gf, ops.ctx) && is_valid_game_fov(gf)) {
                state.has_snapshot = true;
                state.orig_fov = gf;
                res.snapshot_acquired = true;
                if (out_game_fov) {
                    *out_game_fov = gf;
                }
            }
        }
        if (ops.set_render_fov) {
            ops.set_render_fov(in.want, ops.ctx);
        }
        state.wrote_render = true;
        state.owner_obj = in.obj;
        state.owner_fov_off = in.fov_off;
        res.override_active = true;
        res.effective_fov = in.want;
        return res;
    }

    // 5. Fallback CamObj write path: require non-null obj and valid snapshot before any write.
    if (in.obj == 0) {
        detail::kill_writers(ops);
        detail::reset_state(state);
        res.failed_closed = true;
        return res;
    }

    if (!state.has_snapshot) {
        float gf = 0.f;
        if (ops.read_f && ops.read_f(in.obj + in.fov_off, &gf, ops.ctx) && is_valid_game_fov(gf)) {
            state.has_snapshot = true;
            state.owner_obj = in.obj;
            state.owner_fov_off = in.fov_off;
            state.orig_fov = gf;
            res.snapshot_acquired = true;
            if (out_game_fov) {
                *out_game_fov = gf;
            }
        }
    }

    if (!state.has_snapshot) {
        detail::kill_writers(ops);
        detail::reset_state(state);
        res.failed_closed = true;
        return res;
    }

    if (state.wrote_render) {
        if (ops.set_render_fov) {
            ops.set_render_fov(0.f, ops.ctx);
        }
        state.wrote_render = false;
    }

    if (ops.set_write) {
        ops.set_write(0, in.fov_off, in.want, ops.ctx);
    }
    if (ops.write_f) {
        ops.write_f(in.obj + in.fov_off, in.want, ops.ctx);
    }
    state.wrote_mem = true;

    if (in.fov_mode != 0 && in.cf_matches_fov_off) {
        if (in.cf_deg_off != 0) {
            if (ops.set_write) {
                ops.set_write(1, in.cf_deg_off, in.want * kRad2Deg, ops.ctx);
            }
            if (ops.write_f) {
                ops.write_f(in.obj + in.cf_deg_off, in.want * kRad2Deg, ops.ctx);
            }
            state.wrote_deg = true;
            state.deg_off = in.cf_deg_off;
        } else if (state.wrote_deg && ops.set_write) {
            ops.set_write(1, 0u, 0.f, ops.ctx);
        }
        for (int i = 0; i < 3; ++i) {
            if (in.cf_copy_offs[i] != 0) {
                if (ops.write_f) {
                    ops.write_f(in.obj + in.cf_copy_offs[i], in.want, ops.ctx);
                }
                state.wrote_copies[i] = true;
                state.copy_offs[i] = in.cf_copy_offs[i];
            }
        }
    } else if (state.wrote_deg && ops.set_write) {
        ops.set_write(1, 0u, 0.f, ops.ctx);
    }

    res.override_active = true;
    res.effective_fov = in.want;
    return res;
}

}  // namespace r4fov

#endif  // R4_FOVRESTORE_H
