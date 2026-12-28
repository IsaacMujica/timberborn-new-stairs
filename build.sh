#!/usr/bin/env bash
# Compiles the mod and puts it together with the files of mod/ into out/. Needs the .NET SDK and the game's DLLs.
# Usage: build.sh <Timberborn_Data/Managed>
set -euo pipefail
cd "$(dirname "$0")"
name=NewStairs; mod=out/$name
flags=(-c Release -v q -nologo "-p:TimberbornManagedDirectory=$1")
rm -rf out .out && mkdir -p $mod
dotnet build $name.csproj -o .out/main "${flags[@]}"
dotnet build removal/SafeRemoval.csproj -o .out/removal "${flags[@]}" -p:AssemblyName=$name.SafeRemoval "-p:StandInMap=$PWD/removal/standins.txt"
cp -r mod/. $mod/
cp .out/main/$name.dll .out/removal/$name.SafeRemoval.dll $mod/
