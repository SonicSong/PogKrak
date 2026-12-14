using Microsoft.Extensions.Logging;
using PogKrak.Services;
using PogKrak.ViewModels;

namespace PogKrak;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiMaps()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton<PowietrzeSerwis>();
        builder.Services.AddSingleton<PogodaSerwis>();
        builder.Services.AddSingleton<GlownaViewModel>();
        builder.Services.AddSingleton<MainPage>();
        builder.Services.AddSingleton<KrakowMapService>();
        builder.Services.AddSingleton<Views.MapaPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}