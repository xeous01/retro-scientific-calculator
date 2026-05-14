namespace ScientificCalculator.Mobile.Views.Behaviors;

/// <summary>
/// Briefly glows a Label (scale + opacity pulse) the moment its IsActive
/// flag transitions from false to true. Used by the LCD "M" memo indicator.
/// </summary>
public sealed class IndicatorGlowBehavior : Behavior<Label>
{
    public static readonly BindableProperty IsActiveProperty = BindableProperty.Create(
        nameof(IsActive),
        typeof(bool),
        typeof(IndicatorGlowBehavior),
        defaultValue: false,
        propertyChanged: OnIsActiveChanged);

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    private Label? attached;
    private bool lastActive;

    protected override void OnAttachedTo(Label bindable)
    {
        base.OnAttachedTo(bindable);
        attached = bindable;
        lastActive = IsActive;
    }

    protected override void OnDetachingFrom(Label bindable)
    {
        attached = null;
        base.OnDetachingFrom(bindable);
    }

    private static void OnIsActiveChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not IndicatorGlowBehavior self || self.attached is null)
        {
            return;
        }

        var nowActive = (bool)newValue;
        if (nowActive && !self.lastActive)
        {
            _ = self.PulseAsync(self.attached);
        }
        self.lastActive = nowActive;
    }

    private async Task PulseAsync(Label label)
    {
        try
        {
            await Task.WhenAll(
                label.ScaleTo(1.25, 90, Easing.CubicOut),
                label.FadeTo(1.0, 90, Easing.CubicOut));
            await Task.WhenAll(
                label.ScaleTo(1.0, 110, Easing.CubicIn),
                label.FadeTo(0.85, 110, Easing.CubicIn));
        }
        catch
        {
            // animation interruption is non-fatal
        }
    }
}
