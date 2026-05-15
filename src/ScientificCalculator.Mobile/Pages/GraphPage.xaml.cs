using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Pages;

public partial class GraphPage : ContentPage
{
    private GraphViewModel ViewModel => (GraphViewModel)BindingContext;
    private bool disposed;
    private Point? lastMultiTouchCenter;

    public GraphPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetService<GraphViewModel>()
            ?? throw new InvalidOperationException("GraphViewModel is not registered in the MAUI service provider.");
        GraphCanvas.Drawable = new GraphDrawable(ViewModel);
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        ViewModel.RedrawRequested += OnViewModelRedrawRequested;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        DisposeViewModel();
    }

    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (ViewModel.IsMoveMode && e.StatusType == GestureStatus.Completed)
        {
            ViewModel.Pan(e.TotalX, e.TotalY);
        }
    }

    private void OnPinchUpdated(object? sender, PinchGestureUpdatedEventArgs e)
    {
        if (e.Status == GestureStatus.Completed)
        {
            ViewModel.ZoomAt(e.ScaleOrigin.X * GraphCanvas.Width, e.ScaleOrigin.Y * GraphCanvas.Height, e.Scale);
        }
    }

    private void OnCanvasStartInteraction(object? sender, TouchEventArgs e)
    {
        lastMultiTouchCenter = GetTouchCenter(e);
        Trace(e, isStart: true);
    }

    private void OnCanvasTapped(object? sender, TappedEventArgs e)
    {
        if (ViewModel.IsMoveMode)
        {
            return;
        }

        var position = e.GetPosition(GraphCanvas);
        if (position is not null)
        {
            ViewModel.StartTrace(position.Value.X, position.Value.Y);
        }
    }

    private void OnCanvasDragInteraction(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length >= 2)
        {
            var center = GetTouchCenter(e);
            if (center is not null && lastMultiTouchCenter is not null)
            {
                ViewModel.Pan(center.Value.X - lastMultiTouchCenter.Value.X, center.Value.Y - lastMultiTouchCenter.Value.Y);
            }

            lastMultiTouchCenter = center;
            return;
        }

        Trace(e, isStart: false);
    }

    private void OnCanvasEndInteraction(object? sender, TouchEventArgs e)
    {
        lastMultiTouchCenter = null;
        Trace(e, isStart: false);
    }

    private void Trace(TouchEventArgs e, bool isStart)
    {
        if (ViewModel.IsMoveMode || e.Touches.Length != 1)
        {
            return;
        }

        if (isStart)
        {
            ViewModel.StartTrace(e.Touches[0].X, e.Touches[0].Y);
        }
        else
        {
            ViewModel.DragTrace(e.Touches[0].X, e.Touches[0].Y);
        }
    }

    private static Point? GetTouchCenter(TouchEventArgs e)
    {
        if (e.Touches.Length < 2)
        {
            return null;
        }

        return new Point(e.Touches.Average(point => point.X), e.Touches.Average(point => point.Y));
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(GraphViewModel.Series)
            or nameof(GraphViewModel.Viewport)
            or nameof(GraphViewModel.IsTraceVisible)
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

    private void DisposeViewModel()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        ViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        ViewModel.RedrawRequested -= OnViewModelRedrawRequested;
        ViewModel.Dispose();
    }
}
