using System.Globalization;
using System.Net.Http.Json;
using PogKrak.Models;

namespace PogKrak.Services;

public class PogodaSerwis
{
    private readonly HttpClient _http = new()
    {
        BaseAddress = new Uri("https://api.open-meteo.com/"),
        Timeout = TimeSpan.FromSeconds(10),
    };

    public Task<OdpowiedzPogoda?> PobierzAsync(
        double szerokosc = 50.06,
        double dlugosc = 19.94,
        CancellationToken cancellationToken = default)
    {
        string lat = szerokosc.ToString(CultureInfo.InvariantCulture);
        string lon = dlugosc.ToString(CultureInfo.InvariantCulture);

        return _http.GetFromJsonAsync<OdpowiedzPogoda>(
            $"v1/forecast?latitude={lat}&longitude={lon}&current=temperature_2m,wind_speed_10m&hourly=temperature_2m,wind_speed_10m&forecast_days=1&timezone=Europe/Warsaw",
            cancellationToken);
    }
}
