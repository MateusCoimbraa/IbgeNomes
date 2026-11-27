using IbgeNomes.Views;

namespace IbgeNomes;

public partial class App : Application
{
    private readonly IServiceProvider _services;

    public App(IServiceProvider services)
    {
        InitializeComponent();
        _services = services;
    }

    protected override Window CreateWindow(IActivationState? activationState) =>
        new Window(new NavigationPage(_services.GetRequiredService<MainPage>()));
}
