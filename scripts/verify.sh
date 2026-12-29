#!/usr/bin/env bash
# Every gate a change must pass. CI runs verify.ps1, which does the same.
set -euo pipefail
cd "$(dirname "$0")/.."

echo "== 1/4 no package dependencies"
if grep -rnE '<(PackageReference|PackageVersion|GlobalPackageReference)' --include='*.csproj' --include='*.props' --include='*.targets' .; then
  echo "Package references are not allowed."; exit 1
fi
echo "== 2/4 build (warnings are errors)"
dotnet build rocli.slnx -nologo
echo "== 3/4 format"
dotnet format rocli.slnx --verify-no-changes --no-restore
echo "== 4/4 tests"
dotnet run --project tests/Rocli.Tests --no-build
echo "ALL GATES PASSED"
