@echo off
rem Runs both ATS API test scripts in one go. Double-click this file, or run it from any folder.
rem The backend must already be running on http://localhost:5001 (F5 in Visual Studio).
cd /d "%~dp0"

powershell -NoProfile -Command "try { Invoke-WebRequest -UseBasicParsing -TimeoutSec 5 http://localhost:5001/swagger/v1/swagger.json | Out-Null; exit 0 } catch { exit 1 }"
if errorlevel 1 (
  echo.
  echo The backend is not running on http://localhost:5001.
  echo Start it first: press F5 in Visual Studio, then run this file again.
  echo.
  pause
  exit /b 1
)

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Run-ApiE2E.ps1"
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Run-ApiNegative.ps1"

echo.
echo Both runs are finished. The results are in the output folder:
echo %~dp0output
echo.
pause
