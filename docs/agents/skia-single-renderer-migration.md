# Skia 단일 렌더러 전환 계획

## 목표

계산기 본체를 MAUI native controls(`Border`, `Button`, `Entry`, `Label`)가 아니라 SkiaSharp 단일 renderer가 그리게 한다.

같은 renderer가 두 경로를 모두 담당한다.

- Android 실제 화면: `SKCanvasView`에 renderer가 그림
- 에뮬레이터 전 PNG: 같은 renderer가 offscreen `SKBitmap`에 그림

이렇게 해야 코드상 PNG와 Android 화면의 레이아웃/픽셀 차이가 native handler 차이 때문에 벌어지지 않는다.

## 현재 실패한 방식

Windows MAUI/WinUI preview는 Android 캡처와 맞지 않는다.

- `Entry`, `Label`, `Button` measure/arrange가 Android handler와 다르다.
- font line-height, fallback, cursor/focus, shadow/border가 다르게 렌더된다.
- crop이 Android uidump bounds가 아니라 이미지 픽셀 추정이라 상단 검은 배경/antialias가 섞인다.

따라서 `device-*-preview-scale.png`는 비교 증거로 쓰지 않는다.

## 새 구조

### 1. Renderer Core

신규 shared renderer는 순수 C# + SkiaSharp로 만든다.

예상 파일:

- `src/ScientificCalculator.Mobile/Rendering/CalculatorRenderState.cs`
- `src/ScientificCalculator.Mobile/Rendering/CalculatorLayoutFrame.cs`
- `src/ScientificCalculator.Mobile/Rendering/CalculatorSkiaRenderer.cs`
- `src/ScientificCalculator.Mobile/Rendering/CalculatorHitTestMap.cs`

Renderer 입력:

- viewport width/height dp
- `MainViewModel`의 mode/display/expression/scale 값
- 현재 theme 색상
- seed display 값

Renderer 출력:

- calculator frame bounds
- LCD frame/glass/divider/result bounds
- button bounds
- hit-test map
- offscreen PNG

### 2. Android 화면 전환

`MainPage.xaml`의 계산기 본체 영역을 `SKCanvasView`로 교체한다.

남길 수 있는 것:

- page shell/navigation
- overlay/history/settings/tool pages
- accessibility helper layer

제거/대체 대상:

- 계산기 본체의 `Border`/`Button`/`Entry`/`Label` native layout
- native button shadows/borders
- native LCD entry/result label rendering

입력은 `SKCanvasView.Touch`에서 `CalculatorHitTestMap` 좌표로 key를 찾아 `MainViewModel.PressKeyCommand` 등을 호출한다.

### 3. Offscreen PNG

`scripts/agent-loop/Render-SkiaCalculatorPreview.ps1`가 `tools/SkiaCalculatorPreview` 콘솔 도구를 통해 renderer를 호출한다.

파일명 규칙:

- 코드 preview: `device-<slug>-<mode>-<orientation>-<HHmmss>-preview-scale.png`
- Android emulator scale: `device-<slug>-<mode>-<orientation>-<HHmmss>-baseline-scale.png`

Windows MAUI native preview는 폐기 상태를 유지한다. `Render-MauiLayoutPreview.ps1`는 직접 WinUI 캡처를 만들지 않고 Skia preview 스크립트로 위임한다.

현재 `CalculatorSkiaRenderer`는 구조용 1차 renderer일 뿐 기존 Android 화면과 같은 디자인/폰트/버튼 배열을 재현하지 못한다. 따라서 `Render-SkiaCalculatorPreview.ps1`는 기본 실행에서 preview 생성을 중단한다. 비교용 PNG를 만들려면 먼저 Android 실제 화면이 `SKCanvasView`에서 같은 `CalculatorSkiaRenderer`를 호출하도록 전환한 뒤, renderer parity를 확인하고 가드를 해제해야 한다.

현재 1단계 구현 파일:

- `src/ScientificCalculator.Mobile/Rendering/CalculatorRenderState.cs`
- `src/ScientificCalculator.Mobile/Rendering/CalculatorSkiaRenderer.cs`
- `tools/SkiaCalculatorPreview/SkiaCalculatorPreview.csproj`
- `scripts/agent-loop/Render-SkiaCalculatorPreview.ps1`

전체 preview 생성 명령:

```powershell
pwsh -NoProfile -File .\scripts\agent-loop\Render-SkiaCalculatorPreview.ps1 -EvidenceDir docs\quality\ui-evidence\2026-06-07
```

주의: Android 실제 화면이 아직 `SKCanvasView`로 교체되기 전에는 preview PNG를 생성하지 않는다. 거의 확정 단계는 Android 화면도 `CalculatorSkiaRenderer`를 호출하게 된 뒤부터다.

## Regression And Tradeoff Risks

- 입력 회귀: native `Button.Command`가 사라지고 touch hit-test가 담당하므로 잘못된 버튼이 눌릴 수 있다.
- 접근성 회귀: native button/entry semantic tree가 사라진다. 보조 invisible accessibility elements 또는 별도 semantic layer가 필요하다.
- 편집 회귀: `ExpressionEntry` native cursor/selection/copy-paste를 Skia로 직접 그리면 기존 텍스트 편집 UX가 사라질 수 있다.
- 히스토리/메모/설정 버튼 회귀: 화면은 그려져도 기존 navigation command 연결이 누락될 수 있다.
- 시각 회귀: Skia에서 native MAUI와 같은 shadow/radius/font를 직접 재현해야 한다.
- 성능 회귀: 모든 화면을 canvas로 그리면 invalidate 빈도와 텍스트 측정 비용이 중요해진다.
- Android 최종 검증 필요: 같은 Skia renderer라도 Android GPU/font rasterization 차이는 남으므로 최종 baseline은 emulator/device 캡처로 확인한다.

## Verification Matrix

| 항목 | 검증 방법 | 통과 기준 |
|---|---|---|
| renderer/offscreen 일치 | 같은 state를 `SKCanvasView`와 offscreen PNG로 렌더 | bounds와 PNG size 일치 |
| hit-test | renderer가 낸 button bounds에서 중심점 tap 테스트 | 모든 버튼이 기대 command로 매핑 |
| S22 보호 | S22 4슬롯 preview PNG와 emulator baseline-scale 비교 | 구조 좌표 오차 최소화, Android subset `FAIL 0` 유지 |
| mode 전환 | Basic/SCI, portrait/landscape 전환 | 버튼 배열/row span 정상 |
| accessibility | TalkBack/semantics 점검 또는 semantic tests | 주요 버튼 이름 제공 |
| final Android | `Capture-AndroidDeviceMatrix.ps1 -Slugs galaxy_s22_ultra_user` | S22 보호 기준 악화 없음 |

## 구현 순서

1. SkiaSharp 패키지와 `UseSkiaSharp()` 초기화. 완료.
2. native control을 아직 건드리지 않고 renderer core + offscreen PNG 기반을 만든다. 1차 구조는 만들었지만 비교용 preview는 부적격이라 기본 생성 금지.
3. renderer PNG와 기존 emulator baseline-scale의 S22 4슬롯을 비교해 좌표/비율을 맞춘다.
4. Android 화면의 계산기 본체만 `SKCanvasView`로 교체한다.
5. hit-test와 commands를 연결한다.
6. accessibility layer를 추가한다.
7. S22 subset → 대표 기종 subset → 전체 matrix 순으로 검증한다.
