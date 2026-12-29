# The rocli software factory

## The loop
1. **Task:** one issue with acceptance criteria (see docs/TASKS.md).
2. **Contract:** check outside facts against the official source before coding.
3. **Test first** for every bug: see it fail, then fix.
4. **Gates:** `scripts/verify.ps1`. CI runs the same script.
5. **Prove the gates:** for important rules, break the code on purpose and see a test fail.
6. **Review:** read the diff as a stranger would, then a maintainer merges.
7. **Refine:** anything that went wrong gets a row below and, if possible, an automated check.

## Refinement log
| Date | What happened | Change to the process |
| --- | --- | --- |
| 2026-12-29 | The spec relied on a third-party description of the API | Confirmed with ANAF's v9 instructions and one live call: no `cod`/`message` wrapper live |
| 2026-12-29 | The spec asked for MSTest, but the build sandbox cannot reach NuGet | Own small test runner; NuGet.config has no sources; gate 1 rejects package references |
| 2026-12-29 | Analyzers rejected the test style (CA1822) | Rule off for the test project only |
| 2026-12-29 | 25 green tests, yet `verifirma 1439 9840` looked up 14399840 | Failing test added, then fixed. Review the diff even when tests pass |

## Next improvements
- Run verify.ps1 and a release dry run on Windows (not yet done).
- Make the label-triggered agent workflow, only after several good manual rounds.
- Add a scheduled, maintainer-run contract check against ANAF, outside CI.
