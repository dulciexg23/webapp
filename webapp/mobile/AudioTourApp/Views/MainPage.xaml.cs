using AudioTourApp.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace AudioTourApp.Views;

public partial class MainPage : ContentPage
{
    private MainViewModel? _vm;

    public MainPage()
    {
        try
        {
            InitializeComponent();
        }
        catch (Exception ex)
        {
            Content = new ScrollView
            {
                Content = new VerticalStackLayout
                {
                    Padding = new Thickness(16, 40, 16, 16),
                    Spacing = 8,
                        Children =
                        {
                        new Label { Text = "Lỗi khởi tạo MainPage", FontAttributes = FontAttributes.Bold, TextColor = Colors.DarkRed },
                        new Label { Text = ex.ToString(), FontSize = 12, TextColor = Colors.Black },
                    },
                },
            };
        }
    }

    public MainPage(MainViewModel vm)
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

    private async void OnHomeClicked(object sender, EventArgs e)
    {
        if (Shell.Current is not null)
            await Shell.Current.GoToAsync("//MainPage");
    }

    private async void OnHistoryClicked(object sender, EventArgs e)
    {
        if (Shell.Current is not null)
            await Shell.Current.GoToAsync("//HistoryPage");
    }

    private async void OnSettingsClicked(object sender, EventArgs e)
    {
        if (Shell.Current is not null)
            await Shell.Current.GoToAsync("//SettingsPage");
    }

    private async void OnQrClicked(object sender, EventArgs e)
    {
        if (_vm is null)
            return;

        await _vm.ScanQrCodeAsync();
    }
}
