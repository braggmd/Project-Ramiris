#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
dotnet run --project tools/TestCli/VoxelMining.Tests.csproj -c Release --nologo
dotnet build VoxelMining.csproj -c Debug --nologo
godot --headless --path . --audio-driver Dummy res://tests/headless_test.tscn
