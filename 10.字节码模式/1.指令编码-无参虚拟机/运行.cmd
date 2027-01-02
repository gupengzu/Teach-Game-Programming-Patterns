@echo off
chcp 65001 >nul
dotnet run --project "%~dp0BytecodeVm.csproj" -c Release
pause
