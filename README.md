# EnshroudedVR — play Enshrouded in real VR

**Version 1.3.1** · free, open source (MIT) · by **ivannikoffm**

EnshroudedVR is an unofficial mod that runs Enshrouded on a PC VR headset with **true stereoscopic 3D**, a
**head-tracked third-person camera** and the **full field of view of your headset**. You play with **keyboard and mouse**
(or a **gamepad**), much like a UEVR "flat-to-VR" mod, with a natively rendered image instead of a 3D screen in front of you.

- Real stereo: each eye gets its own camera position. It is not a depth-map effect or a fake 3D screen.
- Head tracking turns the view around your character. The mouse or gamepad still steers the game camera as usual.
- Uses the full headset FOV, with the image fitted to each eye's lens. Asymmetric optics such as Quest 3 are handled correctly.
- **6DoF head position** enabled by default (`head_pos=1`): lean in and look around with natural parallax.
- **Clean stereo with DLSS/DLAA:** each eye keeps its own DLSS history with compute-rebuilt motion vectors (`dlss_fix=1`), removing ghosting and halos around your character and foliage.
- **Sharpening and colour controls:** AMD CAS sharpening (`post_sharpen=50` by default) plus contrast, saturation and brightness applied before the image reaches the headset.
- **November 2026 patch fixes (new in 1.3.1):** repaired render-FOV hook across recent game updates, epoch-bound stereo pair projection selection, and compute-stage wait synchronization for rock-steady 72 fps.
- **High-resolution & menu controls:** `force_window` up to `8192x8192` (clamped to OpenXR runtime limits, default `2496x1872` 4:3), resizable/croppable virtual menu screen (`menu_deg`, `menu_shape`), and an in-headset HUD panel (70° exploring default / 55° combat).
- An in-headset text message for every hotkey, an optional settings app with live apply, and a safe `Uninstall_EnshroudedVR.bat` script.
- No game files are changed. The mod works in memory only.

> Not affiliated with or endorsed by Keen Games. Use at your own risk. The mod only changes what is rendered on your PC and
> gives no gameplay advantage. Tested in single-player; multiplayer sessions have not been tested yet.

---

## Contents
1. [Tested hardware](#1-tested-hardware)
2. [Requirements](#2-requirements)
3. [Installation](#3-installation)
4. [Recommended setup (important for image quality)](#4-recommended-setup-important-for-image-quality)
5. [Headset-specific setup: Quest / Pico / SteamVR](#5-headset-specific-setup-quest--pico--steamvr)
6. [Controls](#6-controls)
7. [Settings app (`EnshroudedVR-Config.exe`)](#7-settings-app-enshroudedvr-configexe)
8. [vr.ini reference — every setting explained](#8-vrini-reference--every-setting-explained)
9. [Comfort guide: depth, world scale, HUD, first-person & gamepad](#9-comfort-guide-depth-world-scale-hud-first-person--gamepad)
10. [Troubleshooting & FAQ](#10-troubleshooting--faq)
11. [Known limitations](#11-known-limitations)
12. [Game updates](#12-game-updates)
13. [Uninstall & switching VR mods](#13-uninstall--switching-vr-mods)
14. [How it works](#14-how-it-works)
15. [Building from source](#15-building-from-source)
16. [Credits & license](#16-credits--license)

---

## 1. Tested hardware

| Headset | Connection / OpenXR runtime | Status | Notes |
|---|---|---|---|
| **Meta Quest 3** | Meta Horizon Link, **Air Link** (Wi-Fi) — Meta OpenXR runtime | ✅ Fully tested | 72 Hz, Link bitrate 150 Mbps, `2880x2160` (Author Golden) / `2496x1872` (default) |
| **Pico Neo 3** | **Virtual Desktop** (VDXR runtime) | ✅ Fully tested | 72 Hz, VDXR runtime |
| **Meta Quest 2** | **Linux + AMD RX 7900 XTX** | 🟢 Community tested | Reported working on Linux with AMD RX 7900 XTX (`dlss_fix` is NVIDIA DLSS only; FSR passes through cleanly) |
| Quest Pro / Quest 3S | Meta Link / Air Link / Virtual Desktop | ⚪ Expected to work | Same runtime path as Quest 3 |
| Pico 4 / Pico 4 Ultra | Virtual Desktop / PICO Connect | ⚪ Expected to work | PICO Connect must be selected explicitly (see §8 `xr_runtime`) |
| Valve Index, HTC Vive, WMR, Bigscreen, others | SteamVR OpenXR | 🟡 Untested | Runtime support and resolutions up to `8192x8192` implemented; reports welcome |

**Test PC:** RTX 5090 32 GB, Intel i9-14900KF, 64 GB RAM, Windows 11 24H2, monitor 1920×1080.
**Verified session (`v1.3.1` baseline):** ~1.5-hour live VR session (397,683 frames) at steady **72.0 FPS** (`2880x2160` with DLSS Quality, `dlss_fix=1`, 0 errors).

**Game builds tested:** Enshrouded 1.0+ through November 2026 Steam updates (`a07fae72` / latest Steam builds). After a game update the mod searches for its hooks automatically by byte signature (see §12).

Tried another headset or GPU? Please report it, with `enshrouded_vr\vrlog.txt` attached.

---

## 2. Requirements

- **Enshrouded** on Steam, version 1.0 or newer. Windows 10 or 11, 64-bit (community reports also confirm Linux + Proton working on AMD).
- A PC VR headset and an **OpenXR runtime**: Meta Horizon Link (Quest), Virtual Desktop, SteamVR, or PICO Connect.
- **A strong GPU.** Because alternate-eye rendering (AER) alternates left/right eyes per frame, the game **must maintain FPS at or above your headset's refresh rate** (e.g. **72+ fps at 72 Hz**). Choose 72 Hz on your headset and use **DLSS Quality** (recommended).
  Roughly: RTX 3080 / 4070 Ti class at `1620x1620` / `2496x1872`, RTX 4080 / 5080+ at `2880x2160` or higher.
- **NVIDIA DLSS Quality** (or DLAA where GPU holds 72 fps) is recommended for clean stereo (`dlss_fix`). AMD/Intel GPUs work via standard Vulkan, though `dlss_fix` applies only to NVIDIA DLSS/DLAA.
- Keyboard and mouse, or gamepad. A numpad is handy; every key can be rebound.

---

## 3. Installation

1. Download `EnshroudedVR_v1.3.1.zip`.
2. Open the game folder: Steam → right-click Enshrouded → *Manage* → *Browse local files*.
   Usually it is `...\steamapps\common\Enshrouded\`, the folder that contains `enshrouded.exe`.
3. Extract the archive into that folder. The result should be:
   ```
   Enshrouded\
   ├─ enshrouded.exe
   ├─ dinput8.dll                    ← the mod
   ├─ Uninstall_EnshroudedVR.bat     ← safe uninstaller
   ├─ README.md / LICENSE.txt / THIRD_PARTY_NOTICES.txt
   └─ enshrouded_vr\
      ├─ EnshroudedVR-Config.exe     ← optional desktop settings app
      ├─ openxr_loader.dll
      └─ vr.ini                      ← settings (created/edited by mod or Notepad)
   ```
4. In the game, set **Settings → Graphics → Display Mode = Windowed** (strongly recommended, see §4).
5. Start your VR link first (Quest Link / Air Link / Virtual Desktop / SteamVR), then start Enshrouded from Steam
   **on the PC** (on Quest, start it from the desktop or from the Link "Desktop" view).
6. Once you are in the world, look straight ahead and press **Home** to recenter.

> **Antivirus notice:** Antivirus/heuristic scanners sometimes flag **both** `dinput8.dll` (an unsigned in-memory proxy DLL)
> **and** `EnshroudedVR-Config.exe` (an unsigned .NET 4.8 WinForms executable — these commonly get 1–2 generic ML detections).
> `EnshroudedVR-Config.exe` is **completely optional**: you can delete it and edit `enshrouded_vr\vr.ini` directly in Notepad.
> All C++, C# and build `.bat` scripts are open source under MIT on GitHub so you can inspect or build every binary yourself.

**Upgrade from `1.1.0` / `1.2.0`:** replace `dinput8.dll`, `enshrouded_vr\EnshroudedVR-Config.exe`, and copy `Uninstall_EnshroudedVR.bat` next to `enshrouded.exe`. Your existing `enshrouded_vr\vr.ini` is preserved (or replace `enshrouded_vr\vr.ini` from the zip / apply `Preset: Defaults (v1.3.1)` in Settings).

**Compatible with:** Enshrouded Mod Loader (EML, `dbghelp.dll`) and most other mods.
**Conflicts with:** other mods that also use `dinput8.dll`, and other VR injectors (vorpX, momotori01, etc.). If switching between VR mods, see §13.

---

## 4. Recommended setup (important for image quality)

These settings make the biggest difference to sharpness and smoothness.

### 4.1 Game graphics settings (in-game: Settings → Graphics)

| Setting | Recommended | Why |
|---|---|---|
| **Display Mode** | **Windowed** | Lets the mod enforce a high-res 4:3 or square frame (`force_window`, default `2496x1872`). Headsets see a nearly square FOV, so 16:9 wastes pixels. `2496x1872` (4:3) gives sharp VR visuals while keeping menus and inventory well-proportioned; square `2160x2160` / high-res `2880x2160` ("Author Golden") / `3680x3200` are one click away. |
| Anti-aliasing / upscaler | **DLSS Quality** (or **DLAA** if GPU holds 72+ fps) | Keeps steady ≥72 fps. Any drop below headset Hz causes stutter in VR. With DLSS/DLAA, `dlss_fix=1` eliminates stereo ghosting and halos around your character and foliage. |
| Automatic render scale | **Off** | Otherwise the game silently drops internal resolution (blur). |
| Render scale | **100%** | |
| V-Sync | **Off** | The headset (`xrWaitFrame`) paces the game. Double-VSync causes judder. |
| Triple Buffering | **Off** | Keeps frame latency minimal. |
| NVIDIA Reflex | **On** (or game default) | Keeps input/render latency low. |
| Preset | As high as your GPU can hold at **72+ fps** | |

Notes:
- In Windowed mode the game window becomes **larger than your monitor** and centered: on the monitor you only see the middle of
  the image. That is expected, because the headset shows the whole frame.
- In Fullscreen mode the mod leaves the window alone. VR still works, but you get the game's 16:9 resolution and a softer image.
- Since game version 1.0 the game stores its graphics settings in
  `%USERPROFILE%\Saved Games\keen games\Enshrouded\local_settings.json`, **not** in `enshrouded_local.json` next to the exe
  (that file is no longer read). Change settings in the game menu or in that file while the game is closed.

### 4.2 Headset refresh rate
Use **72 Hz** unless your PC reliably holds 80/90+ fps in the game. In-game fps must stay at or above the headset refresh rate.

---

## 5. Headset-specific setup: Quest / Pico / SteamVR

### Meta Quest 2 / 3 / 3S / Pro — Meta Horizon Link (cable or Air Link)
- The mod finds the **Meta OpenXR runtime** automatically, even if another runtime (Virtual Desktop, SteamVR) is set
  as the system default (`xr_runtime=auto`).
- Meta Horizon app → *Devices* → your headset → *Graphics preferences*: **72 Hz**.
- **Air Link bitrate:** open `C:\Program Files\Oculus\Support\oculus-diagnostics\OculusDebugTool.exe` and set
  **Encode Bitrate (Mbps)**:
  - Air Link on Wi-Fi 5/6: **150** gave the best balance in testing. 200 is sharper, but caused stream glitches on Wi-Fi 5.
  - USB 3 cable (Link): 300–500.
  - The default (~100 Mbps, dynamic) is noticeably blurry, especially HUD text.
- **Asynchronous Spacewarp:** tested with *Disabled* (Debug Tool). ASW synthesizes frames and can add artifacts with alternating-eye rendering.
- Quest 3 has angled (asymmetric) lenses. The mod fits the image to each eye automatically (`layer_eyefov=1`). Never turn
  that off on a Quest: if you do, the world will not fuse into one image.

### Virtual Desktop (Quest, Pico, other standalone headsets)
- In the VD Streamer app → *OpenXR runtime*: **VDXR** (default). The mod detects it automatically.
- Frame rate **72 Hz**. Quality *High/Ultra* or *Godlike* to taste. Codec H.265 or AV1.
- Do not run other OpenXR test tools or switch from another VR mod against VD without restarting VD Streamer if the headset stays black or grey.

### Pico headsets via PICO Connect
- The PICO runtime reports a headset even when none is connected, so `auto` will **not** pick it unless it is your
  system's active OpenXR runtime. Select it explicitly: settings app → *Display & Headset* → *OpenXR runtime* → *PICO Connect*
  (or `xr_runtime=pico`).

### SteamVR (Index, Vive, WMR, Bigscreen Beyond, Pimax, others)
- Select SteamVR explicitly (`xr_runtime=steamvr`) or make it the active OpenXR runtime in SteamVR → Settings → OpenXR.
- `auto` does not probe SteamVR, because probing would launch SteamVR every time you start the game.
- High-resolution headsets can set `force_window` up to `8192x8192` (e.g. `3680x3200` or custom `WxH`), automatically clamped to your OpenXR runtime's `maxSwapchainImageWidth/Height`.

---

## 6. Controls

The game is played as usual with keyboard and mouse (or gamepad). Mouse/right stick = game camera, head = look around.
Every mod hotkey shows a short message inside the headset and beeps. Hotkeys work only while the game window is focused.
All keys can be rebound in the settings app (*Keys* tab) or in `vr.ini` → `[keys]`.

| Default key | Action |
|---|---|
| **Home** | Recenter (look straight ahead and press) |
| **]** / **[** (also **Num+** / **Num−**) | Stereo strength (IPD) +10% / −10% |
| **Num0** | Stereo strength reset to 100% |
| **Num4** / **Num6** | Camera closer / farther (third-person distance, −/+10%, down to 20%) |
| **Num3** | Camera distance reset to 100% |
| **NumDel** (Num `.`) | HUD: in the game image → panel 55° (combat) → panel 70° (exploring) |
| **Num\*** | Headset full field of view on/off (off = the game's own FOV) |
| **Num/** | FOV mode FILL ↔ FIT |
| **Num5** | Head look on/off (off = a fixed stereo screen, mouse/controller only) |
| **Num8** | 6DoF head position on/off (lean in / out) |
| **Insert** | Head tracking on/off |
| **ScrollLock** | Stereo → swapped eyes → mono |
| **Num1** | DLSS stereo fix on/off (2 beeps = on, 1 beep = off) |
| **Num9** | AMD CAS sharpening: off → 25 → 50 → 75 → 100% |
| **PageUp** / **PageDown** | Virtual menu screen size +5° / −5° (`20°–100°`, default `60°`) |
| **End** | Virtual menu screen aspect: full frame → 4:3 → 16:10 → 16:9 |
| *(unbound)* | Advanced (`None` by default): `yaw_sign`, `pitch_sign`, `roll_mode` (and `pose_lag` / `pair_lock` / `pair_rate` in Configurator) |

The mod has no keys with **Ctrl**, because Ctrl is *sneak* in the game. The game's own **Z** (native first-person view) works normally in VR.

---

## 7. Settings app (`EnshroudedVR-Config.exe`)

Located in `enshrouded_vr\`. Optional desktop GUI — every change is written to `vr.ini`, and the running game applies it **within ~0.5 s**.
Hotkey changes made in the game show up in the app too.

- **Comfort:** stereo strength (IPD), camera distance, HUD mode and distance, headset FOV on/off, FILL/FIT, head look, 6DoF, HUD from one eye, stereo/swap/mono.
- **Display & Headset:** game frame size (`2496x1872` default, `2880x2160`, `3200x2400`, `3680x3200`, square presets, custom `WxH` up to `8192x8192`, or `0` off), fit the image to each eye's lens, OpenXR runtime selection, rendered FOV %.
- **Image & Menu:** DLSS stereo fix (`dlss_fix`), AMD CAS sharpening (`post_sharpen`), contrast/saturation/brightness, menu virtual screen width (`menu_deg`) and shape (`menu_shape`).
- **Keys:** rebind every public action (double-click → press the key). *Unbind*, *Default keys*.
- **Help:** a quick reference inside the app.
- **Bottom bar:** presets (*Defaults*, *Author Golden* [`2880x2160`, `ipd_pct=150`], *Deep stereo*, *Combat*, *Exploring*), *Open log*, *Open folder*, and **Disable VR** (creates `enshrouded_vr\xr_off.txt` so you can play flat without uninstalling).

*(Note: If you prefer not to keep `EnshroudedVR-Config.exe`, you can delete it and edit `enshrouded_vr\vr.ini` in Notepad.)*

---

## 8. vr.ini reference — every setting explained

`enshrouded_vr\vr.ini`, section `[vr]`. Most values apply **live**. Values marked ⟳ apply on the next game start.
Values marked *advanced* are tuned for this game: leave them unless you are troubleshooting.

| Key | Default | Values | Meaning |
|---|---|---|---|
| `xr_runtime` ⟳ | `auto` | `auto`, `meta`, `vd`, `steamvr`, `pico`, `active`, or a full path to a runtime `.json` | Which OpenXR runtime to use. `auto` checks active runtime, then Meta, then Virtual Desktop, then others, picking the first with a headset connected. PICO and SteamVR are used only if active or chosen explicitly. Env override: `EVR_XR_RUNTIME`. |
| `force_window` ⟳ | `2496x1872` | `WxH` (`640x480`–`8192x8192`) or `0` | Game frame size forced by the mod (requires **Windowed** mode). `2496x1872` (4:3) is the default; presets include `2880x2160` (Author Golden), `3200x2400`, `3680x3200`, square sizes (`2160x2160`, `2560x2560`), or any custom `WxH` up to `8192x8192` (clamped automatically to the OpenXR runtime's `maxSwapchainImageWidth/Height`). `0` = off. |
| `layer_eyefov` | `1` | `1` / `0` | Fit the image to each eye's lens FOV. **Required for Quest 3** and other angled-lens headsets. Harmless on others. |
| `stereo` | `1` | `1` stereo, `-1` swapped eyes, `0` mono | Stereo mode (**ScrollLock**). |
| `ipd_pct` | `120` | 10–400 (ini accepts 0–1000) | Stereo strength: eye separation as % of your real IPD. Default `120`; Author Golden uses `150` with `2880x2160`. Higher = stronger 3D but a smaller-looking world. See §9. |
| `cam_dist_pct` | `100` | 20–150 | Third-person camera distance as % of the game's own distance (VR image only). Closer (e.g. 20–80%) gives more depth at normal world scale. |
| `head_look` | `1` | `1` / `0` | Head rotation turns the view (**Num5**). `0` = fixed stereo screen, mouse/controller only. |
| `head_pos` | `1` | `1` / `0` | 6DoF: head position moves the eyes (**Num8**, lean in/out). |
| `head_tracking` | `1` | `1` / `0` | Master switch for head tracking (**Insert**). |
| `fov_override` | `1` | `1` / `0` | Render the headset's full FOV instead of the game's FOV slider (**Num\***). |
| `fov_axis` | `0` | `0` FILL / `1` FIT | FILL = the frame covers the headset's full height (**Num/**). FIT = full width (bands top/bottom). |
| `fov_pct` | `100` | 60–100 (ini accepts 50–120) | Rendered FOV as % of the headset FOV. Lower = sharper centre and slightly faster, black edges. |
| `hud_mode` | `2` | `0` in image, `1` panel 55°, `2` panel 70° | HUD display (**NumDel**). Head-locked panel at `hud_dist_cm`. |
| `hud_dist_cm` | `150` | 50–500 | HUD panel distance in cm. |
| `hud_sync` | `1` | `1` / `0` | Update the HUD from one eye only. Stops doubled world prompts ("E — Pick up"). |
| `dlss_fix` | `1` | `1` / `0` | DLSS/DLAA stereo fix (**Num1**): separate DLSS history per eye plus motion vectors recomputed for that eye. Removes ghosting and halos. Calibrates automatically in the first seconds; if the game uses FSR/TAA, image is passed through untouched. Log: `[mvfix] … calibrated=1`. |
| `post_sharpen` | `50` | 0–100 | AMD CAS sharpening of the final image (**Num9** cycles 0/25/50/75/100). `0` = off. |
| `post_contrast`, `post_saturation`, `post_brightness` | `100` | 50–200 (saturation 0–200) | Colour controls in %. When `post_sharpen=0` and all colour controls are `100`, no extra compute pass runs. |
| `menu_deg` | `60` | 20–100 | Width of the virtual menu/inventory screen in degrees (**PageUp** / **PageDown**). |
| `menu_shape` | `0` | `0` frame, `1` 4:3, `2` 16:10, `3` 16:9 | Aspect crop of the virtual menu screen (**End**). `0` shows the full frame. |
| `pair_lock` | `1` | *advanced* | Show only complete left+right pairs rendered with the same head pose. Prevents double images when turning your head. |
| `pair_rate` | `0` | *advanced* | Alternative pacing for games running at ≥2× the headset rate. Keep `0`. |
| `pose_lag` | `2` | *advanced*, 0–3 | Frames between head pose and the image it is applied to. |
| `head_mode` | `1` | *advanced* | `1` = third-person head rotation applied to the final view (not to camera orbit). |
| `yaw_sign`, `pitch_sign` | `1` | *advanced* | Axis directions (`1` / `-1`). |
| `roll_sign` | `0` | *advanced* | `0` = horizon stays level, and the headset compensates for head roll (most comfortable). |
| `fov_mode`, `fov_off`, `mat_proj`, `pose_log` | — | *advanced/diagnostic* | Internal. Do not change. |

Section `[keys]`: `action=Key`, using names like `Home`, `Insert`, `PageUp`, `PageDown`, `End`, `Num0`–`Num9`, `Num+`, `Num-`, `Num*`, `Num/`, `NumDel`,
`F1`–`F12`, `A`–`Z`, `0`–`9`, `[`, `]`, `ScrollLock`, `None` = unbound.

---

## 9. Comfort guide: depth, world scale, HUD, first-person & gamepad

**Depth vs. world scale.** Raising stereo strength (`ipd_pct`) above 100% makes 3D stronger, but makes the world look smaller, like a
miniature diorama. That is how stereo vision works: 2× eye distance looks like a 2× smaller world.
Default `120%` is balanced for most players; the author's **Author Golden** preset uses `150%` at `2880x2160` (`cam_dist_pct=100`).
To get **more depth at natural scale**:
1. **Move the camera closer** (**Num4**, `cam_dist_pct` 50–80%): nearby terrain and your character get strong real depth.
2. **Keep 6DoF on** (**Num8**, default ON) for natural parallax when leaning.
3. Keep **full headset FOV** on (**Num\***, FILL).

If you experience **motion sickness**:
- Try **Num5** (`head_look=0`) to lock the view as a giant 3D stereo screen where head turns do not rotate the camera.
- Try **Num8** (`head_pos=0`) if 6DoF movement (or headset vibration while speaking) feels uncomfortable.
- Lower `ipd_pct` toward **100%** and make sure the game holds a locked **72+ fps** without drops.

**First-person options:**
- The game's own **Z** key (native first-person view, designed for building) works out of the box in VR.
- You can also pull the third-person camera closer down to **20%** using **Num4** (and reset back to 100% for combat with **Num3**).
- Full head/body-mesh hiding for dedicated first-person combat/exploration is in the project backlog and **not yet implemented**.

**Playing with a gamepad (3rd person + head look):**
- Works out of the box with `head_look=1` (default). Move and steer the camera normally with your controller while freely looking around in 3D with your head.

**HUD & Menus:** `hud_mode=2` (70° panel) is the comfortable default for exploring; press **NumDel** to switch to 55° (combat, keeps bars tighter in view) or `0` (in-world).
When the mouse cursor is visible (menus/inventory/map), head look pauses and the game appears on a flat virtual screen (`menu_deg=60`, resize with **PageUp**/**PageDown**, crop with **End**).

---

## 10. Troubleshooting & FAQ

Always check `enshrouded_vr\vrlog.txt` first (the settings app has *Open log*). Attach it to any bug report.
`vrlog_prev.txt` holds the previous session.

| Symptom | Cause / fix |
|---|---|
| Game starts flat, nothing in the headset | The VR link was not running, or the wrong runtime was picked. Start Link/VD/SteamVR first. Check `[xr] using runtime [...]` in `vrlog.txt`, or set `xr_runtime` explicitly (§8). |
| Log: `XR_ERROR_FORM_FACTOR_UNAVAILABLE` | That runtime has no headset connected (e.g., VD is active while using Quest Link). `auto` tries the next runtime; otherwise select explicitly. |
| Quest: the world shows **two images that never fuse** | `layer_eyefov` is `0`. Set `layer_eyefov=1`. |
| Black/grey screen or `xrCreateSwapchain … RUNTIME_FAILURE` (especially after switching VR mods) | OpenXR runtime session state is stale. Restart Virtual Desktop Streamer / Meta Link / SteamVR once, then start the game. |
| Shaking / vibrating world, narrow FOV, or edge doubling after a game update | Make sure you are on **v1.3.1+** and check `vrlog.txt` for `[hook] render-fov hook INSTALLED` + `projection-fov hook INSTALLED` + `fov-source hook INSTALLED`. |
| Halos / ghosting around character and foliage | Use NVIDIA **DLSS Quality** (or DLAA) and keep `dlss_fix=1` (**Num1**, 2 beeps). Check `[mvfix] … calibrated=1` in `vrlog.txt`. Not available with FSR/TAA. |
| Stutter or judder | FPS dropped below headset Hz. Switch from DLAA to **DLSS Quality**, turn **V-Sync Off**, lower graphics preset, or use 72 Hz. On Air Link, lower bitrate to 150 Mbps. |
| Requested `force_window` is ignored or smaller than set | Display Mode must be **Windowed** (`[win] force_window ... Fullscreen mode -> ignored`). Sizes > `8192` or above your OpenXR runtime's `maxSwapchainImageWidth/Height` are clamped (logged as `[win] force_window ... exceeds maxSwapchain ... -> clamped`). |
| Antivirus flags `dinput8.dll` or `EnshroudedVR-Config.exe` | Known false positives for unsigned hook DLLs and unsigned .NET 4.8 WinForms apps. `EnshroudedVR-Config.exe` is **optional** (delete it and edit `vr.ini` in Notepad), and all source + build scripts are open on GitHub. |
| Does a gamepad work with 3rd-person head look? | Yes — out of the box with `head_look=1`. |
| Is there a 1st-person mode? | Press the game's **Z** key for native first-person view, or use **Num4** (`cam_dist_pct` down to 20%). Full head-hiding FPP is not implemented yet. |
| Does it work on AMD GPUs or Linux? | Community reports confirm **Linux + AMD RX 7900 XTX + Quest 2** works via standard Vulkan. Note that `dlss_fix` only applies to NVIDIA DLSS/DLAA; FSR/TAA renders normally without MV fix. |
| Hotkeys do nothing | The game window must be focused. Check `[key]` lines in `vrlog.txt`. |
| Need to play flat temporarily | Settings app → *Disable VR*, or create an empty `enshrouded_vr\xr_off.txt`. |

---

## 11. Known limitations

- **Alternate-eye rendering (AER).** Each eye updates on alternating frames (36 Hz per eye at 72 fps), so the game **must hold FPS >= your headset's refresh rate** (72+ fps at 72 Hz) and fast-moving action can still show slight ghosting compared to native dual-view VR. With NVIDIA DLSS/DLAA (`dlss_fix=1`) and pose-locked pairs (`pair_lock=1`), static scenes, foliage, and head turns stay clean.
- **No motion controllers.** Keyboard & mouse or standard gamepad only.
- **No dedicated FPP head/body-mesh hiding yet.** Use the game's native **Z** key or **Num4** (`cam_dist_pct` down to 20%).
- **2D HUD panel.** Drawn from one eye on a head-locked quad (not stereoscopic).
- **Menus & oversized window.** With square resolutions, menus lay out as squares (`2496x1872` 4:3 default keeps menus wider; or adjust `menu_deg` / `menu_shape`). The desktop monitor shows only the centre of an oversized Windowed frame.
- **Author testing hardware:** NVIDIA RTX 5090 on Windows 11 (Quest 3 Air Link & Pico Neo 3 VDXR). AMD / Linux are supported by plain Vulkan and confirmed by community reports, not tested directly on the author's bench.

---

## 12. Game updates

The mod locates the game's camera and FOV code using masked byte-pattern signatures. In `v1.3.1`, the render-FOV locator uses a
hint-free full `.text` scan with a layout guard (`fov_site_ok`) supporting both pre-hotfix (`0x5b8`) and November 2026 (`0x5c8`) builds,
and optional hooks install independently (`r1_optchain`) rather than aborting together. If a future game patch changes code enough to break a hook,
`vrlog.txt` reports the missing `[hook] … INSTALLED` line and the game continues running safely. Update the mod when a new release is published.

---

## 13. Uninstall & switching VR mods

### Automatic (recommended)
Run **`Uninstall_EnshroudedVR.bat`** in the game folder (`Enshrouded\`):
- Refuses to run if `enshrouded.exe` is still open.
- Checks for the `enshrouded_vr` marker inside `dinput8.dll` before deleting it — if `dinput8.dll` belongs to another mod, it is **preserved**.
- Removes only known EnshroudedVR files (`openxr_loader.dll`, `EnshroudedVR-Config.exe`, `vrlog*.txt`, `vr.ini`, and matching doc files) and removes `enshrouded_vr\` only when empty (never deletes `.bak` files or custom backups).
- CLI options: `--yes` / `-y` / `/y` (unattended), `--keep-config` (preserves `enshrouded_vr\vr.ini`), `--help`.

### Manual
Delete `dinput8.dll` (only if it is EnshroudedVR's), `Uninstall_EnshroudedVR.bat`, and the `enshrouded_vr` folder. No game files are modified. Switch Display Mode back to Fullscreen in Graphics settings if desired.

### Switching to/from another VR mod
When switching between VR mods (e.g. momotori01 or another OpenXR mod), **restart your OpenXR runtime once** (Virtual Desktop Streamer / Meta Quest Link / SteamVR) after swapping files so no stale OpenXR session blocks the next launch.

---

## 14. How it works

For the curious and for other modders.

- **Loading:** `dinput8.dll` is a proxy DLL forwarding DirectInput to the real system DLL while hooking `GetProcAddress` for the game's Vulkan loader. No game files are modified on disk.
- **Rendering:** Enshrouded (Keen Games' Holistic engine) is Vulkan-only. The mod initializes an **OpenXR** session on the game's Vulkan device (`XR_KHR_vulkan_enable`), reads `maxSwapchainImageWidth/Height` for safe `force_window` clamping, optionally runs an AMD CAS / colour compute pass (synchronized with `VK_PIPELINE_STAGE_COMPUTE_SHADER_BIT` via `r3_waitscope`), and copies each frame into the XR swapchains.
- **Camera & FOV:** masked signature hooks patch the render-camera builder (rotating the final view matrix in third person and offsetting each eye along view-right) and inject the headset FOV at its source + projection builder + frame camera record (`r1_optchain` + `r4_fovrestore` safe snapshot/restore). Complete pose-locked pairs select their frustum by value per lifecycle epoch (`r2_projsel`).
- **DLSS stereo fix:** each eye gets its own `NVSDK_NGX` feature handle, and a self-calibrating compute shader (`mvfix`) rebuilds motion vectors against the *same* eye two frames earlier.
- **HUD & Window:** the game's final UI render pass is redirected into a transparent quad (`XrCompositionLayerQuad`); the Windowed game window is subclassed and centered so oversized frames and the virtual menu cursor cover the full client area.

---

## 15. Building from source

Repository layout: `src/proxy/` (the DLL, including `r1_optchain.h`, `r2_projsel.h`, `r3_waitscope.h`, `r4_fovrestore.h`), `src/config/` (settings app), `src/third_party/` (Vulkan and OpenXR headers).

- **Mod DLL:** Visual Studio 2022 (MSVC, C++17, x64). Run `src/proxy/build_public.bat` to build
  `src/proxy/build_public/dinput8.dll` (release configuration, `/DEVR_PUBLIC`). `src/proxy/build.bat` builds the developer configuration.
- **Shaders:** `src/proxy/shaders/*.comp` compile to SPIR-V headers via `python tools/spv2h.py`. Pre-generated headers (`mvfix_comp.h`, `post_comp.h`) are included in the repository.
- **OpenXR loader:** `openxr_loader.dll` from the Khronos OpenXR SDK (NuGet package `OpenXR.Loader`, 1.1.x, x64).
- **Settings app:** `src/config/build.bat` using the `.NET Framework 4.8` `csc.exe` shipped with Windows (no extra SDK required).

Pull requests and issue reports are welcome. Please attach `enshrouded_vr\vrlog.txt` and include your headset, runtime, GPU, and game build.

---

## 16. Credits & license

- Mod, research and code: **ivannikoffm**.
- The DLSS evaluate-wrapper signature was first identified in momotori01's ENSHROUDED-VR-MOD (Unlicense) — thanks!
- Thanks to the Flat2VR community and the UEVR / VR modding playbook authors for inspiration, and to community testers (including Linux/AMD reports).
- OpenXR loader © The Khronos Group Inc., Apache-2.0 OR MIT. See `THIRD_PARTY_NOTICES.txt`.
- Enshrouded © Keen Games. This is an unofficial fan project, not affiliated with Keen Games.

EnshroudedVR is released under the **MIT License**. See `LICENSE.txt`.
