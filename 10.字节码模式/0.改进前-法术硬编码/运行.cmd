@echo off
chcp 65001 >nul
dotnet run --project "%~dp0HardcodedSpells.csproj" -c Release
pause
