using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Pages;

public partial class ProgrammerPage : ContentPage
{
    public ProgrammerPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetService<ProgrammerViewModel>()
            ?? throw new InvalidOperationException("ProgrammerViewModel is not registered in the MAUI service provider.");
    }
}
