using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.Views.Behaviors;

/// <summary>
/// Shakes the attached view left-right when the bound TriggerTick integer
/// increments, and fires a heavy haptic. Used by the LCD result label to
/// signal an error event without blocking input.
/// </summary>
public sealed class ShakeBehavior : Behavior<VisualElement>
{
    public static readonly BindableProperty TriggerTickProperty = BindableProperty.Create(
        nameof(TriggerTick),
        typeof(int),
        typeof(ShakeBehavior),
        defaultValue: 0,
        propertyChanged: OnTriggerChanged);

    public int TriggerTick
    {
        get => (int)GetValue(TriggerTickProperty);
        set => SetValue(TriggerTickProperty, value);
    }

    private VisualElement? attached;
    private IHapticService? haptic;
    private ISoundService? sound;
    private IMotionSettings? motion;

    protected override void OnAttachedTo(VisualElement bindable)
    {
        base.OnAttachedTo(bindable);
        attached = bindable;
        haptic = Application.Current?.Handler?.MauiContext?.Services.GetService<IHapticService>();
        sound = Application.Current?.Handler?.MauiContext?.Services.GetService<ISoundService>();
        motion = Application.Current?.Handler?.MauiContext?.Services.GetService<IMotionSettings>();
    }

    protected override void OnDetachingFrom(VisualElement bindable)
    {
        attached = null;
        haptic = null;
        sound = null;
        motion = null;
        base.OnDetachingFrom(bindable);
    }

    private static void OnTriggerChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not ShakeBehavior self || self.attached is null)
        {
            return;
        }
        if ((int)newValue == 0 || Equals(oldValue, newValue))
        {
            return;
        }
        self.haptic?.Heavy();
        self.sound?.Error();
        if (self.motion?.ReduceMotion == true)
        {
            return;
        }
        _ = ShakeAsync(self.attached);
    }

    private static async Task ShakeAsync(VisualElement view)
    {
        try
        {
            // 결과 정렬용 TranslationX/Y(rest)를 기준으로 흔들고 rest로 복귀한다(0,0이 아니라).
            // 그래야 에러 흔들기 후에도 결과 우측 정렬·수직 위치가 유지된다.
            var restX = view.TranslationX;
            var restY = view.TranslationY;
            await view.TranslateTo(restX - 6, restY, 20, Easing.CubicOut);
            await view.TranslateTo(restX + 6, restY, 25, Easing.CubicInOut);
            await view.TranslateTo(restX - 4, restY, 20, Easing.CubicInOut);
            await view.TranslateTo(restX, restY, 20, Easing.CubicIn);
        }
        catch
        {
            // animation interruption non-fatal
        }
    }
}
