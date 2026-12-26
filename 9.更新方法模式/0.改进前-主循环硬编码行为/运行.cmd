@echo off
chcp 65001 >nul
dotnet run --project "%~dp0Before.csproj" -c Release
pause
