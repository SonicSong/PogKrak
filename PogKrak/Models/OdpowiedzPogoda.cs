using System.Text.Json.Serialization;

namespace PogKrak.Models;

// Odpowiedź z Open-Meteo Forecast API dla Krakowa (50.06, 19.94):
// https://api.open-meteo.com/v1/forecast?latitude=50.06&longitude=19.94&current=temperature_2m,wind_speed_10m&hourly=temperature_2m,wind_speed_10m&forecast_days=1&timezone=Europe/Warsaw
public record OdpowiedzPogoda(
    [property: JsonPropertyName("current")] PogodaTeraz? Teraz,
    [property: JsonPropertyName("hourly")] PogodaGodzinowo? Godzinowo);

public record PogodaTeraz(
    [property: JsonPropertyName("time")] string? Czas,
    [property: JsonPropertyName("temperature_2m")] double? Temperatura,
    [property: JsonPropertyName("wind_speed_10m")] double? Wiatr);

// Czas[i] odpowiada Temperatura[i] oraz Wiatr[i]
public record PogodaGodzinowo(
    [property: JsonPropertyName("time")] List<string>? Czas,
    [property: JsonPropertyName("temperature_2m")] List<double?>? Temperatura,
    [property: JsonPropertyName("wind_speed_10m")] List<double?>? Wiatr);
