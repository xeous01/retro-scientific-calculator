# 2026-06-03 가로 LCD 하단 여유 및 매트릭스 시간 검증 요약

## 결론

- 대표 타깃 `device-pixel-7a-compact-sci-134634-current.png` 계열의 가로 SCI 하단 pad0 문제는 현재 코드 수정 후 `pixel_7a_compact` 가로 Basic/SCI 모두 `lcd=PASS`, LCD 패딩 4dp까지 개선됐다.
- 적용 방식은 `LcdLandscape`에서 `DisplayGlass Padding=10,4,10,1`로 내부 glass 여백만 재분배하는 것이다. 폰트 크기, `TranslationY`, `LandscapeDisplayHeight`, `LcdContent RowDefinitions`는 변경하지 않았다.
- 전체 매트릭스 시간 검증은 완료하지 못했다. `pixel_8_standard` boot/connect 단계가 반복 실패했고, 전체 매트릭스가 timeout으로 중단됐다. 이 문제는 앱 UI 회귀가 아니라 AVD boot/ADB 연결 병목으로 분리한다.

## UI 수정 내역

| 파일 | 변경 |
|---|---|
| `src/ScientificCalculator.Mobile/MainPage.xaml` | `LcdLandscape`에서 `DisplayGlass Padding=10,4,10,1` 적용. `LcdResultLabel` 폰트/상하 이동/visible LCD 높이는 그대로 유지 |
| `tests/ScientificCalculator.Mobile.Tests/Views/MainPageXamlTests.cs` | 가로 LCD padding 정책과 폰트/TranslationY 비변경 가드 추가 |

## 대표 타깃 검증

| 실행 | 결과 |
|---|---|
| `pixel_7a_compact` subset, `DisplayGlass Padding=10,4,10,1` | `pixel_7a_compact` 가로 Basic/SCI `lcd=PASS`, LCD 패딩 4dp |
| `DisplayGlass Padding=10,0,10,0` 실험 | `pad=0 FAIL`로 회귀하여 폐기 |
| `MinimumHeightRequest=36` 실험 | Android bounds에 영향 없음, `pad=0 FAIL` 유지로 폐기 |
| `RowDefinitions=*,1,1.15*,8` + `Grid.RowSpan=2` 실험 | pad는 1dp로 약간 개선됐지만 `lcdResultTopOverLcdHeight` FAIL을 만들어 폐기 |

## 시간 검증 결과

| 항목 | 관찰 |
|---|---|
| `pixel_7a_compact` 정상 subset | 약 4.0~4.2분, `dumpCalls=13`, 캡처 구간은 정상 |
| `pixel_8_standard` subset | `emulator DeviceMatrix_pixel_8_standard did not connect within 5 minutes`, 총 670.1초, `timing_warn_10min` |
| 전체 매트릭스 1차 | 2시간 제한 timeout. `DeviceMatrix_pixel_8_standard` boot/connect 단계에서 장시간 정지 |
| `pixel_8_standard` 제외 매트릭스 | 90분 제한 timeout. timeout 후 `DeviceMatrix_zfold7_outer_narrow`와 stray `DeviceMatrix_pixel_7a_compact` headless 프로세스가 남아 정리 필요 |

## 스크립트/룰 개선

- `Capture-AndroidDeviceMatrix.ps1`에 단계별 timing을 추가했다: `boot`, `adbOnline`, `sysBootCompleted`, `surfaceFlingerReady`, `install`, `launch`, `capture_*`, `meta_*`, `kill`.
- `adb emu avd name` 호출이 무기한 대기하지 않도록 `Invoke-ProcessLinesWithTimeout` helper를 추가했다.
- launch 실패 시 `device-<slug>-launch-failure-logcat.txt`를 저장한다.
- seed 입력은 한 번의 uidump에서 digit/clear 버튼 좌표를 캐시해 반복 dump를 줄였다.
- `docs/agents/emulator-loop.md`와 Codex/Claude `android-emulator-fast-loop` 스킬에 매트릭스 시간 SLA를 추가했다.

## 남은 리스크

- `pixel_8_standard` AVD는 현재 boot/connect가 불안정하다. `Create-AndroidDeviceMatrix.ps1` 또는 `Patch-AvdConfigs.ps1`로 재생성/복구 후 재검증해야 한다.
- 전체 15종 최종 매트릭스는 이번 세션에서 완료하지 못했다. 현재 evidence 폴더에는 여러 subset/중간 PNG가 섞여 있으므로 최종 릴리스 판정에는 사용하면 안 된다.
- `pixel_7a_compact` 대표 문제는 PASS로 개선됐지만, S22/S24/Xperia/Budget/Flagship 가로 LCD pad는 최신 완주 매트릭스로 다시 확인해야 한다.

## 실행 검증

- `dotnet test tests\ScientificCalculator.Mobile.Tests\ScientificCalculator.Mobile.Tests.csproj --filter "MainPageXamlTests|AgentLoopScriptTests"`: 34 PASS
- `Capture-AndroidDeviceMatrix.ps1` PowerShell parser: PASS
- Debug x64 embedded APK publish: PASS, 기존 `App.xaml` XamlC compiled binding 경고만 발생
