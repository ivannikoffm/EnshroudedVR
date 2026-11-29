// r2_projsel.h — R2 staging seam (revision 3, R2-EDGES): ONE projection decision for the composed layer, ONE
// post-outcome diagnostic commit for the [vr] report, and the observed-identity lifecycle of EnshroudedVR's XR
// present path (xr.cpp). Intended production location: src/proxy/r2_projsel.h, next to xr.cpp, the only caller.
//
// Problem this replaces (xr.cpp R1-post, lines 1242-1244 / 1362-1365 / 1542-1545): the GPU projection matrix was
// re-read every present and, when the read failed or the magnitudes were implausible, the PREVIOUS tan values
// survived (`g.mat_tr`/`g.mat_tu` sticky) and were still selected, because the only test was
// `g.mat_proj && g.mat_tu > 0.f`. The diagnostic then printed MATRIX from the *requested* flag.
//
// What revision 3 enforces (revision 2 text kept where still true)
//  1. STRICT FRESHNESS. A sample is accepted only from a producer hit that advanced inside the current local
//     lifecycle epoch and only after a guarded read of that hit. With no new hit the selector returns the legacy
//     estimate (or "no projection") immediately: there is no retained last-known sample, no TTL and no reuse of
//     an earlier observation. Epoch, counter regression/wrap, requested-off and an unchanged count are checked
//     BEFORE any memory read, and the observed count is re-baselined in all four cases — including requested-off
//     frames, so a count that accumulated while mat_proj=0 cannot look fresh when it is re-enabled.
//  2. PAIR COMPLETION BEFORE FRUSTUM CHOICE. pair_frame() is the single place where a completing right eye stores
//     the pair's metadata AND where the frustum of the submission is decided, in that order. The present that
//     completes pair B therefore submits B, not the angles chosen from the pair it replaced. If the completing
//     observation is unusable the pair is stored as INVALID and every hold of that pair is suppressed (fail
//     closed) until a valid pair completes: no reuse of the previous pair's frustum, and no later observation is
//     used to relabel it.
//  3. PAIR METADATA IS EPOCH-BOUND, ON BOTH SIDES. A completed pair's frustum is kept by value with the local
//     lifecycle epoch (menu transition, XR swapchain recreation, and an observed game swapchain change each bump
//     it). Metadata from another epoch is never consumed. The stored LEFT image is bound to its own epoch as
//     well: a right image whose pid matches a left image observed before a boundary may not complete and relabel
//     it. That completion stores unusable metadata instead, this submission is refused, and every hold of that
//     pair stays refused until a valid same-epoch pair completes. The old pair engine's own reset rules
//     (g.cvalid / g.Lpid / poses / routing / pacing) are untouched: this header decides only what a projection
//     may consume, never how the engine associates images.
//  4. LIFECYCLE IS A TRANSITION, NOT MEMBERSHIP. observe_swapchain() keeps only the last observed identity:
//     first observation = baseline, same handle = stable, every observed change (A->B and B->A) = boundary. A
//     handle that was seen earlier but is not the current one is a DIFFERENT swapchain, so its images and pair
//     metadata belong to the earlier epoch. Alternation between two identities therefore invalidates metadata on
//     each switch (accepted: they really are different swapchains). Unobserved reuse of the same native handle is
//     outside this proof — detecting that needs a lifecycle hook, which is not part of this task.
//  5. ONE POST-OUTCOME DIAGNOSTIC COMMIT. The caller fills a frame-local FrameDiag while it builds the layer and
//     calls commit() exactly once, from the existing end path, with the result of that present's xrEndFrame. Only
//     ordinary XR_SUCCESS replaces the last submitted (tuple, pair label, mat_proj, aspect) sample; a skipped
//     present commits nothing, XR_FRAME_DISCARDED and every failure keep the previous sample and are counted
//     separately, and "a frustum was required but none was usable" is counted apart from "a layer was built but
//     not submitted". Completion, hold and prior-pair metadata are distinct labels: a completing present is
//     never reported as a hold, and a broken right eye is never reported as a proven hold.
//
// What this header does NOT claim: a plausible matrix sample is not proof of image/pixel association, of sample
// completion for the presented frame, or of CPU/GPU coherence. The caller reads the memory under SEH; this header
// only judges the outcome. Broken-right and unpaired held-eye image reuse stays the pre-existing behaviour of
// xr.cpp and is explicitly outside this proof (retained metadata is claimed only for a completed frame pair).
//
// Control flow only: no Windows/OpenXR/Vulkan dependency, no locking, no reads of game memory. Pure C++17.
#ifndef R2_PROJSEL_H
#define R2_PROJSEL_H

#include <cstdint>
#include <cmath>

namespace r2ps {

// Where the frustum used for this present came from. Reported verbatim in the [vr] diagnostic.
enum Source : int {
    kNone = 0,       // no frustum could be selected -> no projection layer may be built
    kMatrix = 1,     // plausible projection-matrix sample from a NEW producer hit (not measured for this image)
    kEstimate = 2    // legacy estimate tan(fovy/2) * swapchain aspect
};

// Why that source was chosen. Also the evidence tier printed by the diagnostic.
enum Reason : int {
    kReasonNone = 0,
    kFreshHit = 1,             // new producer hit in this epoch + plausible magnitudes -> accepted
    kRequestedOff = 2,         // mat_proj=0: the estimate is requested explicitly (count re-baselined)
    kNoDest = 3,               // no destination pointer on a new hit
    kReadFailed = 4,           // the SEH-guarded read of m00/m11 failed
    kNonFinite = 5,            // NaN/Inf in m00 or m11
    kOutOfRange = 6,           // |m00| or |m11| outside the strict (0.1,20) band
    kCounterReset = 7,         // producer count regressed/wrapped: not an observation, count re-baselined
    kEpochReset = 8,           // local lifecycle change (menu/swapchain): count re-baselined, nothing carried over
    kNoNewHit = 9,             // count unchanged: no observation -> estimate, never a retained sample
    kEstimateInvalid = 10,     // fovy/aspect unusable -> no frustum at all (no synthetic default)
    kPairMetaMissing = 11,     // a complete pair governs this submission but no metadata was ever stored
    kPairMetaForeignEpoch = 12,// the pair metadata belongs to another lifecycle epoch -> not consumable
    kPairLeftStaleEpoch = 13   // the stored left image predates a boundary -> this right eye may not complete it
};

// Strict plausibility band for |m00| (horizontal) and |m11| (vertical) of a perspective matrix.
constexpr float kMinScale = 0.1f;
constexpr float kMaxScale = 20.f;

inline const char* source_name(int s) {
    switch (s) {
    case kMatrix: return "matrix_sample";
    case kEstimate: return "estimated_fallback";
    default: return "invalid/no_projection";
    }
}

inline const char* reason_name(int r) {
    switch (r) {
    case kReasonNone: return "none";
    case kFreshHit: return "fresh-producer-hit";
    case kRequestedOff: return "mat_proj-off-requested";
    case kNoDest: return "no-destination-pointer";
    case kReadFailed: return "matrix-read-failed";
    case kNonFinite: return "non-finite-magnitude";
    case kOutOfRange: return "magnitude-out-of-range";
    case kCounterReset: return "producer-counter-reset";
    case kEpochReset: return "lifecycle-epoch-change";
    case kNoNewHit: return "no-new-hit-estimate";
    case kEstimateInvalid: return "estimate-unusable";
    case kPairMetaMissing: return "pair-metadata-missing";
    case kPairMetaForeignEpoch: return "pair-metadata-other-epoch";
    case kPairLeftStaleEpoch: return "pair-left-image-other-epoch";
    default: return "unknown";
    }
}

// Present-thread-only freshness state. Bounded and deliberately small: one lifecycle epoch plus the producer
// counter value already accounted for. No sample, no destination key, no age, no TTL.
struct State {
    uint64_t epoch = 0;      // local lifecycle generation owned by the caller (menu / swapchain / game swapchain)
    uint64_t hits_seen = 0;  // producer counter value already accounted for (baselined even when not read)
};

// One observation attempt for the current present.
struct Input {
    uint64_t hits = 0;       // camhook_proj_hits() at this present
    uint64_t dst = 0;        // camhook_proj_dst() sampled this present (read only when the plan says so)
    bool read_ok = false;    // both guarded reads succeeded (only meaningful when the plan said read)
    float m00 = 0.f;         // +0x00 of the projection destination
    float m11 = 0.f;         // +0x14
    bool requested = false;  // mat_proj requested from config (desired, never evidence)
    uint64_t epoch = 0;      // caller lifecycle generation
    float fovy = 0.f;        // radians, vertical render FOV
    float aspect = 0.f;      // render/swapchain width/height used by the legacy estimate
};

struct Sel {
    int source = kNone;
    int reason = kReasonNone;
    bool fresh = false;  // accepted from a new producer hit on THIS present
    bool usable = false; // a frustum value may be built; false -> build nothing
    float tan_u = 0.f;   // 1/|m11| — vertical, magnitude convention preserved (positive)
    float tan_r = 0.f;   // 1/|m00| — horizontal
};

// Legacy fallback: finite positive tan(fovy/2) and tan(fovy/2)*aspect, no synthetic default.
inline Sel estimate(Sel& r, const Input& in, int reason) {
    r.source = kNone; r.reason = reason; r.fresh = false; r.usable = false; r.tan_u = r.tan_r = 0.f;
    const float f = in.fovy, asp = in.aspect;
    if (!std::isfinite(f) || !(f > 0.f) || f >= 3.14159265f) { r.reason = kEstimateInvalid; return r; }
    if (!std::isfinite(asp) || !(asp > 0.f)) { r.reason = kEstimateInvalid; return r; }
    const float tu = std::tan(f * 0.5f);
    const float tr = tu * asp;
    if (!std::isfinite(tu) || !(tu > 0.f) || !std::isfinite(tr) || !(tr > 0.f)) { r.reason = kEstimateInvalid; return r; }
    r.source = kEstimate; r.usable = true; r.tan_u = tu; r.tan_r = tr;
    return r;
}

// What this present may do with the producer counter. Pure: the caller can ask BEFORE touching game memory.
enum Action : int {
    kActRead = 0,     // count advanced inside this epoch and a matrix is requested -> one guarded read is worth it
    kActEpoch = 1,    // lifecycle change: not an observation
    kActRegress = 2,  // count regressed/wrapped: not an observation
    kActOff = 3,      // mat_proj=0: the estimate is requested; the count is baselined but not read
    kActNoNewHit = 4  // count unchanged: nothing new, nothing to reuse
};

inline Action plan(const State& st, uint64_t hits, uint64_t epoch, bool requested) {
    if (epoch != st.epoch) return kActEpoch;
    if (hits < st.hits_seen) return kActRegress;
    if (!requested) return kActOff;
    if (hits == st.hits_seen) return kActNoNewHit;
    return kActRead;
}

// Should the caller perform the guarded memory read this present?
inline bool should_read(const State& st, uint64_t hits, uint64_t epoch, bool requested) {
    return plan(st, hits, epoch, requested) == kActRead;
}

// Decide the frustum for this present from this present alone. Never returns a value observed on an earlier
// present: no new hit means the estimate (or nothing).
inline Sel select(State& st, const Input& in) {
    Sel r;
    const Action a = plan(st, in.hits, in.epoch, in.requested);
    if (a == kActEpoch) {
        // The count seen before the boundary is no evidence, and the count seen now is only a baseline: the next
        // identical count is not fresh either.
        st.epoch = in.epoch; st.hits_seen = in.hits;
        return estimate(r, in, kEpochReset);
    }
    if (a == kActRegress) { st.hits_seen = in.hits; return estimate(r, in, kCounterReset); }
    if (a == kActOff) { st.hits_seen = in.hits; return estimate(r, in, kRequestedOff); }
    if (a == kActNoNewHit) return estimate(r, in, kNoNewHit);   // zero work, no read, no reuse

    st.hits_seen = in.hits;   // account for the hit even when the sample will be rejected
    if (!in.dst) return estimate(r, in, kNoDest);
    if (!in.read_ok) return estimate(r, in, kReadFailed);
    if (!std::isfinite(in.m00) || !std::isfinite(in.m11)) return estimate(r, in, kNonFinite);
    const float a0 = std::fabs(in.m00), a1 = std::fabs(in.m11);   // sign convention preserved: magnitudes only
    if (!(a0 > kMinScale && a0 < kMaxScale && a1 > kMinScale && a1 < kMaxScale)) return estimate(r, in, kOutOfRange);
    r.source = kMatrix; r.reason = kFreshHit; r.fresh = true; r.usable = true;
    r.tan_u = 1.f / a1; r.tan_r = 1.f / a0;
    return r;
}

// ---- observed swapchain identity -------------------------------------------------------------------------
// The presented game swapchain handle is the only lifecycle signal available on this path. Only the LAST
// observed identity is kept: the first observation establishes the baseline (not a boundary), an unchanged
// handle is stable, and every observed change — A->B and B->A alike — is a boundary. Membership of an earlier
// observation is NOT a lifecycle: a previously seen handle that is not the current one is another swapchain,
// with its own images and its own epoch. Two identities alternating A/B therefore produce a boundary on each
// switch; that is accepted, because the metadata of the other identity really does not describe this image.
struct ScLife {
    uint64_t last = 0;
    bool have = false;
};

// Returns true when this observation is a boundary (identity changed relative to the last observation).
inline bool observe_swapchain(ScLife& s, uint64_t handle) {
    const bool boundary = s.have && s.last != handle;
    s.last = handle; s.have = true;
    return boundary;
}

// ---- completed stereo pair ---------------------------------------------------------------------------------

enum PairState : int {
    kPairNone = 0,   // no pair metadata
    kPairValid = 1,  // the pair completed with a usable frustum
    kPairInvalid = 2 // the pair completed with an unusable frustum -> every hold of it is suppressed
};

// Frustum of a COMPLETED stereo pair, kept by value with the epoch it was completed in.
struct Pair {
    uint64_t pid = ~0ull;
    uint64_t epoch = 0;
    int state = kPairNone;
    float tan_u = 0.f, tan_r = 0.f;
    int source = kNone, reason = kReasonNone;
};

inline void pair_store(Pair& p, uint64_t pid, uint64_t epoch, const Sel& s) {
    p.pid = pid; p.epoch = epoch;
    p.state = s.usable ? kPairValid : kPairInvalid;
    p.tan_u = s.usable ? s.tan_u : 0.f;
    p.tan_r = s.usable ? s.tan_r : 0.f;
    p.source = s.usable ? s.source : kNone;
    p.reason = s.reason;   // kept even when invalid: the reason the completion was refused
}

struct PairIn {
    bool pmode = false;          // this present carries an eye image and pairing is engaged
    int eye = -1;                // 0 = left image of a pair, 1 = right image of a pair
    uint64_t pid = ~0ull;        // pair id of THIS image
    uint64_t lpid = ~0ull;       // pair id of the stored left image (xr.cpp g.Lpid)
    uint64_t l_epoch = ~0ull;    // lifecycle epoch the stored left image was observed in (xr.cpp g.Lepoch)
    bool engine_valid = false;   // xr.cpp g.cvalid BEFORE this present's completion
    uint64_t epoch = 0;          // local lifecycle generation
    Sel cur;                     // this present's selector decision
};

struct PairOut {
    bool complete = false;    // this present completed a pair whose metadata is consumable (store already done)
    bool broken = false;      // right image whose pid does not match the stored left image
    bool hold = false;        // left image while the engine has a complete pair
    bool engine_pair = false; // the right image matched the stored left pid: the engine's own bookkeeping condition
    bool prior = false;       // the governing metadata is an earlier completed pair, without a completion or hold now
    bool from_pair = false;   // the governing frustum is the completed pair's own metadata
    bool usable = false;      // a projection layer may be built with tan_u/tan_r
    float tan_u = 0.f, tan_r = 0.f;
    int source = kNone, reason = kReasonNone;
    bool fresh = false;       // used value came from this present's own accepted observation
    uint64_t pid = ~0ull;     // pair id governing this submission
};

// The live (non-pair) decision governs this submission.
inline PairOut pair_live(PairOut& o, const Sel& s, uint64_t pid) {
    o.from_pair = false; o.pid = pid;
    o.usable = s.usable; o.tan_u = s.tan_u; o.tan_r = s.tan_r;
    o.source = s.source; o.reason = s.reason; o.fresh = s.fresh;
    return o;
}

// ONE decision for a present: bookkeeping classification, then (for a completing right eye) the metadata store,
// then the frustum that governs this submission. The store happens BEFORE the choice, which is what makes the
// completing present use its own pair instead of the angles chosen from the pair it replaces. A right eye whose
// stored left image predates a boundary stores an unusable pair instead: it may not relabel that left image.
inline PairOut pair_frame(Pair& p, const PairIn& in) {
    PairOut o;
    bool governs = false;
    if (in.pmode && in.eye == 0) {
        o.hold = in.engine_valid;
        governs = in.engine_valid;
    } else if (in.pmode && in.eye == 1) {
        if (in.lpid == in.pid) {
            o.engine_pair = true;   // the engine's pairing condition is met; its own bookkeeping stays untouched
            if (in.l_epoch == in.epoch) {
                pair_store(p, in.pid, in.epoch, in.cur);
                o.complete = true;  // the pair completed on THIS present and governs THIS present
            } else {
                // The left image was observed before a lifecycle boundary. Its pid still matches, so the engine
                // associates the images, but the completion may not carry metadata into this epoch: store the
                // pair as unusable at the current epoch so this submission and every hold of this pair stay
                // refused until a valid same-epoch pair completes.
                Sel bad; bad.usable = false; bad.reason = kPairLeftStaleEpoch;
                pair_store(p, in.pid, in.epoch, bad);
            }
            governs = true;
        } else {
            o.broken = true;
            governs = in.engine_valid;
        }
    }
    if (!governs) return pair_live(o, in.cur, in.pid);

    o.from_pair = true; o.pid = p.pid;
    o.prior = !o.complete && !o.hold;   // metadata of an earlier completion, not this present's own
    if (p.state == kPairNone) { o.usable = false; o.source = kNone; o.reason = kPairMetaMissing; return o; }
    if (p.epoch != in.epoch) { o.usable = false; o.source = kNone; o.reason = kPairMetaForeignEpoch; return o; }
    if (p.state == kPairInvalid) { o.usable = false; o.source = kNone; o.reason = p.reason; return o; }
    o.usable = true; o.tan_u = p.tan_u; o.tan_r = p.tan_r; o.source = p.source; o.reason = p.reason;
    o.fresh = o.complete && in.cur.fresh;   // only the completing present can carry a fresh observation
    return o;
}

// Labels for the diagnostic. A completion, a hold and prior-pair metadata are never conflated.
inline const char* pair_label(bool from_pair, bool complete, bool hold) {
    if (!from_pair) return "";
    if (complete) return ", completed pair (this present)";
    if (hold) return ", held completed pair";
    return ", prior-pair metadata (not this present's completion)";
}

// Used where a layer was NOT built: the metadata of a pair was refused, so this present is not a hold.
inline const char* pair_refuse_note(bool from_pair) {
    return from_pair ? ", pair metadata refused (not a proven hold)" : "";
}

// ---- one post-outcome diagnostic commit -------------------------------------------------------------------

// One present's projection decision, frame-local. Nothing here survives the present: the caller fills it while
// it builds the layer (or refuses to) and commit() is the only writer of the reported sample.
struct FrameDiag {
    bool built = false;     // a projection layer was built for this present and handed to xrEndFrame
    bool required = false;  // a projection layer was required and the decision was unusable -> no layer built
    bool complete = false;  // this present completed the pair that governs it
    bool hold = false;      // this present is a left image while the engine holds a complete pair
    bool prior = false;     // the governing metadata is an earlier completed pair
    bool fresh = false;
    int source = kNone, reason = kReasonNone;
    float tan_u = 0.f, tan_r = 0.f;
    int mat_proj = 0;       // the requested flag as it stood at the decision (desired, never evidence)
    float aspect = 0.f;     // swapchain aspect at the decision
    bool from_pair = false; // the governing frustum was the completed pair's metadata
};

inline void layer_built(FrameDiag& d, const PairOut& p, float tu, float tr) {
    d.built = true; d.complete = p.complete; d.hold = p.hold; d.prior = p.prior; d.from_pair = p.from_pair;
    d.fresh = p.fresh; d.source = p.source; d.reason = p.reason; d.tan_u = tu; d.tan_r = tr;
}

inline void layer_refused(FrameDiag& d, const PairOut& p) {
    d.required = true; d.complete = p.complete; d.hold = p.hold; d.prior = p.prior; d.from_pair = p.from_pair;
    d.fresh = false; d.source = p.source; d.reason = p.reason;
}

// Last successfully submitted projection of the stats period, plus the period's accounting.
struct DiagSample {
    bool have = false;
    bool complete = false, hold = false, prior = false, fresh = false;
    int source = kNone, reason = kReasonNone;
    float tan_u = 0.f, tan_r = 0.f;
    int mat_proj = 0;
    float aspect = 0.f;
    bool from_pair = false;
    uint64_t layers = 0;       // layers actually submitted with ordinary XR_SUCCESS in this period
    uint64_t no_frustum = 0;   // presents that required a frustum and had none -> no layer built at all
    uint64_t submit_fail = 0;  // layers built for a present whose end call was not XR_SUCCESS
    bool last_discarded = false;
    int refuse_source = kNone, refuse_reason = kReasonNone;   // last decision refused for want of a frustum
    bool refuse_pair = false;
};

// The ONE commit. Called from xr.cpp's existing end path with that present's own xrEndFrame result; a skipped
// present calls nothing because it submitted no layer and states nothing about a projection. Only ordinary
// XR_SUCCESS replaces the last submitted sample: XR_FRAME_DISCARDED (a positive success code) and every failure
// keep the previous sample, and a built-but-not-submitted layer is accounted apart from a refused decision.
inline bool commit(DiagSample& s, const FrameDiag& d, bool submitted_ok, bool discarded) {
    if (!d.built) {
        if (d.required) { ++s.no_frustum; s.refuse_source = d.source; s.refuse_reason = d.reason; s.refuse_pair = d.from_pair; }
        return false;
    }
    if (!submitted_ok) { ++s.submit_fail; s.last_discarded = discarded; return false; }
    s.have = true; s.complete = d.complete; s.hold = d.hold; s.prior = d.prior; s.fresh = d.fresh;
    s.from_pair = d.from_pair;
    s.source = d.source; s.reason = d.reason; s.tan_u = d.tan_u; s.tan_r = d.tan_r;
    s.mat_proj = d.mat_proj; s.aspect = d.aspect; s.last_discarded = false; ++s.layers;
    return true;
}

}   // namespace r2ps

#endif   // R2_PROJSEL_H
