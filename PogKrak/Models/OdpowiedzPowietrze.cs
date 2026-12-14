using System.Text.Json.Serialization;

namespace PogKrak.Models;

// Odpowiedź z Open-Meteo Air Quality API dla Krakowa (50.06, 19.94):
// https://air-quality-api.open-meteo.com/v1/air-quality?latitude=50.06&longitude=19.94&current=pm10,pm2_5,european_aqi,uv_index&timezone=Europe/Warsaw
public record OdpowiedzPowietrze(
    [property: JsonPropertyName("current")] PowietrzeTeraz? Teraz);

public record PowietrzeTeraz(
    [property: JsonPropertyName("time")] string? Czas,
    [property: JsonPropertyName("pm10")] double? Pm10,
    [property: JsonPropertyName("pm2_5")] double? Pm25,
    [property: JsonPropertyName("european_aqi")] double? Indeks,
    [property: JsonPropertyName("uv_index")] double? Uv);
