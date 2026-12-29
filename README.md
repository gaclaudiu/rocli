# rocli

Command-line tools for Romanian public services. Unofficial: not affiliated with ANAF.

## verifirma

```
rocli verifirma 14399840
rocli verifirma RO14399840 --json
rocli verifirma --file suppliers.csv --out report.xlsx
```

`suppliers.csv` needs a header row with a `cui` column, comma or semicolon separated.
`--date yyyy-MM-dd` checks the situation on a given day (default: today in Romania).
`--out` accepts `.csv`, `.json` and `.xlsx`, and replaces an existing report.

Exit codes: `0` all found, `1` some not found or invalid, `2` usage error, `3` ANAF failure.

ANAF allows one request per second, up to 100 companies each. rocli stays within that
for a single run; do not start several runs in parallel.

## Install

Download from the GitHub release. No .NET installation is needed.

- **Windows** (x64, arm64): unzip and run `rocli.exe`.
- **Linux** (x64, arm64, glibc based): `tar -xzf rocli-*.tar.gz`, then `./rocli`.
  Needs `tzdata`, `ca-certificates` and OpenSSL, which most distributions include.
  Alpine (musl) is not supported.

## Build

Needs the .NET 10 SDK.

```
dotnet run --project src/Rocli -- verifirma 14399840
./scripts/verify.ps1     # Windows
bash scripts/verify.sh   # Linux
```

## Releasing
See docs/RELEASING.md.
