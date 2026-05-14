using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.Services;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile;

public partial class MainPage : ContentPage
{
    private MainViewModel ViewModel => (MainViewModel)BindingContext;

    public MainPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetService<MainViewModel>()
            ?? throw new InvalidOperationException("MainViewModel is not registered in the MAUI service provider.");
        _ = ViewModel.LoadHistoryAsync();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        ViewModel.SetIsLandscape(width > height);
    }
}
