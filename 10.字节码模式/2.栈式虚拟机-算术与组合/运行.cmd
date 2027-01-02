@echo off
chcp 65001 >nul
dotnet run --project "%~dp0StackVm.csproj" -c Release
pause
