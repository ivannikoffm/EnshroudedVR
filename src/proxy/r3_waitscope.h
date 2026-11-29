// r3_waitscope.h - R3 incoming wait-destination stage scope (staged; production address src/proxy/r3_waitscope.h)
//
// ONE policy, derived from what the submitted command buffer ACTUALLY records, not from configuration intent:
//   * VK_PIPELINE_STAGE_TRANSFER_BIT is always named: the proxy always records the game-image (or post image) ->
//     XR swapchain copy, and possibly independent HUD / OSD / cursor work in the same command buffer;
//   * VK_PIPELINE_STAGE_COMPUTE_SHADER_BIT is named only when the post dispatch was really recorded, i.e. from the
//     caller's recorded `post` fact (xr.cpp:1297), never from post_wanted() (xr.cpp:955). The two stages are not
//     ordered by their enum values, so naming one does not name the other;
//   * for N > 0 the caller's waitSemaphoreCount and pWaitSemaphores are carried through verbatim: same count, same
//     pointer, no filtering, no copy. Every one of the N mask elements gets the same value;
//   * for N == 0 the caller's list is ignored and an explicit zero-waits shape is produced: count 0, semaphore
//     pointer null, mask pointer null, nothing dereferenced. That is a valid API argument shape; it is NOT evidence
//     that a producer has finished and must not be read as readiness for an unsynchronised copy.
//
// Deliberately out of scope: barrier/layout choices, allocation strategy, slot/fence ownership, submit-result and
// WSI/fence failure policy, and the producer of the waits themselves. No bypass, no retry, no idle wait is added.
//
// Pure integer policy: no Vulkan / XR / Windows / game dependency, so the identical code is compiled into xr.cpp and
// into the standalone CPU test. The two stage bits are mirrored as plain integers here and static_asserted against
// the real Vulkan enums at the xr.cpp call site, so a header/version drift cannot pass silently.
#pragma once
#include <cstddef>
#include <cstdint>

namespace r3ws {

using StageFlags = std::uint32_t;                    // same width and representation as VkPipelineStageFlags

constexpr StageFlags kTransfer      = 0x00001000u;   // VK_PIPELINE_STAGE_TRANSFER_BIT
constexpr StageFlags kComputeShader = 0x00000800u;   // VK_PIPELINE_STAGE_COMPUTE_SHADER_BIT

// Reason strings live here so the log and the CPU test cannot carry a second copy of the policy.
constexpr const char* kReasonTransfer     = "transfer-only-no-recorded-compute";
constexpr const char* kReasonTransferComp = "transfer+compute-recorded-post";
constexpr const char* kReasonZeroWaits    = "zero-waits-no-producer-dependency";
constexpr const char* kReasonNoStorage    = "mask-storage-too-small";

template <class Sem>
struct Plan {
    std::uint32_t wait_count;     // -> VkSubmitInfo::waitSemaphoreCount
    const Sem*    wait_sems;      // -> VkSubmitInfo::pWaitSemaphores   (caller identity preserved for N > 0)
    StageFlags*   wait_mask;      // -> VkSubmitInfo::pWaitDstStageMask (nullptr for N == 0)
    std::uint32_t mask_count;     // elements written; == wait_count when ok
    StageFlags    mask_value;     // the single value written to all N elements
    bool          post_recorded;  // echo of the input fact, so the call site can be bound to it
    bool          zero_waits;     // N == 0: this submit expresses no producer dependency at all
    bool          ok;             // false only on a caller contract violation (see below); no policy implied
    const char*   reason;
};

// count/sems are the caller's waitSemaphoreCount/pWaitSemaphores (verbatim), post_recorded is the recorded fact of
// the post dispatch in THIS command buffer, storage/storage_count is the caller-owned mask array.
template <class Sem>
inline Plan<Sem> plan(std::uint32_t count, const Sem* sems, bool post_recorded,
                      StageFlags* storage, std::size_t storage_count) {
    Plan<Sem> p{};
    p.mask_value = kTransfer | (post_recorded ? kComputeShader : 0u);
    p.post_recorded = post_recorded;
    p.ok = true;
    p.reason = post_recorded ? kReasonTransferComp : kReasonTransfer;

    if (count == 0u) {            // explicit zero-waits shape: the caller's list is ignored, not inspected
        p.wait_count = 0u;
        p.wait_sems = nullptr;
        p.wait_mask = nullptr;
        p.mask_count = 0u;
        p.zero_waits = true;
        p.reason = kReasonZeroWaits;
        return p;
    }
    // The caller must supply storage for exactly `count` elements (xr.cpp constructs the vector from the same
    // count, so this always holds). A short or null buffer is a caller bug: no partial mask is written, no element
    // outside storage_count is touched, and no submit policy is invented here - the counts/pointers stay verbatim
    // and only ok/wait_mask report the violation.
    if (storage == nullptr || storage_count < static_cast<std::size_t>(count)) {
        p.wait_count = count;
        p.wait_sems = sems;
        p.wait_mask = nullptr;
        p.mask_count = 0u;
        p.ok = false;
        p.reason = kReasonNoStorage;
        return p;
    }
    for (std::uint32_t i = 0; i < count; ++i) storage[i] = p.mask_value;
    p.wait_count = count;
    p.wait_sems = sems;
    p.wait_mask = storage;
    p.mask_count = count;
    return p;
}

}  // namespace r3ws
