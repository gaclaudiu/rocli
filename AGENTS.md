# Rules for agents working on rocli

Read this, then docs/PROCESS.md and the task you were given.

## Layout
- `src/Rocli` host: routing and wiring only
- `src/Rocli.Core` shared: arguments, exit codes, CSV, XLSX
- `src/Rocli.<Command>` one project per command; commands never reference each other
- `tests/Rocli.Tests` self-contained runner; mark tests with `[Test]`
- `tools/Rocli.Packaging` winget, Scoop and Chocolatey files

## Commands
- All gates: `./scripts/verify.ps1` (Windows) or `./scripts/verify.sh`
- Run: `dotnet run --project src/Rocli -- verifirma 14399840`
- Tests only: `dotnet run --project tests/Rocli.Tests`

## Hard rules
- No package references. NuGet.config has no sources on purpose.
- No live ANAF calls in tests or CI. Use the fakes, with made-up company data.
- A missing or unexpected field is a failure, never "no" or "not found".
- Data goes to stdout, everything else to stderr. Exit codes are in `ExitCodes`.
- Never write a command line or file value into YAML, XML or a script without validating it.
- Ask a maintainer before changing workflows, release settings or package manifests.
  Raising `<Version>` as docs/QUEUE.md describes is allowed.
- Never publish, tag, approve or merge a pull request. Merging is the maintainer's.
- Reviewing a pull request: follow docs/REVIEW.md.
- Picking up issues: follow docs/QUEUE.md.

## Done means
The gates pass, the acceptance criteria are ticked, and the pull request shows the output.
