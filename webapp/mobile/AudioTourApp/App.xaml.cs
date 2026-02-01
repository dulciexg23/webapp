namespace AudioTourApp;

public partial class App : Application
{
    private readonly Page _rootPage;

    public App()
    {
        _rootPage = CreateRootPage();
    }

    protected override Window CreateWindow(IActivationState? activationState)
        => new(_rootPage);

    private Page CreateRootPage()
    {
        try
        {
            InitializeComponent();
            return new AppShell();
        }
        catch (Exception ex)
        {
            return new ContentPage
            {
                Content = new ScrollView
                {
                    Content = new VerticalStackLayout
                    {
                        Padding = new Thickness(16, 48, 16, 16),
                        Spacing = 10,
                        Children =
                        {
                            new Label
                            {
                                Text = "Khoi tao ung dung that bai",
                                FontSize = 20,
                                FontAttributes = FontAttributes.Bold,
                                TextColor = Colors.DarkRed,
                            },
                            new Label
                            {
                                Text = ex.ToString(),
                                FontSize = 12,
                                TextColor = Colors.Black,
                            },
                        },
                    },
                },
            };
        }
    }
}
