# Test evidence

## Gates
`./scripts/verify.sh` on `main` at 1cfa082, 2026-12-29, Linux, .NET 10 SDK:

```
== 1/4 no package dependencies
== 2/4 build (warnings are errors)
    0 Warning(s)
== 3/4 format
== 4/4 tests
34 tests, 34 passed, 0 failed
ALL GATES PASSED
```

CI runs the same gates on Ubuntu and Windows.

## Releases
- v0.2.0: the release run's build, Ubuntu smoke test, Windows smoke test and publish jobs succeeded.
- v0.2.0 Linux x64 archive: checksum matches SHA256SUMS.txt; `--version` and `curs --help` run.
- v0.1.0 Windows x64 against live ANAF: reported by the maintainer; not recorded in the repository.

## Planted defects (each made tests fail)
Recorded on the v1 build, when there were 26 tests; not repeated since.

| Change made on purpose | Result of 26 tests |
| --- | --- |
| Wrong check-digit weights | 8 failed |
| Request gap cut to 100 ms | 1 failed |
| Batch size raised to 500 | 2 failed |
| Spreadsheet formula guard removed | 2 failed |

## End to end (real binary, local fake ANAF, v1 build)
- 234-row file: 232 found, 1 not found, 1 invalid; exit code 1.
- 3 requests of 100, 100 and 32 CUIs at +0.00s, +1.13s, +2.24s.
- The XLSX opened with openpyxl: 234 data rows, 13 columns, real date cells.
- ANAF unreachable: 4 attempts, exit code 3.

## Not verified
- `curs` against the live BNR feed
- `install.ps1`
- ARM64 builds (built, never run)
- XLSX opened in Excel
- `verify.ps1` run by hand (CI covers it on Windows)
- winget, Scoop and Chocolatey submission
