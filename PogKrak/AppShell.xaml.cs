using Microsoft.Extensions.DependencyInjection;

namespace PogKrak;

public partial class AppShell : Shell
{
    public AppShell(IServiceProvider services)
    {
        InitializeComponent();

        StronaGlownaTab.ContentTemplate = new DataTemplate(
            () => services.GetRequiredService<MainPage>());
        MapaTab.ContentTemplate = new DataTemplate(
            () => services.GetRequiredService<Views.MapaPage>());
    }
}