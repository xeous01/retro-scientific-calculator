using Calculator.Core;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace ScientificCalculator.App;

public partial class MainWindow : Window
{
    private readonly CalculatorEngine engine = new();
    private readonly MemoryStore memory = new();
    private readonly HistoryStore history = new();
    private readonly Dictionary<string, Button> buttonsByTag = [];
    private string expression = "";
    private double lastAnswer;
    private bool hasAnswer;
    private bool secondMode;
    private AngleMode angleMode = AngleMode.Degrees;

    public MainWindow()
    {
        InitializeComponent();
        RegisterButtons(this);
        UpdateDisplay();
    }

    private void Key_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string tag)
        {
            HandleTag(tag);
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        var tag = TagFromKey(e);
        if (tag is null)
        {
            return;
        }

        if (buttonsByTag.TryGetValue(tag, out var button))
        {
            AnimateKeyboardPress(button);
        }

        HandleTag(tag);
        e.Handled = true;
    }

    private void HistoryList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (HistoryList.SelectedItem is HistoryListItem item)
        {
            expression = item.Expression;
            UpdateDisplay(item.Result.ToString("G12", CultureInfo.InvariantCulture));
        }
    }

    private void HandleTag(string tag)
    {
        if (tag.StartsWith("TEXT:", StringComparison.Ordinal))
        {
            Append(tag[5..]);
            return;
        }

        if (tag.StartsWith("FUNC:", StringComparison.Ordinal))
        {
            var parts = tag.Split(':');
            Append((secondMode ? parts[2] : parts[1]) + "(");
            secondMode = false;
            UpdateDisplay();
            return;
        }

        if (!tag.StartsWith("CMD:", StringComparison.Ordinal))
        {
            return;
        }

        switch (tag[4..])
        {
            case "SECOND":
                secondMode = !secondMode;
                UpdateDisplay();
                break;
            case "ANGLE":
                angleMode = angleMode == AngleMode.Radians ? AngleMode.Degrees : AngleMode.Radians;
                UpdateDisplay();
                break;
            case "CLEAR":
                expression = "";
                UpdateDisplay("0");
                break;
            case "BACK":
                if (expression.Length > 0)
                {
                    expression = expression[..^1];
                }
                UpdateDisplay();
                break;
            case "SIGN":
                ToggleSign();
                break;
            case "EVAL":
                EvaluateExpression();
                break;
            case "ANS":
                if (hasAnswer)
                {
                    Append(lastAnswer.ToString("G12", CultureInfo.InvariantCulture));
                }
                break;
            case "MC":
                memory.Clear();
                UpdateDisplay();
                break;
            case "MR":
                Append(memory.Recall().ToString("G12", CultureInfo.InvariantCulture));
                break;
            case "MS":
                SaveMemory();
                break;
            case "MPLUS":
                AddMemory(1);
                break;
            case "MMINUS":
                AddMemory(-1);
                break;
            case "CLEAR_HISTORY":
                history.Clear();
                RefreshHistory();
                break;
        }
    }

    private void Append(string text)
    {
        expression += text;
        UpdateDisplay();
    }

    private void EvaluateExpression()
    {
        var result = engine.Evaluate(expression, angleMode);
        if (!result.IsSuccess)
        {
            UpdateDisplay(result.ErrorMessage ?? "Error");
            return;
        }

        lastAnswer = result.Value;
        hasAnswer = true;
        history.Add(expression, result.Value);
        RefreshHistory();
        UpdateDisplay(result.Value.ToString("G12", CultureInfo.InvariantCulture));
    }

    private void SaveMemory()
    {
        var value = CurrentValueOrAnswer();
        if (value is null)
        {
            return;
        }

        memory.Save(value.Value);
        UpdateDisplay();
    }

    private void AddMemory(int direction)
    {
        var value = CurrentValueOrAnswer();
        if (value is null)
        {
            return;
        }

        if (direction > 0)
        {
            memory.Add(value.Value);
        }
        else
        {
            memory.Subtract(value.Value);
        }

        UpdateDisplay();
    }

    private double? CurrentValueOrAnswer()
    {
        if (!string.IsNullOrWhiteSpace(expression))
        {
            var result = engine.Evaluate(expression, angleMode);
            return result.IsSuccess ? result.Value : null;
        }

        return hasAnswer ? lastAnswer : 0d;
    }

    private void ToggleSign()
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            expression = "-";
        }
        else if (expression.StartsWith("-", StringComparison.Ordinal))
        {
            expression = expression[1..];
        }
        else
        {
            expression = "-(" + expression + ")";
        }

        UpdateDisplay();
    }

    private void UpdateDisplay(string? resultText = null)
    {
        ExpressionText.Text = expression;
        ResultText.Text = resultText ?? (string.IsNullOrWhiteSpace(expression) ? "0" : expression);
        ModeText.Text = angleMode == AngleMode.Degrees ? "DEG" : "RAD";
        SecondModeText.Visibility = secondMode ? Visibility.Visible : Visibility.Collapsed;
        MemoryIndicator.Visibility = memory.HasValue ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RefreshHistory()
    {
        HistoryList.ItemsSource = history.Entries
            .Select(entry => new HistoryListItem(
                entry.Expression,
                entry.Result,
                $"{entry.Expression} = {entry.Result:G12}"))
            .ToList();
    }

    private void RegisterButtons(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is Button button && button.Tag is string tag && !buttonsByTag.ContainsKey(tag))
            {
                buttonsByTag.Add(tag, button);
            }

            RegisterButtons(child);
        }
    }

    private string? TagFromKey(KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Shift)
        {
            return e.Key switch
            {
                Key.D9 => "TEXT:(",
                Key.D0 => "TEXT:)",
                Key.OemPlus => "TEXT:+",
                _ => null
            };
        }

        if (e.Key is >= Key.D0 and <= Key.D9)
        {
            return "TEXT:" + (e.Key - Key.D0);
        }

        if (e.Key is >= Key.NumPad0 and <= Key.NumPad9)
        {
            return "TEXT:" + (e.Key - Key.NumPad0);
        }

        return e.Key switch
        {
            Key.Add => "TEXT:+",
            Key.OemPlus => "CMD:EVAL",
            Key.Subtract or Key.OemMinus => "TEXT:-",
            Key.Multiply => "TEXT:*",
            Key.Divide or Key.OemQuestion => "TEXT:/",
            Key.Decimal or Key.OemPeriod => "TEXT:.",
            Key.Enter or Key.Return => "CMD:EVAL",
            Key.Escape => "CMD:CLEAR",
            Key.Back => "CMD:BACK",
            _ => null
        };
    }

    private void AnimateKeyboardPress(Button button)
    {
        var transform = button.RenderTransform as TranslateTransform;
        if (transform is null)
        {
            transform = new TranslateTransform();
            button.RenderTransform = transform;
        }

        var down = new DoubleAnimation(2, TimeSpan.FromMilliseconds(35));
        var up = new DoubleAnimation(0, TimeSpan.FromMilliseconds(75))
        {
            BeginTime = TimeSpan.FromMilliseconds(45),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        var storyboard = new Storyboard();
        storyboard.Children.Add(down);
        storyboard.Children.Add(up);
        Storyboard.SetTarget(down, transform);
        Storyboard.SetTargetProperty(down, new PropertyPath(TranslateTransform.YProperty));
        Storyboard.SetTarget(up, transform);
        Storyboard.SetTargetProperty(up, new PropertyPath(TranslateTransform.YProperty));
        storyboard.Begin();
    }

    private sealed record HistoryListItem(string Expression, double Result, string Display)
    {
        public override string ToString() => Display;
    }
}
