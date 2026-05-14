# Coverage 2026

Date: 2026-05-14 (re-measured during M6.4)
Command: `dotnet test ScientificCalculator.sln --collect:"XPlat Code Coverage" --results-directory TestResults`
Reporter: `dotnet-reportgenerator-globaltool` v5.5.10

## Summary

| Area | Result |
|---|---:|
| Total executed tests | **421** after M7 lifecycle/color hardening |
| Calculator.Core tests | 353 passing |
| ScientificCalculator.Mobile.Tests | 68 passing |
| Calculator.Core line coverage | **95.5%** (1207 / 1263) |
| Calculator.Core branch coverage | **89.6%** (545 / 608) |
| Calculator.Core method coverage | **98.7%** (162 / 164) |
| MainViewModel scenario tests | 12 |

## Per-class breakdown (Calculator.Core)

| Class | Line coverage |
|---|---:|
| CalculatorResult, GraphFunction/Sample/Series, HistoryEntry, HistoryStore, LinearRegression(+Result), MemoryStore, ResultLockedInputPolicy, ScreenPoint, SmartParenthesisPolicy, StandardHistoryEntry, StatisticsEngine(+Result), UnitDefinition | 100% |
| UnitConverter | 99.3% |
| ExpressionEvaluator | 98.9% |
| HighPrecisionTrig | 98.9% |
| GraphViewport | 94.4% |
| GraphSeriesGenerator | 93.5% |
| StandardCalculatorEngine | 90.7% |
| BaseConverter | 86.9% |
| ExpandedScientificFunctions | 86.6% |
| HistoryPreviewFormatter | 83.7% |
| CalculatorEngine | 82.3% |
| HistoryPanelState | 74.2% |
| CalculatorParseException | 0% (thin record, no branches) |

## Targets vs result

| Target | Status |
|---|---|
| `Calculator.Core` line coverage ≥ 90% | ✅ 95.5% |
| `Calculator.Core` branch coverage ≥ 85% | ✅ 89.6% |
| Scenario tests ≥ 12 | ✅ 12 |
| 100+ tests total | ✅ 421 |

## Mobile-side coverage (proxy signal)

The Mobile test project links production ViewModel/Service source files via
`<Compile Include>` rather than referencing the MAUI assembly, so coverlet
reports them inside the test DLL and not under a separate
`ScientificCalculator.Mobile` package line-rate. Test counts are the proxy
measure of breadth:

| Test class | Tests |
|---|---:|
| `MainViewModelTests` | 15 |
| `MainViewModelScenarioTests` | 12 |
| `ToolViewModelTests` (Settings / Units / Stats / Graph) | 33 |
| `GraphViewModelThemeTests` (added in M6.1, extended in M7) | 4 |
| `JsonHistoryRepositoryRaceTests` (added in M6.2) | 2 |
| `DisplayFormatterSanityTests` | 1 |
| `CalculatorEngineFactorySanityTests` | 1 |
| **Total** | **68** |

## Changes since the M5 baseline

- M6.1: `GraphViewModelThemeTests` (3) — theme color propagation, fallback, dispose.
- M6.2: `JsonHistoryRepositoryRaceTests` (2) — 50-task concurrent save and ClearAsync cancellation.
- M7: one additional `GraphViewModelThemeTests` case verifies idempotent dispose.
- Re-run on the M6 branch (`feat/m6.4-verification-reports`) lifted Core line coverage from 95.17% → 95.5%.

## Repro

```powershell
Remove-Item -Recurse -Force TestResults, coverage-report 2>$null
dotnet test --collect:"XPlat Code Coverage" --results-directory TestResults
reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" `
  -targetdir:coverage-report -reporttypes:"TextSummary;Html"
type coverage-report\Summary.txt
```
