# Every gate a change must pass. Same steps as verify.sh.
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')

function Invoke-Step($name, [scriptblock]$step) {
    Write-Host "== $name"
    & $step
    if ($LASTEXITCODE -ne 0) { throw "Failed: $name" }
}

Write-Host '== 1/4 no package dependencies'
$references = Get-ChildItem -Recurse -Include *.csproj, *.props, *.targets |
    Select-String -Pattern '<(PackageReference|PackageVersion|GlobalPackageReference)'
if ($references) { $references; throw 'Package references are not allowed.' }

Invoke-Step '2/4 build (warnings are errors)' { dotnet build rocli.slnx -nologo }
Invoke-Step '3/4 format' { dotnet format rocli.slnx --verify-no-changes --no-restore }
Invoke-Step '4/4 tests' { dotnet run --project tests/Rocli.Tests --no-build }
Write-Host 'ALL GATES PASSED'
