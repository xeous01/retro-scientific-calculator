using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.Views.Behaviors;

/// <summary>
/// Slides + fades the attached view on each TriggerTick increment, used to
/// signal that a fresh result has just landed in the LCD result label.
/// Honors IMotionSettings.ReduceMotion.
/// </summary>
public sealed class ResultEntryAnimationBehavior : Behavior<VisualElement>
{
    public static readonly BindableProperty TriggerTickProperty = BindableProperty.Create(
        nameof(TriggerTick),
        typeof(int),
        typeof(ResultEntryAnimationBehavior),
        defaultValue: 0,
        propertyChanged: OnTriggerChanged);

    public int TriggerTick
    {
        get => (int)GetValue(TriggerTickProperty);
        set => SetValue(TriggerTickProperty, value);
    }

    private VisualElement? attached;
    private IMotionSettings? motion;

    protected override void OnAttachedTo(VisualElement bindable)
    {
        base.OnAttachedTo(bindable);
        attached = bindable;
        motion = Application.Current?.Handler?.MauiContext?.Services.GetService<IMotionSettings>();
    }

    protected override void OnDetachingFrom(VisualElement bindable)
    {
        attached = null;
        motion = null;
        base.OnDetachingFrom(bindable);
    }

    private static void OnTriggerChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not ResultEntryAnimationBehavior self || self.attached is null)
        {
            return;
        }
        if ((int)newValue == 0 || Equals(oldValue, newValue))
        {
            return;
        }
        if (self.motion?.ReduceMotion == true)
        {
            return;
        }
        _ = PlayAsync(self.attached);
    }

    private static async Task PlayAsync(VisualElement view)
    {
        try
        {
            view.TranslationY = -8;
            view.Opacity = 0.4;
            await Task.WhenAll(
                view.TranslateTo(0, 0, 120, Easing.CubicOut),
                view.FadeTo(1.0, 120, Easing.CubicOut));
        }
        catch
        {
            // animation interruption non-fatal
        }
    }
}
