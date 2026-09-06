@echo off
REM Opens the Unity project at the correct root, with the garden scene loaded.
REM
REM ============================================================
REM  DOUBLE-CLICK THIS. Never double-click Garden.unity itself.
REM ============================================================
REM
REM Opening a .unity file from Explorer makes Unity treat the SCENE'S OWN
REM FOLDER as the project root. It does not warn you - it just creates a new,
REM empty project inside Assets\_Project\Scenes and opens that. There are no
REM scripts in it, so the game does not run and the scene looks broken or
REM missing. The same happens if you point Unity Hub at a subfolder.
REM
REM This script passes the project root explicitly, so there is nothing to
REM get wrong.

setlocal

set "PROJECT=%~dp0src\LittleGardenHelpers"
set "SCENE=%PROJECT%\Assets\_Project\Scenes\Garden.unity"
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

REM -projectPath is what makes this safe: the root is stated, never guessed.
REM -openfile then loads the garden scene inside that project.
if exist "%SCENE%" (
    echo Opening Little Garden Helpers with the garden scene...
    start "" "%UNITY%" -projectPath "%PROJECT%" -openfile "%SCENE%"
) else (
    echo Opening Little Garden Helpers...
    echo The garden scene was not found - run
    echo   Little Garden Helpers ^> Build Sample Garden Scene
    echo from the menu once Unity has opened.
    start "" "%UNITY%" -projectPath "%PROJECT%"
)
