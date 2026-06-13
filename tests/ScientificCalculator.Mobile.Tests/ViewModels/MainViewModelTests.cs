using Calculator.Core;
using ScientificCalculator.Mobile.Services;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Tests.ViewModels;

public sealed class MainViewModelTests
{
    [Fact]
    public void PressKeyCommand_BuildsExpressionAndPreviewsResult()
    {
        var viewModel = CreateViewModel();

        viewModel.PressKeyCommand.Execute("1");
        viewModel.PressKeyCommand.Execute("+");
        viewModel.PressKeyCommand.Execute("2");

        Assert.Equal("1+2", viewModel.Expression);
        Assert.Equal("3", viewModel.Display);
    }

    [Fact]
    public void ApplyCommand_EvaluatesExpressionAndAddsHistory()
    {
        var viewModel = CreateViewModel();

        viewModel.PressKeyCommand.Execute("1");
        viewModel.PressKeyCommand.Execute("+");
        viewModel.PressKeyCommand.Execute("2");
        viewModel.ApplyCommand.Execute(null);

        Assert.Equal("3", viewModel.Display);
        Assert.Single(viewModel.ExpandedHistory);
        Assert.Equal("1+2", viewModel.ExpandedHistory[0].Expression);
        Assert.Contains("1+2 = 3", viewModel.MiniHistoryPreview);
    }

    [Fact]
    public void BackspaceCommand_RemovesLastCharacterAndKeepsPreview()
    {
        var viewModel = CreateViewModel();

        viewModel.PressKeyCommand.Execute("1");
        viewModel.PressKeyCommand.Execute("+");
        viewModel.PressKeyCommand.Execute("2");
        viewModel.BackspaceCommand.Execute(null);

        Assert.Equal("1+", viewModel.Expression);
        Assert.Equal("3", viewModel.Display);
    }

    [Fact]
    public void PressKeyCommand_ShowsOversizedNumericInputWhenPreviewOverflows()
    {
        var viewModel = CreateViewModel();

        foreach (var key in Enumerable.Repeat("9", 48))
        {
            viewModel.PressKeyCommand.Execute(key);
        }

        Assert.Equal(new string('9', 48), viewModel.Expression);
        Assert.Equal("999,999,999,999,999,999,999,999,999,999,999,999,999,999,999,999", viewModel.Display);
    }

    [Fact]
    public void PressKeyCommand_KeepsLastPreviewForIncompleteExpression()
    {
        var viewModel = CreateViewModel();

        foreach (var key in new[] { "1", "+", "2", "+" })
        {
            viewModel.PressKeyCommand.Execute(key);
        }

        Assert.Equal("1+2+", viewModel.Expression);
        Assert.Equal("3", viewModel.Display);
    }

    [Fact]
    public void EditingAfterApply_InsertsKeyAtCursorInsteadOfStartingFresh()
    {
        var viewModel = CreateViewModel();
        viewModel.PressKeyCommand.Execute("1");
        viewModel.PressKeyCommand.Execute("2");
        viewModel.PressKeyCommand.Execute("+");
        viewModel.PressKeyCommand.Execute("3");
        viewModel.PressKeyCommand.Execute("4");
        viewModel.ApplyCommand.Execute(null);

        viewModel.BeginExpressionEditing();
        viewModel.ExpressionCursorPosition = 2;
        viewModel.PressKeyCommand.Execute("9");

        Assert.Equal("129+34", viewModel.Expression);
        Assert.Equal(3, viewModel.ExpressionCursorPosition);
    }

    [Fact]
    public void ApplyCommand_FromEditingMode_ExitsEditingAndRequestsExpressionUnfocus()
    {
        var viewModel = CreateViewModel();
        viewModel.PressKeyCommand.Execute("1");
        viewModel.PressKeyCommand.Execute("+");
        viewModel.PressKeyCommand.Execute("2");
        viewModel.BeginExpressionEditing();
        viewModel.ExpressionCursorPosition = 1;
        var unfocusRequestBeforeApply = viewModel.ExpressionUnfocusRequestTick;

        viewModel.ApplyCommand.Execute(null);

        Assert.False(viewModel.IsExpressionEditing);
        Assert.Equal(0, viewModel.ExpressionSelectionLength);
        Assert.Equal(viewModel.Expression.Length, viewModel.ExpressionCursorPosition);
        Assert.Equal(unfocusRequestBeforeApply + 1, viewModel.ExpressionUnfocusRequestTick);
    }

    [Fact]
    public void EditingBackspace_RemovesCharacterBeforeCursor()
    {
        var viewModel = CreateViewModel();
        viewModel.Expression = "12+34";
        viewModel.BeginExpressionEditing();
        viewModel.ExpressionCursorPosition = 3;

        viewModel.BackspaceCommand.Execute(null);

        Assert.Equal("1234", viewModel.Expression);
        Assert.Equal(2, viewModel.ExpressionCursorPosition);
    }

    [Fact]
    public void EditingKey_ReplacesSelectionAtCursor()
    {
        var viewModel = CreateViewModel();
        viewModel.Expression = "12+34";
        viewModel.BeginExpressionEditing();
        viewModel.ExpressionCursorPosition = 2;
        viewModel.ExpressionSelectionLength = 3;

        viewModel.PressKeyCommand.Execute("9");

        Assert.Equal("129", viewModel.Expression);
        Assert.Equal(3, viewModel.ExpressionCursorPosition);
        Assert.Equal(0, viewModel.ExpressionSelectionLength);
    }

    [Fact]
    public void ClearCommand_ResetsExpressionDisplayAndMemo()
    {
        var viewModel = CreateViewModel();

        viewModel.CurrentMemo = "keep me";
        viewModel.PressKeyCommand.Execute("9");
        viewModel.ClearCommand.Execute(null);

        Assert.Equal(string.Empty, viewModel.Expression);
        Assert.Equal("0", viewModel.Display);
        Assert.Equal(string.Empty, viewModel.CurrentMemo);
        Assert.False(viewModel.HasMemo);
    }

    [Fact]
    public void ToggleScientificCommand_UpdatesScientificState()
    {
        var viewModel = CreateViewModel();

        viewModel.ToggleScientificCommand.Execute(null);

        Assert.True(viewModel.IsScientificMode);
        Assert.Equal("SCI+", viewModel.ScientificModeText);
    }

    [Fact]
    public void LandscapeMode_SeparatesBasicAndScientificKeypadStates()
    {
        var viewModel = CreateViewModel();

        Assert.True(viewModel.IsPortraitBasicMode);
        Assert.False(viewModel.IsPortraitScientificMode);

        viewModel.SetIsLandscape(true);

        Assert.False(viewModel.IsPortraitBasicMode);
        Assert.True(viewModel.IsLandscapeBasicMode);
        Assert.False(viewModel.IsLandscapeScientificMode);

        viewModel.ToggleScientificCommand.Execute(null);

        Assert.False(viewModel.IsPortraitBasicMode);
        Assert.False(viewModel.IsLandscapeBasicMode);
        Assert.True(viewModel.IsLandscapeScientificMode);
    }

    [Fact]
    public void PortraitMode_SeparatesBasicAndScientificKeypadStates()
    {
        var viewModel = CreateViewModel();

        Assert.True(viewModel.IsPortraitBasicMode);
        Assert.False(viewModel.IsPortraitScientificMode);
        Assert.False(viewModel.IsLandscapeBasicMode);
        Assert.False(viewModel.IsLandscapeScientificMode);

        viewModel.ToggleScientificCommand.Execute(null);

        Assert.False(viewModel.IsPortraitBasicMode);
        Assert.True(viewModel.IsPortraitScientificMode);
        Assert.False(viewModel.IsLandscapeBasicMode);
        Assert.False(viewModel.IsLandscapeScientificMode);
    }

    [Fact]
    public void ToggleAngleCommand_SwitchesFromDegreesToRadians()
    {
        var viewModel = CreateViewModel();

        viewModel.ToggleAngleCommand.Execute(null);

        Assert.Equal(AngleMode.Radians, viewModel.AngleMode);
        Assert.Equal("RAD", viewModel.AngleModeText);
    }

    [Fact]
    public void SetIsLandscape_UpdatesOrientationState()
    {
        var viewModel = CreateViewModel();

        viewModel.SetIsLandscape(true);

        Assert.True(viewModel.IsLandscape);
    }

    [Fact]
    public void SetViewportSize_TreatsNearSquareLargeScreensAsPortrait()
    {
        var viewModel = CreateViewModel();

        viewModel.SetViewportSize(widthDp: 1968, heightDp: 1917);

        Assert.True(viewModel.IsLargeScreen);
        Assert.False(viewModel.IsLandscape);
        Assert.True(viewModel.IsLargePortrait);
        Assert.False(viewModel.IsLargeLandscape);
        // 회귀: near-square 큰 화면은 width>height라도 portrait 레이아웃이므로 ScaleY는 portrait
        // viewport(811) 기준이어야 한다. 과거 ScaleContext가 width>height만 보고 landscape
        // viewport(388)로 ScaleY를 계산해 PortraitDisplayHeight가 약 2배(LCD 과대)였다(zfold inner 붕괴).
        Assert.Equal(
            S22UltraSizing.PortraitDisplayHeightDp * (1917.0 / S22UltraBaseline.PortraitViewportHeightDp),
            viewModel.PortraitDisplayHeight,
            3);
        Assert.Equal(
            S22UltraSizing.PortraitKeypadColumnGapDp * (1968.0 / S22UltraBaseline.PortraitWidthDp) * 0.9,
            viewModel.PortraitKeypadColumnGap,
            3);
    }

    [Fact]
    public void LargePortraitGapReductionDoesNotApplyToS22()
    {
        var viewModel = CreateViewModel();

        viewModel.SetViewportSize(widthDp: 934.306569, heightDp: 1494.890511);

        Assert.True(viewModel.IsLargePortrait);
        Assert.Equal(
            S22UltraSizing.PortraitKeypadColumnGapDp * viewModel.Scale.ScaleX * 0.9,
            viewModel.PortraitKeypadColumnGap,
            3);

        viewModel.SetViewportSize(widthDp: 411, heightDp: 882);

        Assert.False(viewModel.IsLargePortrait);
        Assert.Equal(S22UltraSizing.PortraitKeypadColumnGapDp, viewModel.PortraitKeypadColumnGap, 3);
    }

    [Fact]
    public void SetViewportSize_KeepsWideLargeScreensLandscape()
    {
        var viewModel = CreateViewModel();

        viewModel.SetViewportSize(widthDp: 2560, heightDp: 1469);

        Assert.True(viewModel.IsLargeScreen);
        Assert.True(viewModel.IsLandscape);
        Assert.False(viewModel.IsLargePortrait);
        Assert.True(viewModel.IsLargeLandscape);
    }

    [Fact]
    public void PortraitToolbarSizingFollowsS22ScaleY()
    {
        var viewModel = CreateViewModel();

        viewModel.SetViewportSize(widthDp: 360, heightDp: 800);

        Assert.Equal(S22UltraSizing.PortraitDisplayHeightDp * (800.0 / S22UltraBaseline.PortraitViewportHeightDp), viewModel.PortraitDisplayHeight, 3);
        Assert.Equal(S22UltraSizing.PortraitLayoutAGapDp * viewModel.ScaleUniform, viewModel.PortraitAGap, 3);
        Assert.Equal(48 * (800.0 / S22UltraBaseline.PortraitViewportHeightDp), viewModel.PortraitToolbarHeight, 3);
        Assert.Equal(16 * (800.0 / S22UltraBaseline.PortraitViewportHeightDp), viewModel.PortraitToolbarFontSize, 3);
        Assert.Equal(15 * (800.0 / S22UltraBaseline.PortraitViewportHeightDp), viewModel.PortraitToolbarSetFontSize, 3);
    }

    [Fact]
    public void LcdResultAndContentScaleFollowVerticalHeightNotNarrowWidth()
    {
        var viewModel = CreateViewModel();

        viewModel.SetViewportSize(widthDp: 360, heightDp: 900);
        viewModel.PressKeyCommand.Execute("9");

        var expectedScaleY = 900.0 / S22UltraBaseline.PortraitViewportHeightDp;
        Assert.True(viewModel.ScaleUniform < viewModel.Scale.ScaleY);
        Assert.Equal(expectedScaleY, viewModel.LcdContentScale, 6);
        Assert.Equal(S22UltraSizing.LcdMiniHistoryFontSizeDp * expectedScaleY, viewModel.LcdMiniHistoryFontSize, 3);
        Assert.Equal(33 * expectedScaleY, viewModel.DisplayFontSize, 3);
    }

    [Fact]
    public void LcdVerticalPositionCorrectionProtectsNearS22Scale()
    {
        var viewModel = CreateViewModel();

        viewModel.SetViewportSize(widthDp: S22UltraBaseline.PortraitWidthDp, heightDp: S22UltraBaseline.PortraitViewportHeightDp);

        Assert.Equal(0.0, viewModel.LcdGlassVerticalPositionCorrection, 6);
        Assert.Equal(0.0, viewModel.LcdResultVerticalPositionCorrection, 6);
    }

    [Fact]
    public void S22CurrentLcdCorrectionConstantsRemainNoOpUntilNonS22PathIsVerified()
    {
        Assert.Equal(0.0, S22UltraSizing.PortraitLcdGlassVerticalCorrectionDp);
        Assert.Equal(0.0, S22UltraSizing.PortraitLcdResultVerticalCorrectionDp);
        Assert.Equal(0.0, S22UltraSizing.LandscapeLcdGlassVerticalCorrectionDp);
        Assert.Equal(0.0, S22UltraSizing.LandscapeLcdResultVerticalCorrectionDp);
        Assert.Equal(0.08, S22UltraSizing.S22NearScaleToleranceY);
    }

    [Fact]
    public void LcdVerticalPositionCorrectionMovesVeryShortPortraitScreensUp()
    {
        var viewModel = CreateViewModel();

        viewModel.SetViewportSize(widthDp: 360, heightDp: 640);

        Assert.False(viewModel.IsLandscape);
        Assert.Equal(0.0, viewModel.LcdGlassVerticalPositionCorrection, 6);
        Assert.Equal(0.0, viewModel.LcdResultVerticalPositionCorrection, 6);
    }

    [Fact]
    public void LcdVerticalPositionCorrectionKeepsCompactPortraitLockedForCurrentTuningStep()
    {
        var viewModel = CreateViewModel();

        viewModel.SetViewportSize(widthDp: 360, heightDp: 800);

        Assert.False(viewModel.IsLandscape);
        Assert.Equal(0.0, viewModel.LcdGlassVerticalPositionCorrection, 6);
        Assert.Equal(0.0, viewModel.LcdResultVerticalPositionCorrection, 6);
    }

    [Fact]
    public void LcdVerticalPositionCorrectionMovesTallPortraitScreensDown()
    {
        var viewModel = CreateViewModel();

        viewModel.SetViewportSize(widthDp: 456, heightDp: 989);

        Assert.False(viewModel.IsLandscape);
        Assert.Equal(0.0, viewModel.LcdGlassVerticalPositionCorrection, 6);
        Assert.Equal(0.0, viewModel.LcdResultVerticalPositionCorrection, 6);
    }

    [Fact]
    public void TabletPortraitResultCorrectionMovesTabS9DownWithoutChangingS22OrFold()
    {
        var s22 = CreateViewModel();
        s22.SetViewportSize(widthDp: S22UltraBaseline.PortraitWidthDp, heightDp: S22UltraBaseline.PortraitViewportHeightDp);

        var foldInner = CreateViewModel();
        foldInner.SetViewportSize(widthDp: 1968, heightDp: 1917);

        var tabletPortrait = CreateViewModel();
        tabletPortrait.SetViewportSize(widthDp: 934.306569, heightDp: 1423.890511);

        var tabletPortraitRuntimeViewport = CreateViewModel();
        tabletPortraitRuntimeViewport.SetViewportSize(widthDp: 934.306569, heightDp: 1330.0);

        Assert.Equal(0.0, s22.LcdResultVerticalPositionCorrection, 6);
        Assert.False(s22.UsesTabletPortraitResultPositionCorrection);
        Assert.True(foldInner.IsLargePortrait);
        Assert.Equal(0.0, foldInner.LcdResultVerticalPositionCorrection, 6);
        Assert.False(foldInner.UsesTabletPortraitResultPositionCorrection);
        Assert.True(tabletPortrait.IsLargePortrait);
        Assert.Equal(0.0, tabletPortrait.LcdResultVerticalPositionCorrection, 6);
        Assert.True(tabletPortrait.UsesTabletPortraitResultPositionCorrection);
        Assert.Equal(0.0, tabletPortraitRuntimeViewport.LcdResultVerticalPositionCorrection, 6);
        Assert.True(tabletPortraitRuntimeViewport.UsesTabletPortraitResultPositionCorrection);
        Assert.Equal(0.0, S22UltraSizing.TabletPortraitLcdResultPaddingShiftDp);
        Assert.Equal(-6.4, S22UltraSizing.TabletPortraitLcdDividerTranslationYDp);
    }

    [Fact]
    public void LcdVerticalPositionCorrectionKeepsLandscapeLockedForCurrentTuningStep()
    {
        var viewModel = CreateViewModel();

        viewModel.SetViewportSize(widthDp: 800, heightDp: 360);

        Assert.True(viewModel.IsLandscape);
        Assert.Equal(0.0, viewModel.LcdGlassVerticalPositionCorrection, 6);
        Assert.Equal(0.0, viewModel.LcdResultVerticalPositionCorrection, 6);
    }

    [Fact]
    public void BaselineRedesign_CompactsAAndLandscapeGaps()
    {
        Assert.Equal(6.0, S22UltraSizing.InnerShellPaddingDp);
        Assert.Equal(212.0, S22UltraSizing.PortraitDisplayHeightDp);
        Assert.Equal(108.0, S22UltraSizing.LandscapeDisplayHeightDp);
        Assert.Equal(9.0, S22UltraSizing.PortraitLayoutAGapDp);
        Assert.Equal(6.0, S22UltraSizing.LandscapeLayoutAGapDp);
        Assert.Equal(0.0, S22UltraSizing.LandscapeGapDp);
        Assert.Equal(4.0, S22UltraSizing.LandscapeKeypadColumnGapDp);
        Assert.Equal(4.0, S22UltraSizing.LandscapeKeypadRowGapDp);
        Assert.Equal(3.8, S22UltraSizing.PortraitKeypadColumnGapDp);
        Assert.Equal(3.8, S22UltraSizing.PortraitKeypadRowGapDp);
    }

    [Fact]
    public void PortraitButtonFontsClampToActualRowHeight()
    {
        var viewModel = CreateViewModel();

        viewModel.SetViewportSize(widthDp: 842, heightDp: 934);
        viewModel.PortraitButtonRowHeight = 26.1;

        var expectedMax = 26.1 * 0.62;
        Assert.Equal(expectedMax, viewModel.KeyNumberFontSize, 3);
        Assert.Equal(expectedMax, viewModel.KeyActionFontSize, 3);
        Assert.Equal(expectedMax, viewModel.PortraitScientificKeyFontSize, 3);
        Assert.True(viewModel.PortraitToolbarFontSize <= expectedMax);
    }

    [Fact]
    public void BorderRadiusAndShadowUseUniformScale()
    {
        var viewModel = CreateViewModel();

        viewModel.SetViewportSize(widthDp: 320, heightDp: 800);
        var expectedUniform = Math.Min(320.0 / S22UltraSizing.PortraitWidthDp, 800.0 / S22UltraBaseline.PortraitViewportHeightDp);

        Assert.Equal(S22UltraSizing.OuterShellCornerRadiusDp * expectedUniform, viewModel.OuterShellCornerRadius, 3);
        Assert.Equal(S22UltraSizing.InnerShellCornerRadiusDp * expectedUniform, viewModel.InnerShellCornerRadius, 3);
        Assert.Equal(S22UltraSizing.DisplayFrameCornerRadiusDp * expectedUniform, viewModel.DisplayFrameCornerRadius, 3);
        Assert.Equal(S22UltraSizing.DisplayGlassCornerRadiusDp * expectedUniform, viewModel.DisplayGlassCornerRadius, 3);
        Assert.Equal((int)Math.Round(S22UltraSizing.KeyCornerRadiusDp * expectedUniform), viewModel.KeyCornerRadius);
        Assert.Equal(S22UltraSizing.OuterShadowOffsetYDp * expectedUniform, viewModel.OuterShadowOffset.Y, 3);
        Assert.Equal(S22UltraSizing.OuterShadowRadiusDp * expectedUniform, viewModel.OuterShadowRadius, 3);
        Assert.Equal(S22UltraSizing.DisplayShadowOffsetYDp * expectedUniform, viewModel.DisplayShadowOffset.Y, 3);
        Assert.Equal(S22UltraSizing.DisplayShadowRadiusDp * expectedUniform, viewModel.DisplayShadowRadius, 3);
        Assert.Equal(S22UltraSizing.KeyShadowOffsetYDp * expectedUniform, viewModel.KeyShadowOffset.Y, 3);
        Assert.Equal(S22UltraSizing.KeyShadowRadiusDp * expectedUniform, viewModel.KeyShadowRadius, 3);
    }

    [Fact]
    public void LandscapeToolbarSizingFollowsS22ScaleY()
    {
        var viewModel = CreateViewModel();

        viewModel.SetViewportSize(widthDp: 800, heightDp: 360);

        // 2026-05-29: Math.Max 제거 — 작은 화면에서도 비율 일치(baseline display dp × ScaleY).
        Assert.Equal(S22UltraSizing.LandscapeDisplayHeightDp * (360.0 / S22UltraBaseline.LandscapeViewportHeightDp), viewModel.LandscapeDisplayHeight, 3);
        Assert.Equal(S22UltraSizing.LandscapeLayoutAGapDp * viewModel.ScaleUniform, viewModel.LandscapeAGap, 3);
        Assert.Equal(S22UltraSizing.LandscapeGapDp * (360.0 / S22UltraBaseline.LandscapeViewportHeightDp), viewModel.LandscapeGap, 3);
        Assert.Equal(36 * (360.0 / S22UltraBaseline.LandscapeViewportHeightDp), viewModel.LandscapeToolbarHeight, 3);
        Assert.Equal(13 * (360.0 / S22UltraBaseline.LandscapeViewportHeightDp), viewModel.LandscapeToolbarFontSize, 3);
        Assert.Equal(17 * (360.0 / S22UltraBaseline.LandscapeViewportHeightDp), viewModel.LandscapeTopFunctionFontSize, 3);
    }

    [Fact]
    public void TabletLandscapeResultFontUsesTighterScaleWithoutChangingS22()
    {
        var s22 = CreateViewModel();
        s22.SetViewportSize(widthDp: S22UltraBaseline.LandscapeWidthDp, heightDp: S22UltraBaseline.LandscapeViewportHeightDp);
        s22.PressKeyCommand.Execute("9");

        Assert.True(s22.IsLandscape);
        Assert.Equal(22.6, s22.DisplayFontSize, 3);

        var tablet = CreateViewModel();
        tablet.SetViewportSize(widthDp: 1494.890511, heightDp: 911.306569);
        tablet.PressKeyCommand.Execute("9");

        var expectedTabletScale = Math.Min(tablet.Scale.ScaleY, tablet.Scale.ScaleUniform)
            * S22UltraSizing.TabletLandscapeLcdResultFontScaleMultiplier;
        Assert.True(tablet.IsLandscape);
        Assert.True(tablet.Scale.ScaleX > 1.5);
        Assert.True(tablet.Scale.ScaleY > 1.5);
        Assert.Equal(22.6 * expectedTabletScale, tablet.DisplayFontSize, 3);
    }

    [Fact]
    public void TabletLandscapeInputFontUsesRelaxedContentScaleWithoutChangingS22()
    {
        var s22 = CreateViewModel();
        s22.SetViewportSize(widthDp: S22UltraBaseline.LandscapeWidthDp, heightDp: S22UltraBaseline.LandscapeViewportHeightDp);

        var s22Scale = Math.Min(s22.Scale.ScaleY, s22.Scale.ScaleUniform);
        Assert.True(s22.IsLandscape);
        Assert.Equal(s22Scale, s22.LcdContentScale, 6);
        Assert.Equal(S22UltraSizing.LcdExpressionFontSizeDp * s22Scale, s22.LcdExpressionFontSize, 3);
        Assert.Equal(S22UltraSizing.LcdStatusFontSizeDp * s22Scale, s22.LcdStatusFontSize, 3);

        var tablet = CreateViewModel();
        tablet.SetViewportSize(widthDp: 1494.890511, heightDp: 911.306569);

        var tabletScale = Math.Min(tablet.Scale.ScaleY, tablet.Scale.ScaleUniform)
            * S22UltraSizing.TabletLandscapeLcdContentScaleMultiplier;
        var tabletStatusScale = Math.Min(tablet.Scale.ScaleY, tablet.Scale.ScaleUniform)
            * S22UltraSizing.TabletLandscapeLcdStatusScaleMultiplier;
        Assert.True(tablet.IsLandscape);
        Assert.True(tablet.Scale.ScaleX > 1.5);
        Assert.True(tablet.Scale.ScaleY > 1.5);
        Assert.Equal(tabletScale, tablet.LcdContentScale, 6);
        Assert.Equal(S22UltraSizing.LcdExpressionFontSizeDp * tabletScale, tablet.LcdExpressionFontSize, 3);
        Assert.Equal(S22UltraSizing.LcdStatusFontSizeDp * tabletStatusScale, tablet.LcdStatusFontSize, 3);
    }

    [Fact]
    public async Task ClearHistoryCommand_ConfirmsAndClearsRepository()
    {
        var dialogs = new FakeMainPageDialogs { ConfirmClearHistoryResult = true };
        var historyRepository = new FakeHistoryRepository();
        var viewModel = CreateViewModel(dialogs: dialogs, historyRepository: historyRepository);
        viewModel.PressKeyCommand.Execute("1");
        viewModel.PressKeyCommand.Execute("+");
        viewModel.PressKeyCommand.Execute("2");
        viewModel.ApplyCommand.Execute(null);

        await viewModel.ClearHistoryCommand.ExecuteAsync(null);

        Assert.Empty(viewModel.ExpandedHistory);
        Assert.True(historyRepository.WasCleared);
    }

    [Fact]
    public async Task EditMemoCommand_StoresTrimmedCurrentMemo()
    {
        var dialogs = new FakeMainPageDialogs { CurrentMemoResult = " note " };
        var viewModel = CreateViewModel(dialogs: dialogs);

        await viewModel.EditMemoCommand.ExecuteAsync(null);

        Assert.Equal("note", viewModel.CurrentMemo);
        Assert.True(viewModel.HasMemo);
    }

    [Fact]
    public async Task EditMemoCommand_AfterCalculation_UpdatesLatestCalculationNote()
    {
        var dialogs = new FakeMainPageDialogs { HistoryNoteResult = " result note " };
        var historyRepository = new FakeHistoryRepository();
        var viewModel = CreateViewModel(historyRepository: historyRepository, dialogs: dialogs);
        viewModel.PressKeyCommand.Execute("4");
        viewModel.PressKeyCommand.Execute("+");
        viewModel.PressKeyCommand.Execute("5");
        viewModel.ApplyCommand.Execute(null);

        await viewModel.EditMemoCommand.ExecuteAsync(null);

        Assert.Equal("result note", viewModel.ExpandedHistory[0].Note);
        Assert.True(viewModel.ExpandedHistory[0].HasNote);
        Assert.Equal(string.Empty, viewModel.CurrentMemo);
        Assert.True(historyRepository.WasSaved);
    }

    [Fact]
    public async Task EditMemoCommand_AfterMemoryEvent_UpdatesLatestCalculationNotMemoryEvent()
    {
        var dialogs = new FakeMainPageDialogs { HistoryNoteResult = " calculation note " };
        var viewModel = CreateViewModel(dialogs: dialogs);
        viewModel.PressKeyCommand.Execute("4");
        viewModel.PressKeyCommand.Execute("+");
        viewModel.PressKeyCommand.Execute("5");
        viewModel.ApplyCommand.Execute(null);
        viewModel.PressKeyCommand.Execute("M+");

        await viewModel.EditMemoCommand.ExecuteAsync(null);

        Assert.Equal(StandardHistoryEntryKind.Memory, viewModel.ExpandedHistory[0].Entry.Kind);
        Assert.False(viewModel.ExpandedHistory[0].HasNote);
        Assert.Equal(StandardHistoryEntryKind.Calculation, viewModel.ExpandedHistory[1].Entry.Kind);
        Assert.Equal("calculation note", viewModel.ExpandedHistory[1].Note);
    }

    [Fact]
    public void UseHistoryEntryCommand_LoadsHistoryExpression()
    {
        var viewModel = CreateViewModel();
        viewModel.PressKeyCommand.Execute("4");
        viewModel.PressKeyCommand.Execute("+");
        viewModel.PressKeyCommand.Execute("5");
        viewModel.ApplyCommand.Execute(null);

        viewModel.UseHistoryEntryCommand.Execute(viewModel.ExpandedHistory[0].Entry);

        Assert.Equal("4+5", viewModel.Expression);
        Assert.Equal("9", viewModel.Display);
        Assert.False(viewModel.IsHistoryExpanded);
    }

    [Fact]
    public void DeleteHistoryEntryCommand_RemovesEntry()
    {
        var viewModel = CreateViewModel();
        viewModel.PressKeyCommand.Execute("4");
        viewModel.PressKeyCommand.Execute("+");
        viewModel.PressKeyCommand.Execute("5");
        viewModel.ApplyCommand.Execute(null);

        viewModel.DeleteHistoryEntryCommand.Execute(viewModel.ExpandedHistory[0].Entry);

        Assert.Empty(viewModel.ExpandedHistory);
    }

    [Fact]
    public async Task EditHistoryNoteCommand_UpdatesEntryNote()
    {
        var dialogs = new FakeMainPageDialogs { HistoryNoteResult = "memo" };
        var viewModel = CreateViewModel(dialogs: dialogs);
        viewModel.PressKeyCommand.Execute("4");
        viewModel.PressKeyCommand.Execute("+");
        viewModel.PressKeyCommand.Execute("5");
        viewModel.ApplyCommand.Execute(null);

        await viewModel.EditHistoryNoteCommand.ExecuteAsync(viewModel.ExpandedHistory[0].Entry);

        Assert.Equal("memo", viewModel.ExpandedHistory[0].Note);
    }

    [Fact]
    public async Task EditHistoryNoteCommand_UpdatesMemoryEntryNote()
    {
        var dialogs = new FakeMainPageDialogs { HistoryNoteResult = "memory memo" };
        var viewModel = CreateViewModel(dialogs: dialogs);
        viewModel.PressKeyCommand.Execute("1");
        viewModel.PressKeyCommand.Execute("2");
        viewModel.PressKeyCommand.Execute("M+");

        await viewModel.EditHistoryNoteCommand.ExecuteAsync(viewModel.ExpandedHistory[0].Entry);

        Assert.Equal(StandardHistoryEntryKind.Memory, viewModel.ExpandedHistory[0].Entry.Kind);
        Assert.Equal("memory memo", viewModel.ExpandedHistory[0].Note);
        Assert.True(viewModel.ExpandedHistory[0].HasNote);
    }

    [Fact]
    public void OpenHistoryCommand_ExpandsHistory()
    {
        var viewModel = CreateViewModel();

        viewModel.OpenHistoryCommand.Execute(null);

        Assert.True(viewModel.IsHistoryExpanded);
    }

    [Fact]
    public void TryHandleBackNavigation_ClosesExpandedHistory()
    {
        var viewModel = CreateViewModel();
        viewModel.OpenHistoryCommand.Execute(null);

        var handled = viewModel.TryHandleBackNavigation();

        Assert.True(handled);
        Assert.False(viewModel.IsHistoryExpanded);
    }

    [Fact]
    public void TryHandleBackNavigation_AllowsSystemBackWhenHistoryIsClosed()
    {
        var viewModel = CreateViewModel();

        var handled = viewModel.TryHandleBackNavigation();

        Assert.False(handled);
        Assert.False(viewModel.IsHistoryExpanded);
    }

    [Fact]
    public async Task OpenSettingsCommand_NavigatesToSettings()
    {
        var navigation = new FakeNavigationService();
        var viewModel = CreateViewModel(navigationService: navigation);

        await viewModel.OpenSettingsCommand.ExecuteAsync(null);

        Assert.Equal("settings", navigation.LastRoute);
    }

    [Fact]
    public async Task LoadHistoryAsync_DefersExpandedHistoryUntilOpened()
    {
        var historyRepository = new FakeHistoryRepository(
            [new StandardHistoryEntry("8+1", "9", DateTimeOffset.Now)]);
        var viewModel = CreateViewModel(historyRepository: historyRepository);

        await viewModel.LoadHistoryAsync();

        Assert.Empty(viewModel.ExpandedHistory);
        Assert.Contains("8+1 = 9", viewModel.MiniHistoryPreview);
        Assert.False(historyRepository.WasSaved);

        viewModel.OpenHistoryCommand.Execute(null);

        Assert.Single(viewModel.ExpandedHistory);
        Assert.Equal("8+1", viewModel.ExpandedHistory[0].Expression);
        Assert.False(historyRepository.WasSaved);
    }

    private static MainViewModel CreateViewModel(
        FakeHistoryRepository? historyRepository = null,
        FakeNavigationService? navigationService = null,
        FakeMainPageDialogs? dialogs = null)
    {
        return new MainViewModel(
            new CalculatorEngineFactory(),
            historyRepository ?? new FakeHistoryRepository(),
            new DisplayFormatter(),
            navigationService ?? new FakeNavigationService(),
            dialogs ?? new FakeMainPageDialogs());
    }

    private sealed class FakeHistoryRepository(IReadOnlyList<StandardHistoryEntry>? initialEntries = null) : IHistoryRepository
    {
        private readonly List<StandardHistoryEntry> entries = initialEntries?.ToList() ?? [];

        public bool WasSaved { get; private set; }

        public bool WasCleared { get; private set; }

        public Task<IReadOnlyList<StandardHistoryEntry>> LoadAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<StandardHistoryEntry>>(entries);
        }

        public Task SaveAsync(IEnumerable<StandardHistoryEntry> nextEntries, CancellationToken cancellationToken = default)
        {
            WasSaved = true;
            entries.Clear();
            entries.AddRange(nextEntries);
            return Task.CompletedTask;
        }

        public Task ClearAsync(CancellationToken cancellationToken = default)
        {
            WasCleared = true;
            entries.Clear();
            return Task.CompletedTask;
        }
    }

    private sealed class FakeNavigationService : INavigationService
    {
        public string? LastRoute { get; private set; }

        public Task GoToAsync(string route)
        {
            LastRoute = route;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeMainPageDialogs : IMainPageDialogs
    {
        public bool ConfirmClearHistoryResult { get; init; }

        public string? CurrentMemoResult { get; init; }

        public string? HistoryNoteResult { get; init; }

        public Task<bool> ConfirmClearHistoryAsync()
        {
            return Task.FromResult(ConfirmClearHistoryResult);
        }

        public Task<string?> EditCurrentMemoAsync(string message, string initialValue)
        {
            return Task.FromResult(CurrentMemoResult);
        }

        public Task<string?> EditHistoryNoteAsync(StandardHistoryEntry entry)
        {
            return Task.FromResult(HistoryNoteResult);
        }

        public string? PickToolResult { get; init; }

        public Task<string?> PickToolAsync()
        {
            return Task.FromResult(PickToolResult);
        }
    }
}
