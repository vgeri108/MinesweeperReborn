@echo off
setlocal

title MinesweeperReborn - Android Release Build

echo ==========================================
echo   MinesweeperReborn Android Release Build
echo ==========================================
echo.

echo Enter keystore password:
for /f "delims=" %%A in ('powershell -NoProfile -Command "$p = Read-Host -AsSecureString; $b = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($p); try { [Runtime.InteropServices.Marshal]::PtrToStringBSTR($b) } finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($b) }"') do set "MSR_KEYSTORE_PASSWORD=%%A"

if not defined MSR_KEYSTORE_PASSWORD (
    echo.
    echo ERROR: Password was not entered!
    pause
    exit /b 1
)

set "MSR_KEY_PASSWORD=%MSR_KEYSTORE_PASSWORD%"

echo.
echo Checking signing configuration...
echo.

dotnet msbuild MinesweeperReborn.Android.csproj -property:Configuration=Release -getProperty:AndroidKeyStore,AndroidSigningKeyStore,AndroidSigningKeyAlias

echo.
echo Building Release APK...
echo.

dotnet publish -c Release

if errorlevel 1 (
    echo.
    echo ERROR: Build failed!
    set "MSR_KEYSTORE_PASSWORD="
    set "MSR_KEY_PASSWORD="
    pause
    exit /b 1
)

echo.
echo ==========================================
echo   BUILD SUCCESSFUL
echo ==========================================
echo.
echo APK location:
echo bin\Release\net10.0-android\publish\
echo.

set "MSR_KEYSTORE_PASSWORD="
set "MSR_KEY_PASSWORD="

pause
