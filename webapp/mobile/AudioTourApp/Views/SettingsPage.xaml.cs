using AudioTourApp.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace AudioTourApp.Views;

public partial class SettingsPage : ContentPage
{
    private MainViewModel? _vm;

    public SettingsPage()
    {
        InitializeComponent();
    }

    public SettingsPage(MainViewModel vm)
    {
        InitializeComponent();
        AttachViewModel(vm);
    }

    private void AttachViewModel(MainViewModel vm)
    {
        _vm = vm;
        BindingContext = vm;
    }

    private void EnsureViewModel()
    {
        if (_vm is not null)
            return;

        var services = Handler?.MauiContext?.Services ?? IPlatformApplication.Current?.Services;
        var vm = services?.GetService<MainViewModel>();
        if (vm is not null)
            AttachViewModel(vm);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        EnsureViewModel();

        if (_vm is null)
            return;

        await _vm.InitializeAsync();
    }
}
