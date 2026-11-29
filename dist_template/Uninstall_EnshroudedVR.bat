@echo off
setlocal EnableExtensions EnableDelayedExpansion

set "GAME_DIR=%~dp0"
set "YES=0"
set "KEEP_CFG=0"

:parse_args
if "%~1"=="" goto :args_done
if /i "%~1"=="--yes" set "YES=1" & shift & goto :parse_args
if /i "%~1"=="-y" set "YES=1" & shift & goto :parse_args
if /i "%~1"=="/y" set "YES=1" & shift & goto :parse_args
if /i "%~1"=="--keep-config" set "KEEP_CFG=1" & shift & goto :parse_args
if /i "%~1"=="--help" goto :usage
if /i "%~1"=="-h" goto :usage
if /i "%~1"=="/?" goto :usage
echo [ERROR] Unknown option: %~1
echo.
goto :usage_err

:usage
echo EnshroudedVR Uninstaller
echo Usage: Uninstall_EnshroudedVR.bat [--yes ^| -y ^| /y] [--keep-config] [--help]
echo.
echo   --yes, -y, /y    Non-interactive mode (no prompt, no pause)
echo   --keep-config    Keep enshrouded_vr\vr.ini
echo   --help, -h, /?   Show this help
exit /b 0

:usage_err
echo Usage: Uninstall_EnshroudedVR.bat [--yes ^| -y ^| /y] [--keep-config] [--help]
exit /b 2

:args_done
echo EnshroudedVR Uninstaller
echo Target folder: %GAME_DIR%
echo.

"%SystemRoot%\System32\tasklist.exe" /FI "IMAGENAME eq enshrouded.exe" /NH 2>nul | "%SystemRoot%\System32\find.exe" /I "enshrouded.exe" >nul 2>&1
if !errorlevel! equ 0 goto :game_running

if "!YES!"=="1" goto :do_uninstall
set "ANS="
set /p "ANS=Remove EnshroudedVR from this folder? [Y/N]: "
if /i not "!ANS!"=="Y" goto :cancelled
echo.

:do_uninstall
call :remove_dinput8

call :del_mod_file "enshrouded_vr\openxr_loader.dll"
call :del_mod_file "enshrouded_vr\EnshroudedVR-Config.exe"
call :del_mod_file "enshrouded_vr\vrlog.txt"
call :del_mod_file "enshrouded_vr\vrlog_prev.txt"
call :del_mod_file "enshrouded_vr\vrlog_post.txt"
call :del_mod_glob "enshrouded_vr\vrlog_s*.txt"

if "!KEEP_CFG!"=="1" goto :keep_cfg
call :del_mod_file "enshrouded_vr\vr.ini"
call :del_mod_file "enshrouded_vr\xr_off.txt"
goto :after_cfg

:keep_cfg
if exist "%GAME_DIR%enshrouded_vr\vr.ini" echo [KEEP] Preserved enshrouded_vr\vr.ini

:after_cfg
call :remove_vr_dir

call :del_doc_if_match "README.md" "EnshroudedVR is an unofficial mod that runs Enshrouded"
call :del_doc_if_match "THIRD_PARTY_NOTICES.txt" "enshrouded_vr/openxr_loader.dll"
call :del_doc_if_match "LICENSE.txt" "Copyright (c) 2026 ivannikoffm"

echo.
echo [DONE] EnshroudedVR removed.
echo [TIP] If you switch to another VR mod (for example momotori01 or Flat2VR), restart your OpenXR runtime once (Virtual Desktop Streamer / Meta Quest Link / SteamVR).
echo [TIP] If you changed Display Mode to Windowed for EnshroudedVR, you can switch it back in the game's Graphics settings.
if "!YES!"=="0" pause
exit /b 0

:game_running
echo [ERROR] enshrouded.exe is currently running. Please close the game before uninstalling.
if "!YES!"=="0" pause
exit /b 1

:cancelled
echo [CANCELLED] Uninstall aborted. No files were changed.
pause
exit /b 0

:remove_dinput8
if not exist "%GAME_DIR%dinput8.dll" goto :dinput8_missing
"%SystemRoot%\System32\findstr.exe" /M /C:"enshrouded_vr" "%GAME_DIR%dinput8.dll" >nul 2>&1
if !errorlevel! neq 0 goto :dinput8_foreign
del /f /q "%GAME_DIR%dinput8.dll" >nul 2>&1
if exist "%GAME_DIR%dinput8.dll" goto :dinput8_locked
echo [OK] Removed dinput8.dll
exit /b 0

:dinput8_missing
echo [SKIP] dinput8.dll not found
exit /b 0

:dinput8_foreign
echo [SKIP] dinput8.dll belongs to another mod (preserved)
exit /b 0

:dinput8_locked
echo [WARN] Could not remove dinput8.dll - file may be locked.
exit /b 0

:del_mod_file
if not exist "%GAME_DIR%%~1" exit /b 0
del /f /q "%GAME_DIR%%~1" >nul 2>&1
if exist "%GAME_DIR%%~1" goto :del_mod_warn
echo [OK] Removed %~1
exit /b 0

:del_mod_warn
echo [WARN] Could not remove %~1
exit /b 0

:del_mod_glob
set "PATTERN=%~1"
for %%F in ("%GAME_DIR%%PATTERN%") do (
    if exist "%%~fF" (
        del /f /q "%%~fF" >nul 2>&1
        if not exist "%%~fF" echo [OK] Removed enshrouded_vr\%%~nxF
    )
)
exit /b 0

:remove_vr_dir
if not exist "%GAME_DIR%enshrouded_vr" exit /b 0
rd "%GAME_DIR%enshrouded_vr" >nul 2>&1
if exist "%GAME_DIR%enshrouded_vr" goto :keep_vr_dir
echo [OK] Removed empty enshrouded_vr\ folder
exit /b 0

:keep_vr_dir
echo [KEEP] enshrouded_vr\ kept (contains preserved config, logs, or user backups)
exit /b 0

:del_doc_if_match
if not exist "%GAME_DIR%%~1" exit /b 0
"%SystemRoot%\System32\findstr.exe" /M /C:"%~2" "%GAME_DIR%%~1" >nul 2>&1
if !errorlevel! neq 0 goto :doc_foreign
del /f /q "%GAME_DIR%%~1" >nul 2>&1
if exist "%GAME_DIR%%~1" goto :del_mod_warn
echo [OK] Removed %~1
exit /b 0

:doc_foreign
echo [SKIP] %~1 does not belong to EnshroudedVR (preserved)
exit /b 0
