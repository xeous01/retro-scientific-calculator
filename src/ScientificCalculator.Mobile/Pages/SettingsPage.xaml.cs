using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Pages;

public partial class SettingsPage : ContentPage
{
    public SettingsPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetService<SettingsViewModel>()
            ?? throw new InvalidOperationException("SettingsViewModel is not registered in the MAUI service provider.");
    }
}
