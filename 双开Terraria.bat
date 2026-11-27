@echo off
setlocal EnableExtensions

rem ============================================================
rem  Multi-instance launcher (bypasses Steam's single-instance
rem  limit by starting each copy with its own working directory)
rem ============================================================
rem  How to use:
rem    1. Edit the values below if needed.
rem    2. Double-click this file while the base game is already
rem       running, to open extra window(s) alongside it.
rem  INSTANCES = how many EXTRA windows to open.
rem    - 1 = one extra window (default, the common case)
rem    - 2 = two extra windows, etc.
rem ============================================================

set "GAME_EXE=D:\steam\steamapps\common\Terraria\Terraria.exe"
set "INSTANCES=1"

rem ============================================================
rem  (Do not edit below unless you know what you are doing)
rem ============================================================

rem Derive the game folder from the exe path. The /D working-dir
rem flag is what makes a second copy actually start.
for %%P in ("%GAME_EXE%") do set "GAME_DIR=%%~dpP"

set /a N=0
:launch
set /a N+=1
if %N% gtr %INSTANCES% goto done

start "Game #%N%" /D "%GAME_DIR%" "%GAME_EXE%"

rem Small pause so the two launches don't race each other.
timeout /t 2 /nobreak >nul
goto launch

:done
echo Done. Launched %INSTANCES% window(s).
timeout /t 3 /nobreak >nul
endlocal
