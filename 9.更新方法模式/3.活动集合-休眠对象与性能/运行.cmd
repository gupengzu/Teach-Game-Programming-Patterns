@echo off
chcp 65001 >nul
dotnet run --project "%~dp0ActiveCollection.csproj" -c Release
pause
