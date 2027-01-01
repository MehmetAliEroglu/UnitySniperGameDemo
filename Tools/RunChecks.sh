#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")/.."
work=$(mktemp -d)
mcs -optimize+ -langversion:latest -out:"$work/seed.exe" Assets/_Game/Operations/Core/*.cs Tools/Operations/Verify.cs
mono "$work/seed.exe" 1000
mcs -optimize+ -langversion:latest -out:"$work/report.exe" Assets/_Game/AfterAction/Core/Report.cs Tools/AfterAction/Verify.cs
mono "$work/report.exe"
mcs -optimize+ -langversion:latest -out:"$work/maps.exe" Assets/_Game/Operations/Core/*.cs Tools/Operations/Export.cs
mkdir -p "$work/data"
mono "$work/maps.exe" "$work/data"
echo "Map JSON: $work/data"
