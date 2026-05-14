using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Pages;

public partial class GraphPage : ContentPage
{
    private GraphViewModel ViewModel => (GraphViewModel)BindingContext;

    public GraphPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetService<GraphViewModel>()
            ?? throw new InvalidOperationException("GraphViewModel is not registered in the MAUI service provider.");
        GraphCanvas.Drawable = new GraphDrawable(ViewModel);
        ViewModel.PropertyChanged += (_, args) => { if (args.PropertyName is nameof(GraphViewModel.Series) or nameof(GraphViewModel.Viewport)) GraphCanvas.Invalidate(); };
        ViewModel.RedrawRequested += (_, _) => GraphCanvas.Invalidate();
    }

    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e) { if (e.StatusType == GestureStatus.Completed) ViewModel.Pan(e.TotalX, e.TotalY); }

    private void OnPinchUpdated(object? sender, PinchGestureUpdatedEventArgs e) { if (e.Status == GestureStatus.Completed) ViewModel.Zoom(e.Scale); }

    private void OnCanvasStartInteraction(object? sender, TouchEventArgs e) => Trace(e);

    private void OnCanvasDragInteraction(object? sender, TouchEventArgs e) => Trace(e);

    private void OnCanvasEndInteraction(object? sender, TouchEventArgs e) => Trace(e);

    private void Trace(TouchEventArgs e) { if (e.Touches.Length > 0) ViewModel.Trace(e.Touches[0].X, e.Touches[0].Y); }
}
