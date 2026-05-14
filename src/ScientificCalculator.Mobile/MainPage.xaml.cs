using Calculator.Core;
using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile;

public partial class MainPage : ContentPage
{
    private const int MiniHistoryLineLimit = 3;
    private const int MiniHistoryCharactersPerLine = 35;
    private readonly StandardCalculatorEngine calculator;
    private readonly HistoryPanelState historyPanelState = new();
    private readonly IHapticService hapticService;
    private readonly IHistoryRepository historyRepository;
    private readonly IDisplayFormatter displayFormatter;
    private readonly IResponsiveLayoutService responsiveLayoutService;
    private readonly INavigationService navigationService;
    private readonly IDialogService dialogService;
    private readonly ILocalizationService localizationService;
    private bool syncingExpression;
    private bool startNewExpressionOnNextInput;
    private bool isScientificMode;
    private bool isLandscapeLayout;
    private string lastValidDisplayText = "0";
    private string currentCalculationNote = string.Empty;

    public MainPage()
    {
        InitializeComponent();
        var services = Application.Current?.Handler?.MauiContext?.Services;
        var calculatorEngineFactory = services?.GetService<ICalculatorEngineFactory>() ?? new CalculatorEngineFactory();
        calculator = calculatorEngineFactory.CreateStandardEngine();
        hapticService = services?.GetService<IHapticService>() ?? new HapticService();
        historyRepository = services?.GetService<IHistoryRepository>() ?? new JsonHistoryRepository();
        displayFormatter = services?.GetService<IDisplayFormatter>() ?? new DisplayFormatter();
        responsiveLayoutService = services?.GetService<IResponsiveLayoutService>() ?? new ResponsiveLayoutService();
        navigationService = services?.GetService<INavigationService>() ?? new ShellNavigationService();
        localizationService = services?.GetService<ILocalizationService>() ?? new LocalizationService();
        dialogService = services?.GetService<IDialogService>() ?? new DialogService(localizationService);
        _ = LoadHistoryAsync();
        UpdateDisplay();
    }

    private async void Key_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not string key)
        {
            return;
        }

        await button.TranslateTo(0, 3, 35, Easing.CubicOut);
        await button.TranslateTo(0, 0, 70, Easing.CubicOut);
        hapticService.Light();

        HandleCalculatorKey(key);
        UpdateDisplay();
    }

    private void HandleCalculatorKey(string key)
    {
        key = ResolveKey(key);

        if (key is "AC")
        {
            startNewExpressionOnNextInput = false;
            currentCalculationNote = string.Empty;
            UpdateMemoButtonState();
            calculator.Press(key);
            SyncExpressionFromEngine();
            ExpressionEntry.Unfocus();
            return;
        }

        if (key is "=" or "APPLY")
        {
            calculator.SetExpression(ExpressionEntry.Text ?? string.Empty);
            calculator.SetNextHistoryNote(currentCalculationNote);
            var historyCount = calculator.History.Count;
            calculator.Press("APPLY");
            if (calculator.History.Count > historyCount)
            {
                currentCalculationNote = string.Empty;
                UpdateMemoButtonState();
            }

            SaveHistory();
            SyncExpressionFromEngine();
            ExpressionEntry.Unfocus();
            startNewExpressionOnNextInput = true;
            return;
        }

        if (key is "⌫")
        {
            startNewExpressionOnNextInput = false;
            DeleteBeforeCursor();
            calculator.SetExpression(ExpressionEntry.Text ?? string.Empty);
            return;
        }

        PrepareExpressionForNextInput(key);
        if (key is "1/x")
        {
            WrapExpressionAsReciprocal();
            calculator.SetExpression(ExpressionEntry.Text ?? string.Empty);
            startNewExpressionOnNextInput = false;
            return;
        }

        InsertAtCursor(DisplayToken(key));
        calculator.SetExpression(ExpressionEntry.Text ?? string.Empty);
        startNewExpressionOnNextInput = false;
    }

    private string ResolveKey(string key)
    {
        return key is "()"
            ? SmartParenthesisPolicy.GetNextToken(ExpressionEntry.Text ?? string.Empty)
            : key;
    }

    private async void ClearHistory_Clicked(object? sender, EventArgs e)
    {
        if (calculator.History.Count == 0)
        {
            return;
        }

        var shouldClear = await dialogService.ConfirmAsync(
            "Confirm_ClearHistory_Title",
            "Confirm_ClearHistory_Body",
            "Action_Clear",
            "Action_Cancel");
        if (!shouldClear)
        {
            return;
        }

        calculator.ClearHistory();
        historyPanelState.ClearSelection();
        await historyRepository.ClearAsync();
        RefreshHistory();
    }

    private void HistoryItem_Tapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is StandardHistoryEntry entry)
        {
            UseHistoryEntry(entry);
            return;
        }

        if (sender is BindableObject { BindingContext: StandardHistoryEntry boundEntry })
        {
            UseHistoryEntry(boundEntry);
        }
    }

    private void ExpandedHistoryList_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        var entry = e.CurrentSelection.FirstOrDefault() switch
        {
            StandardHistoryEntry historyEntry => historyEntry,
            HistoryEntryView historyEntryView => historyEntryView.Entry,
            _ => null
        };
        if (entry is null)
        {
            return;
        }

        if (sender is CollectionView collectionView)
        {
            collectionView.SelectedItem = null;
        }

        UseHistoryEntry(entry);
    }

    private async void HistoryNote_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: StandardHistoryEntry entry })
        {
            return;
        }

        var note = await dialogService.PromptAsync(
            "Memo_Title",
            entry.Display,
            acceptKey: "Action_Save",
            cancelKey: "Action_Cancel",
            placeholderKey: "Memo_Placeholder",
            initialValue: entry.Note,
            maxLength: 200,
            keyboard: Keyboard.Text);

        if (note is null)
        {
            return;
        }

        calculator.UpdateHistoryNote(entry, note);
        SaveHistory();
        RefreshHistory();
    }

    private void HistoryDelete_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: StandardHistoryEntry entry })
        {
            return;
        }

        if (!calculator.DeleteHistoryEntry(entry))
        {
            return;
        }

        historyPanelState.ClearSelection();
        SaveHistory();
        RefreshHistory();
    }

    private void UseHistoryEntry(StandardHistoryEntry entry)
    {
        calculator.UseHistoryResult(entry);
        historyPanelState.CollapseAfterSelection();
        startNewExpressionOnNextInput = false;
        SyncExpressionFromEngine();
        UpdateDisplay();
        _ = ApplyHistoryPanelStateAsync();
    }

    private void UpdateDisplay()
    {
        var displayText = GetDisplayText();
        ResultDisplay.Text = displayText;
        ResultDisplay.FontSize = displayFormatter.GetResultFontSize(displayText);
        RefreshHistory();
    }

    private void RefreshHistory()
    {
        var history = calculator.History.ToList();
        MiniHistoryText.Text = string.Join(
            Environment.NewLine,
            BuildFormattedMiniPreview(history));
        ExpandedHistoryList.ItemsSource = history
            .Select(entry => new HistoryEntryView(entry, FormatForDisplay(entry.Result)))
            .ToList();
    }

    private async Task LoadHistoryAsync()
    {
        var entries = await historyRepository.LoadAsync();
        calculator.LoadHistory(entries);
        RefreshHistory();
    }

    private void SaveHistory()
    {
        _ = historyRepository.SaveAsync(calculator.History);
    }

    private async void HistoryPanel_Tapped(object? sender, TappedEventArgs e)
    {
        historyPanelState.Toggle();
        await ApplyHistoryPanelStateAsync();
    }

    private async void ToolbarHistory_Clicked(object? sender, EventArgs e)
    {
        historyPanelState.Expand();
        await ApplyHistoryPanelStateAsync();
    }

    private async void CurrentMemo_Clicked(object? sender, EventArgs e)
    {
        var expression = ExpressionEntry.Text;
        var prompt = string.IsNullOrWhiteSpace(expression)
            ? localizationService["Memo_CurrentDefaultMessage"]
            : expression;
        var note = await dialogService.PromptAsync(
            "Memo_CurrentTitle",
            prompt,
            acceptKey: "Action_Save",
            cancelKey: "Action_Cancel",
            placeholderKey: "Memo_CurrentPlaceholder",
            initialValue: currentCalculationNote,
            maxLength: 200,
            keyboard: Keyboard.Text);

        if (note is null)
        {
            return;
        }

        currentCalculationNote = note.Trim();
        UpdateMemoButtonState();
    }

    private void ScientificMode_Clicked(object? sender, EventArgs e)
    {
        isScientificMode = !isScientificMode;
        ScientificPanel.IsVisible = isScientificMode;
        ScientificModeButton.Text = isScientificMode ? "SCI+" : "SCI";
    }

    private void AngleMode_Clicked(object? sender, EventArgs e)
    {
        calculator.ToggleAngleMode();
        AngleModeButton.Text = calculator.AngleMode == AngleMode.Degrees ? "DEG" : "RAD";
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        ApplyResponsiveLayout(width, height);
    }

    private async void Settings_Clicked(object? sender, EventArgs e)
    {
        await navigationService.GoToAsync("settings");
    }

    private async void HistoryBackdrop_Tapped(object? sender, TappedEventArgs e)
    {
        historyPanelState.Collapse();
        await ApplyHistoryPanelStateAsync();
    }

    private void ExpressionEntry_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (!syncingExpression)
        {
            calculator.SetExpression(e.NewTextValue ?? string.Empty);
            UpdateDisplay();
        }
    }

    private void ExpressionEntry_Focused(object? sender, FocusEventArgs e)
    {
        startNewExpressionOnNextInput = false;
    }

    private void SyncExpressionFromEngine()
    {
        syncingExpression = true;
        ExpressionEntry.Text = calculator.Expression;
        ExpressionEntry.CursorPosition = ExpressionEntry.Text?.Length ?? 0;
        syncingExpression = false;
    }

    private async Task ApplyHistoryPanelStateAsync()
    {
        if (historyPanelState.IsExpanded)
        {
            ExpandedHistorySheet.AbortAnimation("TranslateTo");
            ExpandedHistorySheet.TranslationY = 0;
            ExpandedHistoryOverlay.IsVisible = true;
            await ExpandedHistoryOverlay.FadeTo(1, 90, Easing.CubicOut);
            return;
        }

        await Task.WhenAll(
            ExpandedHistoryOverlay.FadeTo(0, 90, Easing.CubicOut),
            ExpandedHistorySheet.TranslateTo(0, 360, 150, Easing.CubicIn));
        ExpandedHistoryOverlay.IsVisible = false;
        ExpandedHistorySheet.TranslationY = 0;
    }

    private void ApplyResponsiveLayout(double width, double height)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var useLandscape = responsiveLayoutService.UseLandscapeLayout(width, height);
        if (useLandscape == isLandscapeLayout)
        {
            UpdateHistoryPanelSize(width, height, useLandscape);
            return;
        }

        isLandscapeLayout = useLandscape;
        CalculatorContent.RowDefinitions.Clear();
        CalculatorContent.ColumnDefinitions.Clear();

        if (useLandscape)
        {
            CalculatorContent.RowDefinitions.Add(new RowDefinition { Height = GridLength.Star });
            CalculatorContent.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
            CalculatorContent.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            CalculatorContent.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.05, GridUnitType.Star) });
            CalculatorContent.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.45, GridUnitType.Star) });
            CalculatorContent.RowSpacing = 6;
            CalculatorContent.ColumnSpacing = 10;

            Grid.SetRow(DisplayPanel, 0);
            Grid.SetColumn(DisplayPanel, 0);
            Grid.SetRowSpan(DisplayPanel, 1);
            Grid.SetRow(ToolbarPanel, 1);
            Grid.SetColumn(ToolbarPanel, 0);
            Grid.SetRow(ScientificPanel, 2);
            Grid.SetColumn(ScientificPanel, 0);
            Grid.SetRow(KeypadGrid, 0);
            Grid.SetColumn(KeypadGrid, 1);
            Grid.SetRowSpan(KeypadGrid, 3);
        }
        else
        {
            CalculatorContent.RowDefinitions.Add(new RowDefinition { Height = new GridLength(188) });
            CalculatorContent.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38) });
            CalculatorContent.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            CalculatorContent.RowDefinitions.Add(new RowDefinition { Height = GridLength.Star });
            CalculatorContent.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
            CalculatorContent.RowSpacing = 8;
            CalculatorContent.ColumnSpacing = 8;

            Grid.SetRow(DisplayPanel, 0);
            Grid.SetColumn(DisplayPanel, 0);
            Grid.SetRowSpan(DisplayPanel, 1);
            Grid.SetRow(ToolbarPanel, 1);
            Grid.SetColumn(ToolbarPanel, 0);
            Grid.SetRow(ScientificPanel, 2);
            Grid.SetColumn(ScientificPanel, 0);
            Grid.SetRow(KeypadGrid, 3);
            Grid.SetColumn(KeypadGrid, 0);
            Grid.SetRowSpan(KeypadGrid, 1);
        }

        UpdateHistoryPanelSize(width, height, useLandscape);
    }

    private void UpdateHistoryPanelSize(double width, double height, bool useLandscape)
    {
        var metrics = responsiveLayoutService.GetHistoryPanelMetrics(width, height, useLandscape);
        ExpandedHistoryPanel.HeightRequest = metrics.HeightRequest;
        ExpandedHistorySheet.WidthRequest = metrics.WidthRequest;
        ExpandedHistorySheet.HorizontalOptions = metrics.HorizontalOptions;
    }

    private string FormatForDisplay(string value)
    {
        return displayFormatter.FormatForDisplay(value);
    }

    private string GetDisplayText()
    {
        var expression = ExpressionEntry.Text ?? string.Empty;
        if (!startNewExpressionOnNextInput && !string.IsNullOrWhiteSpace(expression))
        {
            if (calculator.TryPreviewExpression(expression, out var preview))
            {
                lastValidDisplayText = preview == calculator.Display
                    ? FormatForDisplay(preview)
                    : $"= {FormatForDisplay(preview)}";
                return lastValidDisplayText;
            }

            return lastValidDisplayText;
        }

        lastValidDisplayText = FormatForDisplay(calculator.Display);
        return lastValidDisplayText;
    }

    private IReadOnlyList<string> BuildFormattedMiniPreview(IEnumerable<StandardHistoryEntry> history)
    {
        return HistoryPreviewFormatter.BuildMiniPreview(
            history.Select(entry => entry with { Result = FormatForDisplay(entry.Result) }),
            MiniHistoryLineLimit,
            MiniHistoryCharactersPerLine);
    }

    private void InsertAtCursor(string token)
    {
        var text = ExpressionEntry.Text ?? string.Empty;
        var start = Math.Clamp(ExpressionEntry.CursorPosition, 0, text.Length);
        var length = Math.Clamp(ExpressionEntry.SelectionLength, 0, text.Length - start);
        var next = text.Remove(start, length).Insert(start, token);
        ExpressionEntry.Text = next;
        ExpressionEntry.CursorPosition = start + token.Length;
    }

    private void PrepareExpressionForNextInput(string key)
    {
        if (!startNewExpressionOnNextInput)
        {
            return;
        }

        if (ResultLockedInputPolicy.ShouldContinueFromResult(key) && calculator.Display != "Error")
        {
            SetExpressionText(calculator.Display);
            return;
        }

        currentCalculationNote = string.Empty;
        UpdateMemoButtonState();
        calculator.Press("AC");
        SyncExpressionFromEngine();
        if (key is ".")
        {
            SetExpressionText("0");
        }
    }

    private void SetExpressionText(string text)
    {
        syncingExpression = true;
        ExpressionEntry.Text = text;
        ExpressionEntry.CursorPosition = text.Length;
        syncingExpression = false;
        calculator.SetExpression(text);
    }

    private void UpdateMemoButtonState()
    {
        MemoButton.Text = string.IsNullOrWhiteSpace(currentCalculationNote) ? "MEMO" : "MEMO*";
    }

    private void DeleteBeforeCursor()
    {
        var text = ExpressionEntry.Text ?? string.Empty;
        var start = Math.Clamp(ExpressionEntry.CursorPosition, 0, text.Length);
        var length = Math.Clamp(ExpressionEntry.SelectionLength, 0, text.Length - start);
        if (length > 0)
        {
            ExpressionEntry.Text = text.Remove(start, length);
            ExpressionEntry.CursorPosition = start;
            return;
        }

        if (start <= 0)
        {
            return;
        }

        ExpressionEntry.Text = text.Remove(start - 1, 1);
        ExpressionEntry.CursorPosition = start - 1;
    }

    private void WrapExpressionAsReciprocal()
    {
        var expression = ExpressionEntry.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(expression))
        {
            expression = calculator.Display == "Error" ? "0" : calculator.Display;
        }

        SetExpressionText($"1/({expression})");
    }

    private static string DisplayToken(string key)
    {
        return key switch
        {
            "√" => "√(",
            "sin" => "sin(",
            "cos" => "cos(",
            "tan" => "tan(",
            "log" => "log(",
            "ln" => "ln(",
            "x²" => "^2",
            _ => key
        };
    }

    private sealed record HistoryEntryView(StandardHistoryEntry Entry, string ResultDisplay)
    {
        public string CreatedAtDisplay => Entry.CreatedAtDisplay;

        public string Expression => Entry.Expression;

        public string Note => Entry.Note;

        public bool HasNote => Entry.HasNote;
    }
}
