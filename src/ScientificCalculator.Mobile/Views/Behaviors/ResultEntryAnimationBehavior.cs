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
            // 레이아웃이 설정한 정렬용 TranslationX(수평)와 TranslationY(수직 중앙 정렬)를 보존한다.
            // 0,0으로 복귀하면 결과 우측 정렬·수직 위치가 지워지므로 rest 값으로 복귀한다.
            var restX = view.TranslationX;
            var restY = view.TranslationY;
            view.TranslationY = restY - 8;
            view.Opacity = 0.4;
            await Task.WhenAll(
                view.TranslateTo(restX, restY, 120, Easing.CubicOut),
                view.FadeTo(1.0, 120, Easing.CubicOut));
        }
        catch
        {
            // animation interruption non-fatal
        }
    }
}
