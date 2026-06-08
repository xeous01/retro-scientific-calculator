# Canvas / Skia 전환 폐기 룰

## 현재 결정

계산기 본체를 `SKCanvasView`/SkiaSharp 단일 renderer로 전환하지 않는다.

사용자가 2026-06-08에 명시적으로 "Canvas 전환은 안 할 것"이라고 확정했다. 따라서 Codex/Claude는 계산기 본체 UI를 다시 Canvas/Skia 전환 방향으로 제안하거나 진행하지 않는다.

## 보호할 현재 방향

- 실제 Android 화면은 MAUI native XAML controls(`Border`, `Button`, `Entry`, `Label`) 경로를 유지한다.
- 계산기 본체용 `CalculatorCanvas`/`CalculatorCanvasView` surface를 XAML에 두지 않는다.
- 과거처럼 `IsVisible="False"`로 숨겨 둔 Canvas surface도 새 작업의 기본 상태가 아니다. 현재 보호 상태는 Canvas surface 자체가 없는 native XAML 화면이다.
- S22 current 보호와 타기종 보정은 native XAML 경로에서 진행한다.
- 에뮬레이터 전 "완전 동일 PNG preview"를 만들기 위해 Canvas/Skia 전환을 재개하지 않는다. 현재 구조에서 정확 픽셀 증거는 Android emulator/device 캡처로 얻는다.

## 금지 사항

- `MainPage.xaml` 계산기 본체를 `SKCanvasView`로 교체하지 않는다.
- `CalculatorCanvas`를 다시 추가하거나 `IsVisible`을 mode 기반으로 되돌리지 않는다.
- `CalculatorContent.Opacity=0`으로 native visual을 숨기는 실험을 반복하지 않는다.
- `CalculatorSkiaRenderer` parity 맞추기, hit-test map 확장, SCI/landscape Canvas 전환을 다음 단계로 잡지 않는다.
- `Render-SkiaCalculatorPreview.ps1` 결과를 baseline 비교 증거나 "에뮬레이터 전 거의 확정" 증거로 사용하지 않는다.
- 새 evidence에 `-canvas` 접미사를 붙이지 않는다. 단, 과거 산출물이나 실제 `SKCanvasView`가 화면을 그린 역사적 캡처를 설명할 때만 `canvas` 용어를 쓴다.

## 남겨도 되는 것

과거 실험 코드나 파일이 워킹 트리에 남아 있어도, 별도 정리 요청이 없으면 대규모 삭제/리팩터링으로 이어가지 않는다. 다만 새 작업의 방향은 native XAML 유지다.

허용되는 작업:

- native XAML 레이아웃/색/폰트/간격 보정
- `Verify-LayoutSpec.ps1`, `Measure-LayoutOracle.ps1`, `Capture-S22Fast.ps1`, `Capture-AndroidDeviceMatrix.ps1` 기반 검증
- 이전 canvas 실험이 파일명/분석/테스트를 오염시키는 경우, 그 오염을 제거하는 최소 수정

## Verification Matrix

| 보호 항목 | 검증 방법 | 통과 기준 |
|---|---|---|
| Canvas surface 부재 유지 | XAML/test에서 `Calculator_Canvas`가 없는지 확인 | 실제 캡처 파일명에 `-canvas`가 붙지 않음 |
| native XAML 경로 유지 | S22 subset 또는 `Capture-S22Fast.ps1` 캡처 | Basic/SCI portrait/landscape가 native 파일명으로 저장 |
| preview 오해 방지 | 리포트/메모리/hand-off 확인 | Skia preview를 비교 증거로 말하지 않음 |
| S22 보호 | S22 current subset | 기존 보호 상태보다 악화 없음 |

## 과거 실험 정리

이 문서는 이전의 "Skia 단일 렌더러 전환 계획"을 대체한다.

과거 실험에서 확인된 결론:

- Windows MAUI/WinUI preview는 Android 캡처와 맞지 않아 비교 증거로 폐기됐다.
- `CalculatorSkiaRenderer`/`SKCanvasView` 실험은 S22 baseline과 픽셀 parity가 확인되지 않았다.
- canvas-scale과 locked baseline calconly는 동일하지 않았다.
- 따라서 앞으로의 기본 검증 경로는 에뮬레이터/device 캡처이며, 빠른 반복은 S22 warm loop를 사용한다.
