using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.Views.Behaviors;

public sealed class CalculatorKeyAnimationBehavior : Behavior<Button>
{
    private IHapticService? hapticService;

    protected override void OnAttachedTo(Button bindable)
    {
        base.OnAttachedTo(bindable);
        hapticService = Application.Current?.Handler?.MauiContext?.Services.GetService<IHapticService>()
            ?? new HapticService();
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
        await button.TranslateTo(0, 3, 35, Easing.CubicOut);
        await button.TranslateTo(0, 0, 70, Easing.CubicOut);
    }
}
