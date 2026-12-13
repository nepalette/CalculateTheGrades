using StudyProgress.AndroidApp.Services;

namespace StudyProgress.AndroidApp;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var services = activationState?.Context?.Services
            ?? IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("Service provider is not available.");

        var state = services.GetRequiredService<AppStateService>();
        var window = new Window(new NavigationPage(new MainPage(state)));

#if WINDOWS || MACCATALYST
        window.Width = 400;
        window.Height = 880;
        window.MinimumWidth = 320;
        window.MinimumHeight = 560;
#endif

        return window;
    }
}