@echo off
setlocal EnableExtensions DisableDelayedExpansion
title Dumna - Shola Forest
pushd "%~dp0" || exit /b 1
echo Dumna - Shola Forest    /    Unity 6
echo.
if not exist "Assets\Scenes\Shola.unity" goto unpack
if not exist "ProjectSettings\ProjectVersion.txt" goto unpack
if not exist "Assets\Resources\Wild\Bengal.bytes" goto unpack
set "ED="
if defined UNITY_EDITOR if exist "%UNITY_EDITOR%" set "ED=%UNITY_EDITOR%"
if defined ED goto found
set "BASE=%ProgramFiles%\Unity\Hub\Editor"
if exist "%BASE%\6000.0.38f1\Editor\Unity.exe" set "ED=%BASE%\6000.0.38f1\Editor\Unity.exe"
if defined ED goto found
echo The default installation for Unity 6000.0.38f1 was not found.
echo If Unity 6 is installed elsewhere, select its Editor\Unity.exe file.
echo Cancel the picker to open the Unity installation page.
for /f "usebackq delims=" %%E in (`powershell.exe -NoProfile -STA -Command "Add-Type -AssemblyName System.Windows.Forms; $p=New-Object System.Windows.Forms.OpenFileDialog; $p.Title='Select the Unity 6 Editor - Unity.exe'; $p.InitialDirectory=$env:BASE; $p.Filter='Unity Editor (Unity.exe)|Unity.exe'; if($p.ShowDialog() -eq 'OK' -and $p.SafeFileName -eq 'Unity.exe'){ $p.FileName }"`) do set "ED=%%E"
if not defined ED goto install
if not exist "%ED%" goto install
:found
for %%F in ("%ED%") do set "EDITOR_DIR=%%~dpF"
echo Using "%ED%"
echo Project "%CD%"
if exist "Temp\UnityLockfile" goto busy
if not exist "Builds" mkdir "Builds"
if not exist "Builds" goto unpack
set "ANDROID=%EDITOR_DIR%Data\PlaybackEngines\AndroidPlayer"

if not exist "%ANDROID%\." goto modules
if not exist "%ANDROID%\SDK\platform-tools\adb.exe" echo Bundled Android SDK missing. Unity must have a custom SDK configured.
if not exist "%ANDROID%\NDK\source.properties" echo Bundled NDK missing. Unity must have a custom NDK configured.
if not exist "%ANDROID%\OpenJDK\bin\java.exe" echo Bundled JDK missing. Unity must have a custom JDK configured.
echo Building Android ARM64. Wait for the result. The first build can take several minutes.
echo The log is in Builds\android.log
start "" /wait "%ED%" -batchmode -quit -nographics -projectPath "%CD%" -buildTarget Android -executeMethod DumnaBuild.Android -logFile "%CD%\Builds\android.log"
if errorlevel 1 goto problem
if not exist "Builds\Dumna-Shola.apk" goto problem
for %%F in ("Builds\Dumna-Shola.apk") do if %%~zF LEQ 0 goto problem
echo Build succeeded. See Builds\Dumna-Shola.apk
start "" explorer.exe /select,"%CD%\Builds\Dumna-Shola.apk"
pause
goto done
:problem
echo Build failed. Look for the first error in Builds\android.log.
echo Check Unity Hub sign-in, Android modules, and the first package import.
if exist "Builds\android.log" start "" notepad.exe "%CD%\Builds\android.log"
goto fail

:busy
echo This project appears to be open. Save your work and close it before rerunning.
echo You can also use Dumna - Build Android APK inside the Android Editor.
goto fail
:unpack
echo Extract the entire ZIP into a writable folder, then run this file again.
goto fail
:install
echo Install Unity 6 using Unity Hub and sign in. Choose Android Build Support,
echo Android SDK and NDK Tools, and OpenJDK. Then run this file again.
start "" "https://unity.com/releases/editor/whats-new/6000.0.38f1"
goto fail
:modules
echo In Unity Hub, open Installs and use Add modules for this Editor.
echo Select Android Build Support, Android SDK and NDK Tools, and OpenJDK.
if exist "%ProgramFiles%\Unity Hub\Unity Hub.exe" start "" "%ProgramFiles%\Unity Hub\Unity Hub.exe"
goto fail
:fail
pause
popd
exit /b 1
:done
popd
exit /b 0
