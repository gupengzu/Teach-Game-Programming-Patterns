#!/usr/bin/env bash
set -e
cd "$(dirname "$0")"
dotnet run --project EntityUpdate.csproj -c Release
