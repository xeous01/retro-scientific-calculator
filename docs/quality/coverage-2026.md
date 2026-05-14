# Coverage 2026

Date: 2026-05-14
Command: `dotnet test ScientificCalculator.sln --no-restore --collect:"XPlat Code Coverage" --results-directory TestResults\coverage-branch-hardening-final`

## Summary

| Area | Result |
|---|---:|
| Total executed tests | 415 |
| Calculator.Core tests | 353 passing |
| ScientificCalculator.Mobile.Tests | 62 passing |
| Calculator.Core line coverage | 95.17% |
| Calculator.Core branch coverage | 89.63% |
| MainViewModel scenario tests | 12 |

## Notes

- `Calculator.Core` line coverage meets the M5 target of 90% or higher.
- `Calculator.Core` branch coverage now exceeds the aspirational 85% branch target after parser, function, token, and engine edge-case hardening.
- The current mobile test project links ViewModel source into the test assembly, so coverlet reports the referenced `Calculator.Core` package but does not produce a separate `ScientificCalculator.Mobile` package line-rate. MainViewModel behavior is covered by 12 scenario tests plus the existing command tests.
- Generated `TestResults` folders are not committed.

## Added In M5

- Property-style arithmetic round trips.
- 1000-expression parser fuzz test.
- Unit conversion round trips across at least 50 catalog pairs.
- History store, base converter, and calculator engine error-path tests.
- 12 MainViewModel user-flow scenarios.
- Branch hardening for supported function dispatch, parser token/error paths, engine key handling, and overflow recovery.
