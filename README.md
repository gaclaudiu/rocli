# rocli

Command-line tools for Romanian public services. Unofficial: not affiliated with ANAF.

## Install

No .NET installation is needed. Both installers download the latest release, check its
SHA-256 and install it for your user only, without administrator rights.

**Windows** (x64, arm64), in PowerShell:

```powershell
irm https://raw.githubusercontent.com/gaclaudiu/rocli/main/scripts/install.ps1 | iex
```

**Linux** (x64, arm64, glibc based):

```sh
curl -fsSL https://raw.githubusercontent.com/gaclaudiu/rocli/main/scripts/install.sh | sh
```

Then run `rocli --version` in a new terminal. Run the same command again to update.
You can read [install.ps1](scripts/install.ps1) and [install.sh](scripts/install.sh) first,
or download the files yourself from [Releases](https://github.com/gaclaudiu/rocli/releases).
The executables are not code signed yet, so Windows may show a warning for a manual download.

Linux needs `curl`, `tzdata`, `ca-certificates` and OpenSSL. Alpine (musl) is not supported.

**Uninstall:** delete `%LOCALAPPDATA%\Programs\rocli` and remove it from your user PATH
(Windows), or delete `~/.local/bin/rocli` (Linux).

## verifirma

```
rocli verifirma 14399840
rocli verifirma RO14399840 --json
rocli verifirma --file suppliers.csv --out report.xlsx
```

`RO e-Factura register` (`efactura` in CSV, XLSX and JSON) says whether the company is listed in
ANAF's RO e-Factura register on the checked date; `no` does not say whether it issues e-invoices.

Start from the template, [examples/suppliers.csv](examples/suppliers.csv):

```sh
curl -fsSLO https://raw.githubusercontent.com/gaclaudiu/rocli/main/examples/suppliers.csv
```

In PowerShell, use `curl.exe` instead of `curl`.

The file needs a header row with a `cui` column, comma or semicolon separated.
Other columns are ignored and are not copied to the report.
`--date yyyy-MM-dd` checks the situation on a given day (default: today in Romania).
`--out` accepts `.csv`, `.json` and `.xlsx`, and replaces an existing report.

Exit codes: `0` all found, `1` some not found or invalid, `2` usage error, `3` ANAF failure.

ANAF allows one request per second, up to 100 companies each. rocli stays within that
for a single run; do not start several runs in parallel.

## curs

Official exchange rates of the National Bank of Romania (BNR), from the XML files BNR publishes.

```
rocli curs                        # all currencies, latest publication
rocli curs EUR USD
rocli curs EUR --date 2026-12-26  # that day, or the last publication before it
rocli curs EUR --json
```

The output states the publication date. For accounting or tax use, check which publication
date your rules require: a rate published on one day is normally the one applied the next.

Exit codes: `0` ok, `1` no rate for that currency or date, `2` usage error, `3` BNR failure.

## Build

Needs the .NET 10 SDK.

```
dotnet run --project src/Rocli -- verifirma 14399840
./scripts/verify.ps1     # Windows
bash scripts/verify.sh   # Linux
```

## Contributing
See [CONTRIBUTING.md](CONTRIBUTING.md).

## Releasing
See [docs/RELEASING.md](docs/RELEASING.md).

## License
[MIT](LICENSE)
