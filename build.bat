@echo off
setlocal
cd /d "%~dp0"
dotnet restore
if errorlevel 1 goto fail
dotnet publish ".\SH.AH.KS.GAMING.HUB\SH.AH.KS.GAMING.HUB.csproj" -c Release -o ".\publish"
if errorlevel 1 goto fail
copy /Y ".\vip.json" ".\publish\vip.json" >nul
echo.
echo Build complete. Output: %~dp0publish
pause
exit /b 0
:fail
echo.
echo BUILD FAILED. Check the error above.
pause
exit /b 1
