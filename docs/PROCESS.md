# The rocli software factory

## The loop
1. **Task:** a maintainer writes an issue with acceptance criteria and labels it `ready`;
   the agent takes them in order (docs/QUEUE.md).
2. **Contract:** check outside facts against the official source before coding.
3. **Test first** for every bug: see it fail, then fix.
4. **Gates:** `scripts/verify.ps1`. CI runs the same script.
5. **Prove the gates:** for important rules, break the code on purpose and see a test fail.
6. **Review:** Claude reviews green fix PRs (docs/REVIEW.md), major issues are escalated, a maintainer merges.
7. **Refine:** anything that went wrong gets a row below and, if possible, an automated check.

## Refinement log
| Date | What happened | Change to the process |
| --- | --- | --- |
| 2026-12-29 | The spec relied on a third-party description of the API | Confirmed with ANAF's v9 instructions and one live call: no `cod`/`message` wrapper live |
| 2026-12-29 | The spec asked for MSTest, but the build sandbox cannot reach NuGet | Own small test runner; NuGet.config has no sources; gate 1 rejects package references |
| 2026-12-29 | Analyzers rejected the test style (CA1822) | Rule off for the test project only |
| 2026-12-29 | 25 green tests, yet `verifirma 1439 9840` looked up 14399840 | Failing test added, then fixed. Review the diff even when tests pass |
| 2026-12-29 | First CI run failed: the runner's newer .NET SDK added rule CA2026, unknown to the 10.0.116 used to build | Code fixed. A local pass is not proof: CI on the pull request is the gate |
| 2026-12-29 | The agent's session could not push a tag (HTTP 403) | Release can also start from a "Run workflow" button; the approval gate is unchanged |
| 2026-12-29 | First release run: the Windows smoke test called `unzip`, which the runner's Bash does not have. The local dry run had covered only the build job | Windows uses PowerShell to unpack and run. Treat an unrun workflow job as untested |

## Next improvements
- Decide whether to pin the SDK with global.json, so new analyzer rules arrive on purpose.
- Review how the issue queue went after its first few pull requests.
- Add a scheduled, maintainer-run contract check against ANAF, outside CI.
