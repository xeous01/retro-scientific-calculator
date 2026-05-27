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

    public const double PortraitDisplayHeightDp = 208.0;
    public const double PortraitToolbarHeightDp = 48.0;
    public const double PortraitToolbarFontSizeDp = 16.0;
    public const double PortraitToolbarSetFontSizeDp = 15.0;
    public const double LandscapeDisplayHeightDp = 120.0;
    public const double LandscapeToolbarHeightDp = 36.0;
    public const double LandscapeToolbarFontSizeDp = 13.0;
    public const double LandscapeTopFunctionFontSizeDp = 17.0;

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
