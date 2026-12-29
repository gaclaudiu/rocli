# Test evidence

Clean copy, `./scripts/verify.sh`, 2026-12-29, Ubuntu 24.04, .NET SDK 10.0.116.

```
== 1/4 no package dependencies
== 2/4 build (warnings are errors)
  Rocli.Core -> src/Rocli.Core/bin/Debug/net10.0/Rocli.Core.dll
  Rocli.Packaging -> tools/Rocli.Packaging/bin/Debug/net10.0/Rocli.Packaging.dll
  Rocli.Verifirma -> src/Rocli.Verifirma/bin/Debug/net10.0/Rocli.Verifirma.dll
  Rocli -> src/Rocli/bin/Debug/net10.0/rocli.dll
  Rocli.Tests -> tests/Rocli.Tests/bin/Debug/net10.0/Rocli.Tests.dll
Build succeeded.
    0 Warning(s)
    0 Error(s)
== 3/4 format
== 4/4 tests
PASS ClientTests.DoesNotRetryBadRequest
PASS ClientTests.GivesUpAfterThreeRetries
PASS ClientTests.NotFoundStatusWithBodyMeansNotFound
PASS ClientTests.RetriesServerErrorsThenSucceeds
PASS ClientTests.RetriesTimeoutsAndNetworkErrors
PASS ClientTests.SendsTheDocumentedRequestAndReadsTheAnswer
PASS ClientTests.UnexpectedShapesAreFailuresNotAnswers
PASS ClientTests.WaitsBetweenRequests
PASS CommandTests.BadCommandLinesExitTwoWithoutAnyRequest
PASS CommandTests.BulkOf250MakesThreeRequestsAndKeepsOrder
PASS CommandTests.DefaultDateIsTodayInBucharest
PASS CommandTests.DuplicatesAreAskedOnceButEveryRowIsReported
PASS CommandTests.FailedChunkIsMarkedFailedNotMissing
PASS CommandTests.HelpAndVersion
PASS CommandTests.JsonOutputParses
PASS CommandTests.NotFoundAndFailureDiffer
PASS CommandTests.SingleLookupPrintsATable
PASS CommandTests.TwoNumbersAreNeverGluedIntoOneCui
PASS CommandTests.XlsxHasHeaderDatesAndNoFormulas
PASS CsvTests.EscapesDelimitersAndFormulas
PASS CsvTests.ReadsQuotesSemicolonsBomAndBlankLines
PASS CsvTests.UnclosedQuoteIsAnError
PASS CuiTests.AcceptsPrefixSpacesAndAnyCase
PASS CuiTests.RejectsBadInput
PASS PackagingTests.CreatesFilesForAllThreeManagers
PASS PackagingTests.RejectsValuesThatCouldInjectText
26 tests, 26 passed, 0 failed
ALL GATES PASSED
```

## Planted defects (each made tests fail)
| Change made on purpose | Result of 26 tests |
| --- | --- |
| Wrong check-digit weights | 8 failed |
| Request gap cut to 100 ms | 1 failed |
| Batch size raised to 500 | 2 failed |
| Spreadsheet formula guard removed | 2 failed |

## End to end (real binary, local fake ANAF)
- 234-row file: 232 found, 1 not found, 1 invalid; exit code 1.
- 3 requests of 100, 100 and 32 CUIs at +0.00s, +1.13s, +2.24s.
- The XLSX opened with openpyxl: 234 data rows, 13 columns, real date cells.
- ANAF unreachable: 4 attempts, exit code 3.

## Not tested
Windows, the PowerShell script, both GitHub workflows, self-contained publish,
Excel itself, the three package managers, and the built binary against live ANAF.
(One manual call from a browser confirmed the live response shape.)
