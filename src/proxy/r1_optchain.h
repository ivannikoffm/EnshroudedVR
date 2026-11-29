// r1_optchain.h — R1 staging seam for the optional FOV / projection / source hook chain of
// build a07fae72 (camhook.cpp). Intended production location: src/proxy/r1_optchain.h, next to
// camhook.cpp, which is the only production caller (camhook_install_at, "S8b" branch).
//
// The header owns control flow only: the three optional sites are resolved, validated and
// patched independently, in the original FOV -> projection -> source order. A site that is
// missing, matched twice, refused by its layout guard or that fails to patch makes that hook
// unavailable; it does NOT end the chain and does NOT cancel a located sibling.
//
// Everything that touches the game image stays in camhook.cpp behind CamOptOps: the unique
// full scan, the FOV layout guard, the unchanged trampoline byte emission and write_jmp.
// No Windows/emitter dependency here, so the regression test compiles and drives this very
// inline function with typed mock locate/install outcomes instead of a second policy copy.
#ifndef R1_OPTCHAIN_H
#define R1_OPTCHAIN_H

#include <cstdint>

enum CamOptHook { kCamOptFov = 0, kCamOptProj = 1, kCamOptSrc = 2, kCamOptHookCount = 3 };

enum CamOptOutcome : int {
    kCamOptNotAttempted = 0,    // the locator did not resolve -> no install attempt for this hook
    kCamOptInstalled = 1,       // write_jmp returned success; NOT a hit count and NOT an effective override
    kCamOptSigMissing = 2,      // unique full scan: no match
    kCamOptSigDuplicate = 3,    // unique full scan: more than one match (a former-hint match counts too)
    kCamOptLayoutRejected = 4,  // the site layout guard refused the match
    kCamOptPatchFailed = 5      // write_jmp failed (thread inside the site / protection failure)
};

struct CamOptAttempt {
    CamOptOutcome outcome = kCamOptNotAttempted;
    uint32_t sig_rva = 0;    // locator hit, 0 when unresolved
    int sig_len = 0;         // pattern length as seen by the locator and the guard
    bool dupes = false;      // locator saw more than one match
    bool probed = false;     // the locator ran for this hook
    bool attempted = false;  // install was asked to patch this site
};

struct CamOptChain { CamOptAttempt hook[kCamOptHookCount]; };

struct CamOptOps {
    // Unique full scan. Returns an rva, or 0 with *dupes set when the pattern matched more than
    // once. A former hint must never short-circuit the duplicate check.
    uint32_t (*locate)(void* ctx, CamOptHook hook, int* len_out, bool* dupes);
    // Guard + emit + patch one site; outcome is scoped to that hook.
    CamOptOutcome (*install)(void* ctx, CamOptHook hook, uint32_t sig_rva, int sig_len);
};

inline CamOptChain camhook_optional_chain(void* ctx, const CamOptOps& ops) {
    CamOptChain r;
    for (int h = 0; h < kCamOptHookCount; ++h) {
        CamOptAttempt& a = r.hook[h];
        a.probed = true;
        a.sig_rva = ops.locate(ctx, (CamOptHook)h, &a.sig_len, &a.dupes);
        if (!a.sig_rva) {                       // unavailable -> this hook only, siblings continue
            a.outcome = a.dupes ? kCamOptSigDuplicate : kCamOptSigMissing;
            continue;
        }
        a.attempted = true;
        a.outcome = ops.install(ctx, (CamOptHook)h, a.sig_rva, a.sig_len);
        // A backend may only report installed / layout-rejected / patch-failed for an attempt;
        // anything else is treated as a failed patch for that hook, never as success.
        if (a.outcome != kCamOptInstalled && a.outcome != kCamOptLayoutRejected) a.outcome = kCamOptPatchFailed;
    }
    return r;
}

#endif  // R1_OPTCHAIN_H
