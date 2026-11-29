# Changelog

## v1.3.1 — FOV & stereo sync repair, high-res support, updated defaults & uninstaller (2026-11-29)
- **Game-update FOV hook repair & safe restore:** updated the render-FOV locator to perform a hint-free full `.text` scan with a layout guard supporting both pre-hotfix (`0x5b8`) and November 2026 (`0x5c8`) builds, independent optional-hook installation (`r1_optchain`), and owner-bound original FOV snapshot/restore (`r4_fovrestore`). Eliminates narrow FOV, stretching, shaking/vibration, and edge/foliage doubling after November game patches (`[hook] render-fov hook INSTALLED`).
- **Stereo pair & compute post-processing sync:** epoch-bound projection selection (`r2_projsel`) drops stale matrix reads across menu transitions and swapchain recreations, and Vulkan queue submission synchronization (`r3_waitscope`) covers `VK_PIPELINE_STAGE_COMPUTE_SHADER_BIT` whenever the CAS/colour compute pass runs, keeping steady 72 FPS with `dlss_fix=1` + `post_sharpen`.
- **Menu virtual screen controls** *(incorporating internal 1.2.1)*: adjust menu width `menu_deg` (`20–100°`, default `60°`, **PageUp** / **PageDown**) and aspect crop `menu_shape` (`0` full frame / `1` 4:3 / `2` 16:10 / `3` 16:9, **End** cycles); `yaw_sign` / `roll_mode` (and diagnostic actions) default to `None` to free those keys.
- **High-resolution `force_window` up to `8192x8192`:** raised the hard limit from `4096` to `8192`, automatically clamped to the OpenXR runtime's `maxSwapchainImageWidth` / `maxSwapchainImageHeight`. Added presets `2496x1872` (default), `2880x2160`, `3200x2400`, `3680x3200`, and custom `WxH` input in the settings app.
- **Updated `vr.ini` defaults:** `force_window=2496x1872`, `ipd_pct=120`, `dlss_fix=1`, `post_sharpen=50`, `hud_mode=2` (70°), `head_pos=1` (6DoF ON), `menu_deg=60`, `menu_shape=0`.
- **Settings app (`EnshroudedVR-Config.exe`):** added `AssemblyInfo` metadata (`1.3.1`), **Image & Menu** tab (`dlss_fix`, CAS sharpening, contrast/saturation/brightness, `menu_deg`, `menu_shape`), **Author Golden** preset (`2880x2160`, `ipd_pct=150`), expanded `force_window` presets + custom `WxH`, and synced public `[keys]` bindings.
- **Safe uninstaller (`Uninstall_EnshroudedVR.bat`):** checks if `enshrouded.exe` is running, verifies the `enshrouded_vr` marker before deleting `dinput8.dll` (preserving other mods' DLLs), never deletes `.bak` files, supports `--yes`/`-y`/`/y` and `--keep-config`, and advises restarting the OpenXR runtime when switching VR mods.
- **Tested:** Meta Quest 3 (Air Link / Meta OpenXR) and Pico Neo 3 (Virtual Desktop / VDXR) on RTX 5090 (~1.5-hour session, 397,683 frames at steady 72.0 FPS, 0 errors); community-reported working on Linux + AMD RX 7900 XTX + Quest 2.

## v1.2.0 — clean stereo with DLSS/DLAA (2026-10-24)
- **Stereo ghosting / halos fixed** with DLSS and DLAA: each eye now keeps its own DLSS history, and the motion vectors are
  rebuilt per eye (same eye, two frames back) by a compute shader before every DLSS call. Self-calibrating against the
  game's own motion vectors; if it cannot calibrate, or the game does not use DLSS, the image is left exactly as the game renders it.
  On by default (`dlss_fix=1`), **Num1** toggles.
- **Sharpening and colour:** AMD CAS sharpening (**Num9**: off/25/50/75/100%) and contrast/saturation/brightness (`vr.ini`).
  At neutral values no extra pass runs.
- Checked on the latest game update (all hooks found by signature).
- Recommended AA is now DLAA where the GPU holds 72 fps.

## v1.1.0 — first public release (2026-10-18)
- True stereo VR for Enshrouded via OpenXR (Vulkan): head-tracked third-person camera, alternate-eye rendering with pose-locked eye pairs.
- Full headset FOV injected at the game's FOV source; projection layer fitted to each eye's (asymmetric) lens FOV — Quest 3 support.
- Automatic OpenXR runtime selection (active → Meta → Virtual Desktop → others), explicit `xr_runtime` override.
- Square render frame via `force_window` (Windowed mode), ~33% sharper per eye at the same pixel cost.
- Head-locked HUD panel (55°/70°), menus on a virtual screen, virtual cursor that reaches the whole oversized window.
- Settings app with live apply, presets, key rebinding, Display & Headset tab.
- Clean shutdown of the VR session on game exit.
- Tested: Meta Quest 3 (Air Link), Pico Neo 3 (Virtual Desktop).
