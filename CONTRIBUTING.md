# Contributing to rocli

Thanks for helping. These rules apply to people and to AI agents alike.

## Before you start
- Open an issue for anything larger than a small fix, and agree on it first.
- One pull request does one thing.

## Set up
Install the .NET 10 SDK, fork the repository, clone your fork and create a branch.

```
./scripts/verify.ps1     # Windows
bash scripts/verify.sh   # Linux
```

## Code rules
- No package references. The project has no third-party dependencies.
- Each command is its own project, `src/Rocli.<Command>`. Commands never reference each other.
- Data goes to stdout, everything else to stderr. Use the codes in `ExitCodes`.
- A missing or unexpected field in a service response is a failure, never "no" or "not found".
- Warnings are errors, and formatting is checked.

## Tests
- Add a test with every change. For a bug, see it fail before fixing it.
- Never call ANAF or another live service from tests or CI.
- Use made-up company data in tests.

## Pull requests
- Fill in the pull request template and include the end of the verify output.
- Both checks, Windows and Ubuntu, must pass.
- A maintainer merges. Claude may give a first review of fixes, see [docs/REVIEW.md](docs/REVIEW.md).
- Changes to CI, scripts, release or package files always need the maintainer's review.

## Reporting problems
Open an issue with the command you ran, the output, `rocli --version` and your system.
Remove company data you do not want public.
**Security problems:** do not open a public issue. Use "Report a vulnerability" on the
repository's Security tab.

## License
Contributions are released under the [MIT license](LICENSE).
