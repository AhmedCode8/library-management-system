namespace LibraryManagementSystem.MauiUI;

public partial class App : Application
{
    private readonly IServiceProvider _serviceProvider;

    public App(IServiceProvider serviceProvider)
    {
        // Load App.xaml resources (Colors.xaml & Styles.xaml) BEFORE resolving AppShell
        InitializeComponent();

        // Keep light calm theme consistent on Windows desktop
        UserAppTheme = AppTheme.Light;
        _serviceProvider = serviceProvider;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var appShell = _serviceProvider.GetRequiredService<AppShell>();

        return new Window(appShell)
        {
            Title = "Library Management System - MAUI Test Workbench",
            Width = 1320,
            Height = 840,
            MinimumWidth = 1040,
            MinimumHeight = 680
        };
    }
}
