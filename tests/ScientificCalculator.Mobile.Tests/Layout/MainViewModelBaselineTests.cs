using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.Tests.Layout;

// MainViewModel이 노출하게 될 sizing 바인딩 속성(예: PortraitScientificRowDefinitions,
// PortraitDisplayHeightDp 등)을 S22 Ultra baseline 화면 크기에서 평가한 결과가
// BaselineSnapshot.json의 대응 항목과 한 글자라도 다르면 fail 한다.
//
// 단계 1.5에서는 ViewModel에 sizing 속성이 아직 없으므로, 인프라가 살아있다는
// 것만 검증하는 두 개의 sanity 테스트만 둔다 (Scale=Identity일 때 1.0, baseline
// MAUI viewport baseline 크기 호출 후에도 Scale.ScaleX/Y가 1.0 그대로).
//
// 단계 2~6에서 ViewModel에 sizing 속성이 한 줄 추가될 때마다 본 파일에 대응
// [Fact] 하나가 추가된다. 각 [Fact]는 다음 패턴이다:
//
//   1) MainViewModel 인스턴스를 만들고
//   2) vm.SetScreenSize(411, 811)로 S22 Ultra portrait MAUI viewport baseline에 맞추고
//   3) vm.<속성> 반환값이 BaselineSnapshot.json의 대응 setter/inline 값과 같음을 단언
//   4) vm.SetScreenSize(882, 388)로 landscape MAUI viewport baseline에 맞추고
//   5) landscape 전용 속성도 동일하게 단언
//
// 이 검증이 통과한다는 것 = "S22 Ultra에서 ViewModel이 baseline과 픽셀 동일한
// dp를 계산한다"는 의미. 다른 디바이스(scale ≠ 1.0)에서의 비율 검증은 단계 6의
// Analyze-AndroidDeviceMatrix.ps1에서 매트릭스 캡처로 확인한다.
public sealed class MainViewModelBaselineTests
{
    [Fact]
    public void ScaleStartsAtIdentityBeforeScreenSizeIsKnown()
    {
        var scale = ScaleContext.Identity;

        Assert.Equal(1.0, scale.ScaleX, 6);
        Assert.Equal(1.0, scale.ScaleY, 6);
        Assert.Equal(1.0, scale.ScaleUniform, 6);
        Assert.False(scale.IsLandscape);
    }

    [Fact]
    public void ScalePortraitBaselineYieldsUnitScale()
    {
        var scale = ScaleContext.FromScreen(
            S22UltraSizing.PortraitWidthDp,
            S22UltraBaseline.PortraitViewportHeightDp);

        Assert.Equal(1.0, scale.ScaleX, 6);
        Assert.Equal(1.0, scale.ScaleY, 6);
        Assert.Equal(1.0, scale.ScaleUniform, 6);
        Assert.False(scale.IsLandscape);
    }

    [Fact]
    public void ScaleLandscapeBaselineYieldsUnitScale()
    {
        var scale = ScaleContext.FromScreen(
            S22UltraSizing.LandscapeWidthDp,
            S22UltraBaseline.LandscapeViewportHeightDp);

        Assert.Equal(1.0, scale.ScaleX, 6);
        Assert.Equal(1.0, scale.ScaleY, 6);
        Assert.Equal(1.0, scale.ScaleUniform, 6);
        Assert.True(scale.IsLandscape);
    }

    // ──────────────────────────────────────────────────────────────────────
    // 단계 2~6에서 ViewModel에 sizing 속성이 추가될 때마다 아래 영역에
    // [Fact] PortraitScientificRowDefinitionsMatchesBaseline() 같은 테스트가
    // 한 줄 추가된다. 각 테스트는 BaselineSnapshot.json에서 기대값을 읽어와
    // MainViewModel.<속성>과 비교한다.
    // ──────────────────────────────────────────────────────────────────────
}
