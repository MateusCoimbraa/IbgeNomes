using IbgeNomes.Services;
using IbgeNomes.ViewModels;
using IbgeNomes.Views;

namespace IbgeNomes;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        // Camada de serviços: um HttpClient por serviço, com timeout curto.
        builder.Services.AddHttpClient<IbgeLocalidadesService>(c => c.Timeout = TimeSpan.FromSeconds(20));
        builder.Services.AddHttpClient<IbgeNomesService>(c => c.Timeout = TimeSpan.FromSeconds(20));

        // Camada de apresentação.
        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddTransient<MainPage>();

        return builder.Build();
    }
}
