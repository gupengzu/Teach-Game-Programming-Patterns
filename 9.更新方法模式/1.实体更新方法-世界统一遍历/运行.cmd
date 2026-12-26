@echo off
chcp 65001 >nul
dotnet run --project "%~dp0EntityUpdate.csproj" -c Release
pause
