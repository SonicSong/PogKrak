using System.Globalization;
using System.Net.Http.Json;
using PogKrak.Models;

namespace PogKrak.Services;

public class PowietrzeSerwis
{
    private readonly HttpClient _http = new()
    {
        BaseAddress = new Uri("https://air-quality-api.open-meteo.com/"),
        Timeout = TimeSpan.FromSeconds(10),
    };

    public Task<OdpowiedzPowietrze?> PobierzAsync(double szerokosc = 50.06, double dlugosc = 19.94)
    {
        string lat = szerokosc.ToString(CultureInfo.InvariantCulture);
        string lon = dlugosc.ToString(CultureInfo.InvariantCulture);

        return _http.GetFromJsonAsync<OdpowiedzPowietrze>(
            $"v1/air-quality?latitude={lat}&longitude={lon}&current=pm10,pm2_5,european_aqi,uv_index&timezone=Europe/Warsaw");
    }
}
