@echo off
REM Opens the Unity project at the correct root.
REM
REM Double-click this instead of browsing to the project in Explorer or Unity
REM Hub. Unity treats ANY folder you point it at as a project root, so landing
REM one folder too deep silently creates an empty project inside this one -
REM which looks exactly like "the scene is missing".

setlocal

set "PROJECT=%~dp0src\LittleGardenHelpers"
set "UNITY=C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe"

if not exist "%UNITY%" (
    echo.
    echo Unity 6000.6.0f1 was not found at:
    echo   %UNITY%
    echo.
    echo Install it from Unity Hub, or edit the UNITY line in this file if your
    echo editor lives somewhere else.
    echo.
    pause
    exit /b 1
)

if not exist "%PROJECT%\ProjectSettings\ProjectVersion.txt" (
    echo.
    echo No Unity project found at:
    echo   %PROJECT%
    echo.
    echo This .bat must sit in the repository root, next to the src folder.
    echo.
    pause
    exit /b 1
)

echo Opening Little Garden Helpers...
start "" "%UNITY%" -projectPath "%PROJECT%"
