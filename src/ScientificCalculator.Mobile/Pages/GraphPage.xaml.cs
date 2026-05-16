using Calculator.Core;
using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Pages;

public partial class GraphPage : ContentPage
{
    private GraphViewModel ViewModel => (GraphViewModel)BindingContext;
    private bool disposed;
    private Point? lastSingleTouch;
    private Point? pinchStartCenter;
    private double? pinchStartDistance;
    private GraphViewport? pinchStartViewport;

    public GraphPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetService<GraphViewModel>()
            ?? throw new InvalidOperationException("GraphViewModel is not registered in the MAUI service provider.");
        GraphCanvas.Drawable = new GraphDrawable(ViewModel);
        GraphCanvas.SizeChanged += OnGraphCanvasSizeChanged;
#if ANDROID
        GraphCanvas.HandlerChanged += OnGraphCanvasHandlerChanged;
#endif
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        ViewModel.RedrawRequested += OnViewModelRedrawRequested;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        DisposeViewModel();
    }

    private void OnCanvasStartInteraction(object? sender, TouchEventArgs e)
    {
        SetGraphTouchActive(true);
        ViewModel.Resize(GraphCanvas.Width, GraphCanvas.Height);

        if (e.Touches.Length >= 2)
        {
            StartPinch(GetTouchCenter(e), GetTouchDistance(e));
            return;
        }

        if (e.Touches.Length != 1)
        {
            return;
        }

        lastSingleTouch = e.Touches[0];
    }

    private void OnCanvasDragInteraction(object? sender, TouchEventArgs e)
    {
        ViewModel.Resize(GraphCanvas.Width, GraphCanvas.Height);
        if (e.Touches.Length >= 2)
        {
            var center = GetTouchCenter(e);
            var distance = GetTouchDistance(e);
            if (pinchStartCenter is null || pinchStartDistance is null || pinchStartViewport is null)
            {
                StartPinch(center, distance);
                return;
            }

            ApplyPinchZoom(distance);
            return;
        }

        ResetPinch();

        if (e.Touches.Length != 1)
        {
            return;
        }

        var touch = e.Touches[0];
        if (lastSingleTouch is not null)
        {
            ViewModel.Pan(touch.X - lastSingleTouch.Value.X, touch.Y - lastSingleTouch.Value.Y);
        }

        lastSingleTouch = touch;
    }

    private void OnCanvasEndInteraction(object? sender, TouchEventArgs e)
    {
        SetGraphTouchActive(false);
        lastSingleTouch = null;
        ResetPinch();
    }

    private static Point? GetTouchCenter(TouchEventArgs e)
    {
        if (e.Touches.Length < 2)
        {
            return null;
        }

        return new Point(e.Touches.Average(point => point.X), e.Touches.Average(point => point.Y));
    }

    private static double? GetTouchDistance(TouchEventArgs e)
    {
        if (e.Touches.Length < 2)
        {
            return null;
        }

        var dx = e.Touches[0].X - e.Touches[1].X;
        var dy = e.Touches[0].Y - e.Touches[1].Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private void StartPinch(Point? center, double? distance)
    {
        if (center is null || distance is null || distance <= 0)
        {
            return;
        }

        lastSingleTouch = null;
        pinchStartCenter = center;
        pinchStartDistance = distance;
        pinchStartViewport = ViewModel.Viewport;
    }

    private void ApplyPinchZoom(double? distance)
    {
        if (distance is null || distance <= 0 || pinchStartCenter is null || pinchStartDistance is null || pinchStartViewport is null)
        {
            return;
        }

        ViewModel.ZoomAtFromViewport(
            pinchStartViewport,
            pinchStartCenter.Value.X,
            pinchStartCenter.Value.Y,
            distance.Value / pinchStartDistance.Value);
    }

    private void ResetPinch()
    {
        pinchStartCenter = null;
        pinchStartDistance = null;
        pinchStartViewport = null;
    }

    private void SetGraphTouchActive(bool isActive)
    {
#if ANDROID
        if (GraphCanvas.Handler?.PlatformView is Android.Views.View canvasView)
        {
            canvasView.Parent?.RequestDisallowInterceptTouchEvent(isActive);
        }

        if (GraphScrollView.Handler?.PlatformView is Android.Views.View scrollView)
        {
            scrollView.Parent?.RequestDisallowInterceptTouchEvent(isActive);
        }
#endif
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(GraphViewModel.Series)
            or nameof(GraphViewModel.Viewport)
            or nameof(GraphViewModel.IsTraceVisible)
            or nameof(GraphViewModel.IsTraceOverlayEnabled)
            or nameof(GraphViewModel.TraceText)
            or nameof(GraphViewModel.TraceScreenX)
            or nameof(GraphViewModel.TraceScreenY))
        {
            GraphCanvas.Invalidate();
        }
    }

    private void OnViewModelRedrawRequested(object? sender, EventArgs args)
    {
        GraphCanvas.Invalidate();
    }

    private void OnGraphCanvasSizeChanged(object? sender, EventArgs args)
    {
        ViewModel.Resize(GraphCanvas.Width, GraphCanvas.Height);
        GraphCanvas.Invalidate();
    }

    private void DisposeViewModel()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
#if ANDROID
        GraphCanvas.HandlerChanged -= OnGraphCanvasHandlerChanged;
        if (GraphCanvas.Handler?.PlatformView is Android.Views.View canvasView)
        {
            canvasView.SetOnTouchListener(null);
        }
#endif
        GraphCanvas.SizeChanged -= OnGraphCanvasSizeChanged;
        ViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        ViewModel.RedrawRequested -= OnViewModelRedrawRequested;
        ViewModel.Dispose();
    }

#if ANDROID
    private void OnGraphCanvasHandlerChanged(object? sender, EventArgs e)
    {
        if (GraphCanvas.Handler?.PlatformView is Android.Views.View canvasView)
        {
            canvasView.SetOnTouchListener(new GraphCanvasTouchListener(this));
        }
    }

    private sealed class GraphCanvasTouchListener(GraphPage page) : Java.Lang.Object, Android.Views.View.IOnTouchListener
    {
        public bool OnTouch(Android.Views.View? view, Android.Views.MotionEvent? e)
        {
            if (view is null || e is null)
            {
                return false;
            }

            page.ResizeToCanvas();
            switch (e.ActionMasked)
            {
                case Android.Views.MotionEventActions.Down:
                case Android.Views.MotionEventActions.PointerDown:
                    view.Parent?.RequestDisallowInterceptTouchEvent(true);
                    page.StartAndroidTouch(e);
                    return true;
                case Android.Views.MotionEventActions.Move:
                    page.DragAndroidTouch(e);
                    return true;
                case Android.Views.MotionEventActions.Up:
                case Android.Views.MotionEventActions.PointerUp:
                case Android.Views.MotionEventActions.Cancel:
                    view.Parent?.RequestDisallowInterceptTouchEvent(false);
                    page.EndAndroidTouch();
                    return true;
                default:
                    return true;
            }
        }
    }

    private void StartAndroidTouch(Android.Views.MotionEvent e)
    {
        if (e.PointerCount >= 2)
        {
            StartPinch(GetAndroidTouchCenter(e), GetAndroidTouchDistance(e));
            return;
        }

        var touch = GetAndroidTouchPoint(e, 0);
        lastSingleTouch = touch;
    }

    private void DragAndroidTouch(Android.Views.MotionEvent e)
    {
        if (e.PointerCount >= 2)
        {
            var center = GetAndroidTouchCenter(e);
            var distance = GetAndroidTouchDistance(e);
            if (pinchStartCenter is null || pinchStartDistance is null || pinchStartViewport is null)
            {
                StartPinch(center, distance);
                return;
            }

            ApplyPinchZoom(distance);
            return;
        }

        var touch = GetAndroidTouchPoint(e, 0);
        if (lastSingleTouch is not null)
        {
            ViewModel.Pan(touch.X - lastSingleTouch.Value.X, touch.Y - lastSingleTouch.Value.Y);
        }

        lastSingleTouch = touch;
    }

    private void EndAndroidTouch()
    {
        lastSingleTouch = null;
        ResetPinch();
    }

    private void ResizeToCanvas()
    {
        ViewModel.Resize(GraphCanvas.Width, GraphCanvas.Height);
    }

    private Point? GetAndroidTouchCenter(Android.Views.MotionEvent e)
    {
        if (e.PointerCount < 2)
        {
            return null;
        }

        var first = GetAndroidTouchPoint(e, 0);
        var second = GetAndroidTouchPoint(e, 1);
        return new Point((first.X + second.X) / 2d, (first.Y + second.Y) / 2d);
    }

    private double? GetAndroidTouchDistance(Android.Views.MotionEvent e)
    {
        if (e.PointerCount < 2)
        {
            return null;
        }

        var first = GetAndroidTouchPoint(e, 0);
        var second = GetAndroidTouchPoint(e, 1);
        var dx = first.X - second.X;
        var dy = first.Y - second.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private Point GetAndroidTouchPoint(Android.Views.MotionEvent e, int pointerIndex)
    {
        var x = e.GetX(pointerIndex);
        var y = e.GetY(pointerIndex);
        if (GraphCanvas.Handler?.PlatformView is Android.Views.View canvasView
            && canvasView.Width > 0
            && canvasView.Height > 0
            && GraphCanvas.Width > 0
            && GraphCanvas.Height > 0)
        {
            x *= (float)(GraphCanvas.Width / canvasView.Width);
            y *= (float)(GraphCanvas.Height / canvasView.Height);
        }

        return new Point(x, y);
    }
#endif
}
