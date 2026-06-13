namespace ScientificCalculator.Mobile.Services;

// S22 Ultra(SM-S908N, 411×882 dp) baseline에서 역산한 dp 상수의 단일 보관소.
//
// 단계 1.5에서는 화면 baseline만 보관한다. 단계 2~6에서 MainPage.xaml의 정적 dp가
// ViewModel 바인딩으로 옮겨질 때마다 해당 dp 값을 여기로 옮기고, 옮긴 값이
// tests/ScientificCalculator.Mobile.Tests/Layout/BaselineSnapshot.json의 대응 항목과
// 일치하는지 자동 검증된다(S22UltraSizingTests, MainViewModelBaselineTests).
//
// 이 클래스의 목적은 "숫자를 두 번 적지 않게" 하는 것이다. ViewModel 속성은
// `S22UltraSizing.PortraitScientificRow0Dp * Scale.ScaleY` 형태로 한 번만 참조해서
// 작성하고, 원본 dp는 항상 이 파일에서만 정의한다.
public static class S22UltraSizing
{
    // 화면 baseline. S22UltraBaseline 상수의 별칭이지만 호출부에서 의미가 더 분명하다.
    public const double PortraitWidthDp = S22UltraBaseline.PortraitWidthDp;
    public const double PortraitHeightDp = S22UltraBaseline.PortraitHeightDp;
    public const double LandscapeWidthDp = S22UltraBaseline.LandscapeWidthDp;
    public const double LandscapeHeightDp = S22UltraBaseline.LandscapeHeightDp;

    public const double PortraitDisplayHeightDp = 212.0;
    public const double PortraitToolbarHeightDp = 48.0;
    public const double PortraitToolbarFontSizeDp = 16.0;
    public const double PortraitToolbarSetFontSizeDp = 15.0;
    // 가로 LCD 창 높이. 줄이면 LCD 창 하단이 위로 올라가 결과 글자 하단 ↔ LCD 하단 내부 여백이 좁아진다
    // (결과 폰트는 LcdFontScale 기반이라 높이와 독립 → 폰트는 유지되고 여백만 좁아짐). S22 가로 캡처로 튜닝.
    public const double LandscapeDisplayHeightDp = 108.0;
    public const double LandscapeGapDp = 0.0;

    // baseline-ratios.json (galaxy-s22-ultra-user-2026-05-25) representativeColumnGap/RowGap 측정값.
    // 다른 기종에서 KeypadGrid ColumnSpacing/RowSpacing이 고정값 (4/8)으로 박혀 있어
    // columnGapOverKeyWidth 비율이 baseline 0.04434를 못 맞췄음 — 2026-05-29 매트릭스 26건 FAIL.
    public const double PortraitKeypadColumnGapDp = 3.8;
    public const double PortraitKeypadRowGapDp = 3.8;
    // 2026-05-31 baseline redesign:
    // - A gap은 outer/inner shell 사이 inset과 같은 체감 폭이 되도록 inner padding을 줄인다.
    // - landscape C/column gap은 portrait와 같은 밀도에 가깝게 맞춰 버튼 사이가 과하게 벌어지지 않게 한다.
    public const double LandscapeKeypadColumnGapDp = 4.0;
    public const double LandscapeKeypadRowGapDp = 4.0;
    public const double LandscapeToolbarHeightDp = 36.0;
    public const double LandscapeToolbarFontSizeDp = 13.0;
    public const double LandscapeTopFunctionFontSizeDp = 17.0;
    public const double DisplayFrameStrokeThicknessDp = 8.0;
    public const double DisplayInnerStrokeThicknessDp = 1.5;
    public const double OuterShellStrokeThicknessDp = 1.0;
    public const double InnerShellStrokeThicknessDp = 3.0;
    // 외곽 셸 → LCD 사이 frame band를 만드는 padding(테두리류 inset). stroke처럼 ScaleUniform 등방 스케일한다
    // (고정 dp면 작은 기기에서 띠가 비례적으로 두꺼워 보임). 가로=세로 동일 폭. LCD 글래스 내부 padding은 제외.
    public const double OuterShellPaddingDp = 8.0;
    public const double InnerShellPaddingDp = 6.0;
    public const double PortraitLayoutAGapDp = 9.0;
    public const double LandscapeLayoutAGapDp = InnerShellPaddingDp;
    public const double DisplayFramePaddingDp = 8.0;
    public const double KeyBorderWidthDp = 1.2;
    public const double ActiveSecondModeBorderWidthDp = 1.4;
    public const double InactiveSecondModeBorderWidthDp = 2.2;
    public const double DividerThicknessDp = 1.0;
    public const double OuterShellCornerRadiusDp = 28.0;
    public const double InnerShellCornerRadiusDp = 24.0;
    public const double DisplayFrameCornerRadiusDp = 16.0;
    public const double DisplayGlassCornerRadiusDp = 8.0;
    public const double KeyCornerRadiusDp = 12.0;
    public const double OuterShadowOffsetYDp = 7.0;
    public const double OuterShadowRadiusDp = 11.0;
    public const double DisplayShadowOffsetYDp = 4.0;
    public const double DisplayShadowRadiusDp = 8.0;
    public const double KeyShadowOffsetYDp = 3.0;
    public const double KeyShadowRadiusDp = 3.0;
    public const double LcdExpressionFontSizeDp = 22.0;
    public const double LcdStatusFontSizeDp = 10.0;
    public const double LcdMiniHistoryFontSizeDp = 13.0;
    // 미니히스토리 3행 그리드의 한 행 높이(S22 baseline). 폰트가 LcdContentScale로 스케일되므로 행 높이도
    // 같은 배율로 스케일해야 큰/고밀도 화면(ScaleUniform>1)에서 폰트가 행을 넘쳐 하단이 잘리지 않는다.
    public const double LcdMiniHistoryRowHeightDp = 16.0;
    public const double PortraitLcdMiniHistoryAreaHeightDp = 58.0;
    public const double PortraitLcdExpressionRowHeightDp = 37.4;
    public const double PortraitLcdMiniHistoryOffsetYDp = -0.75;
    public const double PortraitDisplayGlassPaddingTopDp = 8.0;
    public const double LandscapeDisplayGlassPaddingTopDp = 4.0;
    public const double DisplayGlassPaddingBottomDp = 1.0;
    public const double LcdContentRowSpacingDp = 2.0;
    public const double S22NearScaleToleranceX = 0.03;
    public const double S22NearScaleToleranceY = 0.08;
    public const double PortraitLcdGlassVerticalCorrectionDp = 0.0;
    public const double PortraitLcdResultVerticalCorrectionDp = 0.0;
    public const double TabletPortraitLcdResultPaddingShiftDp = 0.0;
    public const double TabletPortraitLcdDividerTranslationYDp = -6.4;
    public const double LandscapeLcdGlassVerticalCorrectionDp = 0.0;
    public const double LandscapeLcdResultVerticalCorrectionDp = 0.0;
    public const double PortraitLcdResultTranslationYDp = 2.0;
    // 결과 숫자 우측 끝을 LCD 가로바(LcdDivider) 우측 끝(= LCD 콘텐츠 우측 경계)에 맞추기 위한
    // 글리프 우측 베어링 보정 비율. 결과 라벨 우측 패딩을 0으로 두면 결과 텍스트 박스 우측이 가로바
    // 우측 끝과 같아지지만, 7-seg 글리프의 우측 베어링만큼 ink가 안쪽에 찍힌다. 이를 메우기 위해
    // TranslationX = ResultGlyphRightBearingRatio * DisplayFontSize 만큼 우측으로 민다(렌더 이동).
    // 베어링은 폰트 크기에 비례하므로 세로/가로·모든 기종에 자동으로 스케일된다. 음수 마진은 Android
    // Grid 셀(Fill)에서 무시되므로 TranslationX를 쓴다. S22 420dpi 측정: 베어링 9px / 폰트 33dp(86.6px) ≈ 0.104.
    public const double ResultGlyphRightBearingRatio = 0.104;
    // 결과 ink 우측을 가로바 끝(= LCD 콘텐츠 우측 경계 = 라벨 클립 경계)에 정확히 붙이면 마지막 글자의
    // 우측 stroke가 경계에서 깎인다(세로는 ~1px 여유로 안전, 가로는 0px라 잘림). 양 방향 모두 경계보다
    // 이 dp만큼 안쪽에 두어 잘림을 막는다. 시각적으로는 여전히 가로바 끝에 정렬된 것으로 보인다.
    public const double ResultRightFlushSafetyDp = 1.0;
    // 우측 밀기(right-flush)를 적용하는 최소 밀도. 베어링 비율(0.104)은 S22 420dpi 캘리브레이션이라
    // 1dp=1px 단위인 mdpi급 렌더에서는 과소 추정되어 ink 우측이 클립 경계에 flush로 잘렸다
    // (2026-06-12 legacy_mdpi: 안전여백 +1px 실험도 여유 0px 불변 → 저밀도에서는 밀기 자체를 끈다.
    // 안 밀어도 베어링 ~2.6px만큼만 안쪽이라 시각상 가로바 끝 정렬 유지). 420dpi(2.625)는 영향 없음.
    public const double ResultRightFlushMinDensity = 1.5;
    // 저밀도 가로 전용 우측 인셋. legacy_mdpi 가로는 우측 밀기를 꺼도(translation 0) 글리프가 자연
    // 렌더에서 라벨 우측 경계에 flush로 닿아 잘렸다(2026-06-12 실측: 세로는 끄기만으로 여유 2px 확보,
    // 가로는 0px 불변 — 소형 폰트 힌팅에서 우측 베어링이 0으로 붕괴). 가로만 음수 TranslationX로
    // 2dp(=mdpi 2px) 안쪽으로 당긴다. 시각상 가로바 끝 정렬은 유지된다.
    public const double ResultRightFlushLowDensityLandscapeInsetDp = 2.0;
    // 결과 ink(폰트 상부 끝 ~ 콤마 맨아래)의 수직 중심을 (가로바 하단 + LCD 창 하단)/2 에 맞추기 위한 보정.
    // 결과 라벨을 VerticalOptions=Center로 두면 라벨이 셀 중앙에 오지만, 라인박스 상단 leading 때문에 실제 ink
    // 중심이 셀 중앙보다 약간 위에 있다. 그 차이만큼 아래로 민다(양수=아래). 잔차는 결과 폰트 크기에 비례하므로
    // TranslationY = (방향별 비율) × DisplayFontSize 로 둔다. 방향별로 기준 폰트가 달라(세로 33dp/가로 22.6dp)
    // 비율을 분리한다. S22 420dpi 측정: 세로/가로 모두 약 +2.7dp 필요 → 세로 2.7/33≈0.082, 가로 2.7/22.6≈0.119.
    // 폰트 비례라 tab_s9(가로 LCD 폰트 확대) 등 폰트가 큰 기종에서 보정이 자동으로 커진다.
    // 결과 라벨 상하 대칭 패딩(폰트 비례). 콤마 descender(꼬리)가 라벨 하단에서 잘리지 않게 여유를 주고,
    // 상하 동일값이라 VerticalOptions=Center 중앙 정렬이 비대칭 패딩으로 치우치지 않는다.
    // DSEG 글리프는 includeFontPadding=false 줄박스보다 아래로 내려가고, 콤마 꼬리는 실기기 baseline
    // 측정으로 숫자 하단보다 16px@33dp 아래까지(테이퍼 종료) 내려간다. 에뮬레이터 렌더는 AA/글로우
    // 프린지로 2~4px 더 굵게 잡혀, 0.13/0.20/0.27 모두 꼬리 끝이 라벨 하단에서 플랫 컷됐다.
    // 0.30에서 세로는 여유 2px로 해소됐지만 가로는 꼬리 끝 AA 행이 경계에 정확히 닿았다(시각상 완전,
    // 게이트상 접촉). 0.33이 가로 꼬리 끝에도 1px 이상 여유를 준다. 가로는 LcdLandscape VSM Padding
    // setter가 이 값을 0으로 덮어써 꼬리가 전멸했던 회귀가 있으므로 setter를 두지 않는다(code-behind 단독 소유).
    // 폰트 디센더 패치(2026-06-12, SegClassic RSC: hhea/typo/win descent 0 → 0.24em) 후에는 콤마 꼬리가
    // 라인박스 안에 포함되므로 패딩은 AA 여백만 담당한다. 0.33em 시절의 큰 패딩은 좁은 가로 셀에서
    // 라벨 압축(natural > cell)을 일으켜 일부 렌더 경로에서 패딩 박스 클립을 유발했다.
    public const double ResultVerticalPaddingRatio = 0.08;
    // 결과 ink 수직 중심을 [가로바 하단, 글래스 창 안쪽 하단] 중점에 맞추기 위한 보정
    // TranslationY = (방향별 ratio) × DisplayFontSize. 부호: 음수=위로.
    // 잔차의 주성분(라인박스 leading + 콤마 꼬리 길이)이 폰트 비례라 고정 dp가 아니라 폰트 비례로 둔다.
    // "고정 dp면 충분"이라는 이전 캘리브레이션은 잘린 ink(라벨 하단에서 일정 절단)가 만든 아티팩트였다 —
    // 잘림 해소 후 tab_s9 가로(폰트 ×1.25)에서 고정 dp는 8.8dp FAIL을 만들었다.
    // 폰트 디센더 패치(0→0.24em)로 라인박스가 아래로 자라 Center 기준 ink가 0.12em 위로 이동했다.
    // 패치 전 캘리브레이션(세로 -0.206 / 가로 -0.221)에 +0.12를 더한 추정 초기값이며,
    // S22 subset 캡처(vcenter gapTop/gapBottom)로 재캘리브레이션한다.
    public const double ResultInkCenterCorrectionRatioPortrait = -0.086;
    public const double ResultInkCenterCorrectionRatioLandscape = -0.101;
    // 참고(2026-06-11 실패 실험 기록): xperia_1v_long_21x9 가로는 동일 폰트(22.6dp)·밀도(420)·코드 경로에서도
    // 라인 상단 ~0.935em에서 글리프 디센더(콤마 꼬리·숫자 하단 세그먼트)를 플랫 컷한다(S22/pixel_8은 1.15em까지
    // 렌더). ① 명시 HeightRequest는 S22 숫자 절반 잘림, ② LineHeight 1.2 + shift 보상은 단일 행에서 측정 높이를
    // 바꾸지 않아 S22 ink만 1.5dp 하강시키고 xperia 클립도 못 풀었다. xperia는 AVD 렌더 경로 특이 케이스로
    // 백로그 분리(handoff 참조). 같은 두 경로를 반복하지 않는다.
    public const double LandscapeLcdResultTranslationYDp = 0.35;
    public const double LandscapeLcdTopWeight = 1.02;
    public const double LandscapeLcdResultWeight = 1.15;
    public const double TabletLandscapeLcdTopWeight = 1.15;
    public const double TabletLandscapeLcdResultWeight = 1.15;
    public const double TabletLandscapeLcdContentScaleMultiplier = 1.25;
    public const double TabletLandscapeLcdStatusScaleMultiplier = 1.0;
    public const double TabletLandscapeLcdResultFontScaleMultiplier = 1.25;
    public const double LcdToastFontSizeDp = 12.0;
    public const double KeyNumberFontSizeDp = 31.0;
    public const double KeyOperatorFontSizeDp = 31.0;
    public const double KeyActionFontSizeDp = 25.0;
    public const double PortraitScientificKeyFontSizeDp = 16.0;
    public const double PortraitScientificFactorialFontSizeDp = 17.0;
    public const double LandscapeKeyNumberFontSizeDp = 24.0;
    public const double LandscapeKeyFunctionFontSizeDp = 22.0;
    public const double LandscapeKeyActionFontSizeDp = 24.0;
    public const double LandscapeKeySmallFunctionFontSizeDp = 16.0;
    public const double LandscapeScientificKeyFontSizeDp = 15.0;
    public const double LandscapeEqualFontSizeDp = 32.0;
    public const double PortraitButtonFontHeightRatio = 0.62;

    // 단계 2~6에서 다음 형태의 상수가 추가된다 (예시이며, 아직 사용처 없음):
    //
    // public const double PortraitScientificDisplayHeightDp = 208.0;
    // public const double PortraitScientificToolbarHeightDp = 48.0;
    // public const double PortraitScientificMemoryRowHeightDp = 40.0;
    // public const double PortraitMinimumKeyHeightDp = 44.0;
    // public const double LcdResultMinimumPaddingDp = 8.0;
    //
    // 각 상수는 S22UltraSizingTests에서 BaselineSnapshot.json의 대응 setter/inline
    // 값과 일치하는지 자동 검증된다.
}
