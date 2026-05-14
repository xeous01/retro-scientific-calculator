using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Pages;

public partial class GraphPage : ContentPage
{
    private GraphViewModel ViewModel => (GraphViewModel)BindingContext;
    private bool disposed;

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

    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e) { if (e.StatusType == GestureStatus.Completed) ViewModel.Pan(e.TotalX, e.TotalY); }

    private void OnPinchUpdated(object? sender, PinchGestureUpdatedEventArgs e) { if (e.Status == GestureStatus.Completed) ViewModel.Zoom(e.Scale); }

    private void OnCanvasStartInteraction(object? sender, TouchEventArgs e) => Trace(e);

    private void OnCanvasDragInteraction(object? sender, TouchEventArgs e) => Trace(e);

    private void OnCanvasEndInteraction(object? sender, TouchEventArgs e) => Trace(e);

    private void Trace(TouchEventArgs e) { if (e.Touches.Length > 0) ViewModel.Trace(e.Touches[0].X, e.Touches[0].Y); }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(GraphViewModel.Series) or nameof(GraphViewModel.Viewport))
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
