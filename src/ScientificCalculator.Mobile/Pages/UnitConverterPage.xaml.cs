using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Pages;

public partial class UnitConverterPage : ContentPage
{
    public UnitConverterPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetService<UnitConverterViewModel>()
            ?? throw new InvalidOperationException("UnitConverterViewModel is not registered in the MAUI service provider.");
    }
}
