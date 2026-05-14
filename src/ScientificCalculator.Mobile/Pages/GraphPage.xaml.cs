using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Pages;

public partial class GraphPage : ContentPage
{
    public GraphPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetService<GraphViewModel>()
            ?? new GraphViewModel();
    }
}
