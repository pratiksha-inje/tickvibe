@echo off
cd /d "%~dp0"
echo TickVibe - http://localhost:5041
dotnet run --no-build --launch-profile http
if errorlevel 1 pause
