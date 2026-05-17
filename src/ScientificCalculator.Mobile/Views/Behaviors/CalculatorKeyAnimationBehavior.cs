using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.Views.Behaviors;

public sealed class CalculatorKeyAnimationBehavior : Behavior<Button>
{
    private IHapticService? hapticService;
    private ISoundService? soundService;
    private IMotionSettings? motionSettings;

    protected override void OnAttachedTo(Button bindable)
    {
        base.OnAttachedTo(bindable);
        hapticService = Application.Current?.Handler?.MauiContext?.Services.GetService<IHapticService>()
            ?? new HapticService();
        soundService = Application.Current?.Handler?.MauiContext?.Services.GetService<ISoundService>();
        motionSettings = Application.Current?.Handler?.MauiContext?.Services.GetService<IMotionSettings>();
        bindable.Clicked += OnClicked;
    }

    protected override void OnDetachingFrom(Button bindable)
    {
        bindable.Clicked -= OnClicked;
        base.OnDetachingFrom(bindable);
    }

    private async void OnClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button)
        {
            return;
        }

        hapticService?.Light();
        soundService?.Click();
        if (motionSettings?.ReduceMotion == true)
        {
            return;
        }
        await button.TranslateTo(0, 1, 28, Easing.CubicOut);
        await button.TranslateTo(0, 0, 82, Easing.CubicOut);
    }
}
