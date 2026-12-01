@echo off
setlocal enabledelayedexpansion

cd /d "%~dp0"

set "PROJECT=PlayerFrisk.csproj"
set "CONFIG=Release"
set "TFM=net48"
set "DLL_NAME=PlayerFrisk.dll"
set "VERSION=1.0.0"
set "ZIP_NAME=PlayerFrisk-v%VERSION%.zip"

echo ==========================================
echo  Building %PROJECT% (%CONFIG%)
echo ==========================================

dotnet build "%PROJECT%" -c %CONFIG%
if errorlevel 1 (
    echo.
    echo [ERROR] Build failed!
    exit /b 1
)

if not exist "release" mkdir "release"
if not exist "release\Libraries" mkdir "release\Libraries"

copy /Y "bin\%CONFIG%\%TFM%\%DLL_NAME%" "release\%DLL_NAME%" >nul
if errorlevel 1 (
    echo [ERROR] Failed to copy %DLL_NAME% to release\
    exit /b 1
)

if exist "bin\%CONFIG%\%TFM%\0Harmony.dll" (
    copy /Y "bin\%CONFIG%\%TFM%\0Harmony.dll" "release\Libraries\0Harmony.dll" >nul
)
if exist "0Harmony.LICENSE.txt" (
    copy /Y "0Harmony.LICENSE.txt" "release\Libraries\0Harmony.LICENSE.txt" >nul
)

if exist "release\%ZIP_NAME%" del /F /Q "release\%ZIP_NAME%"

powershell -NoProfile -ExecutionPolicy Bypass -Command "Compress-Archive -Path 'release\%DLL_NAME%', 'release\Libraries', 'README.md', 'LICENSE' -DestinationPath 'release\%ZIP_NAME%' -Force"
if errorlevel 1 (
    echo [ERROR] Failed to create %ZIP_NAME%
    exit /b 1
)

echo.
echo [OK] Build complete:
echo   - release\%DLL_NAME%
echo   - release\Libraries\0Harmony.dll
echo   - release\%ZIP_NAME%
echo ==========================================
endlocal
