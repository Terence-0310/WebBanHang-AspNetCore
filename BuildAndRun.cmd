@echo off
setlocal
cd /d "%~dp0"
dotnet --version
if errorlevel 1 goto failed
dotnet restore WebBanHang.csproj
if errorlevel 1 goto failed
dotnet build WebBanHang.csproj --no-restore
if errorlevel 1 goto failed
rem Tao/cap nhat co so du lieu bang Migration (can cong cu dotnet-ef)
dotnet ef --version >nul 2>&1 || dotnet tool install --global dotnet-ef --version 10.0.16
dotnet ef database update --no-build
if errorlevel 1 goto failed
dotnet run --project WebBanHang.csproj --no-build --launch-profile http
if errorlevel 1 goto failed
exit /b 0
:failed
echo.
echo Build or run failed. See the error above.
pause
exit /b 1
