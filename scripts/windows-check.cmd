@echo off
rem Runs the gates, a live lookup and a release build on Windows. Output goes to windows-check.log.
cd /d "%~dp0.."
chcp 65001 >nul
set LOG=windows-check.log
echo Running, this takes a few minutes...

echo == SDK > %LOG%
dotnet --version >> %LOG% 2>&1

echo == build >> %LOG%
dotnet build rocli.slnx -nologo >> %LOG% 2>&1
echo exit=%errorlevel% >> %LOG%

echo == format >> %LOG%
dotnet format rocli.slnx --verify-no-changes --no-restore >> %LOG% 2>&1
echo exit=%errorlevel% >> %LOG%

echo == tests >> %LOG%
dotnet run --project tests/Rocli.Tests --no-build >> %LOG% 2>&1
echo exit=%errorlevel% >> %LOG%

echo == publish win-x64 (downloads Microsoft runtime packs from nuget.org) >> %LOG%
dotnet publish src/Rocli -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -p:RestoreSources=https://api.nuget.org/v3/index.json -o publish\win-x64 >> %LOG% 2>&1
echo exit=%errorlevel% >> %LOG%

echo == live lookup >> %LOG%
publish\win-x64\rocli.exe verifirma 14399840 >> %LOG% 2>&1
echo exit=%errorlevel% >> %LOG%

echo == live bulk to Excel >> %LOG%
if not exist dist mkdir dist
(echo cui& echo 14399840& echo 1590082) > dist\sample.csv
rem Separate process, so wait to respect ANAF's limit of one request per second.
timeout /t 2 /nobreak >nul
publish\win-x64\rocli.exe verifirma --file dist\sample.csv --out dist\report.xlsx >> %LOG% 2>&1
echo exit=%errorlevel% >> %LOG%

echo Done. See windows-check.log
pause
