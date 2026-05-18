using Calculator.Core;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.Services;
using ScientificCalculator.Mobile.ViewModels;
using System.ComponentModel;

namespace ScientificCalculator.Mobile;

public partial class MainPage : ContentPage
{
    private MainViewModel ViewModel => (MainViewModel)BindingContext;

    private const string CoachmarkDismissedKey = "ui.coachmark.dismissed";

    public IAsyncRelayCommand<StandardHistoryEntry?>? EditHistoryNoteCommand =>
        (BindingContext as MainViewModel)?.EditHistoryNoteCommand;

    public IRelayCommand<StandardHistoryEntry?>? DeleteHistoryEntryCommand =>
        (BindingContext as MainViewModel)?.DeleteHistoryEntryCommand;

    public IRelayCommand<StandardHistoryEntry?>? UseHistoryEntryCommand =>
        (BindingContext as MainViewModel)?.UseHistoryEntryCommand;

    public MainPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetService<MainViewModel>()
            ?? throw new InvalidOperationException("MainViewModel is not registered in the MAUI service provider.");
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        ViewModel.ConfigureCoachmark(
            initiallyVisible: !Preferences.Default.Get(CoachmarkDismissedKey, false),
            onDismissed: () => Preferences.Default.Set(CoachmarkDismissedKey, true));
        _ = ViewModel.LoadHistoryAsync();
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        OnPropertyChanged(nameof(EditHistoryNoteCommand));
        OnPropertyChanged(nameof(DeleteHistoryEntryCommand));
        OnPropertyChanged(nameof(UseHistoryEntryCommand));
    }

    protected override bool OnBackButtonPressed()
    {
        return ViewModel.TryHandleBackNavigation() || base.OnBackButtonPressed();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        ViewModel.SetIsLandscape(width > height);
        // sw600dp threshold (~600 device-independent pixels). MAUI uses dp directly here.
        ViewModel.SetIsLargeScreen(Math.Min(width, height) >= 600);
    }

    private void OnExpressionEntryFocused(object sender, FocusEventArgs e)
    {
        ViewModel.BeginExpressionEditing();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.ExpressionUnfocusRequestTick))
        {
            ExpressionEntry.Unfocus();
        }
    }
}
