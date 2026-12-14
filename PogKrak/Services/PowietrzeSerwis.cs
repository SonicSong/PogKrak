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

    public Task<OdpowiedzPowietrze?> PobierzAsync(
        double szerokosc = 50.06,
        double dlugosc = 19.94,
        CancellationToken cancellationToken = default)
    {
        string lat = szerokosc.ToString(CultureInfo.InvariantCulture);
        string lon = dlugosc.ToString(CultureInfo.InvariantCulture);

        return _http.GetFromJsonAsync<OdpowiedzPowietrze>(
            $"v1/air-quality?latitude={lat}&longitude={lon}&current=pm10,pm2_5,european_aqi,uv_index&timezone=Europe/Warsaw",
            cancellationToken);
    }

    public async Task<WynikPowietrzaObszaru> PobierzDlaObszaruAsync(
        ObszarKrakowa obszar,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(obszar))
            throw new ArgumentOutOfRangeException(nameof(obszar), obszar, "Nieznany obszar Krakowa.");

        var lokalizacje = obszar == ObszarKrakowa.CalyKrakow
            ? KatalogDzielnicKrakowa.Wszystkie
            : KatalogDzielnicKrakowa.Wszystkie.Where(dzielnica => dzielnica.Obszar == obszar).ToArray();

        var odpowiedzi = await Task.WhenAll(lokalizacje.Select(async lokalizacja =>
        {
            try
            {
                var odpowiedz = await PobierzAsync(lokalizacja.Szerokosc, lokalizacja.Dlugosc, cancellationToken);
                return (Lokalizacja: lokalizacja, Odczyt: odpowiedz?.Teraz, Blad: (Exception?)null);
            }
            catch (HttpRequestException ex)
            {
                return (Lokalizacja: lokalizacja, Odczyt: (PowietrzeTeraz?)null, Blad: ex);
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                return (Lokalizacja: lokalizacja, Odczyt: (PowietrzeTeraz?)null, Blad: ex);
            }
        }));

        var punkty = odpowiedzi
            .Where(odpowiedz => MaDane(odpowiedz.Odczyt))
            .Select(odpowiedz => new PunktModelowyPowietrza(
                odpowiedz.Lokalizacja.Nazwa,
                odpowiedz.Lokalizacja.Szerokosc,
                odpowiedz.Lokalizacja.Dlugosc,
                odpowiedz.Odczyt!))
            .ToArray();

        if (punkty.Length == 0)
        {
            var blad = odpowiedzi.FirstOrDefault(odpowiedz => odpowiedz.Blad is not null).Blad;
            if (blad is not null)
                throw blad;

            return new WynikPowietrzaObszaru(
                obszar,
                KatalogDzielnicKrakowa.NazwaObszaru(obszar),
                null,
                punkty,
                $"Brak dostępnych danych o jakości powietrza dla: {KatalogDzielnicKrakowa.NazwaObszaru(obszar)}.");
        }

        var srednia = ObliczSrednia(punkty.Select(punkt => punkt.Odczyt));
        return new WynikPowietrzaObszaru(
            obszar,
            KatalogDzielnicKrakowa.NazwaObszaru(obszar),
            srednia,
            punkty,
            null);
    }

    private static bool MaDane(PowietrzeTeraz? odczyt) =>
        odczyt is not null &&
        (odczyt.Pm10.HasValue || odczyt.Pm25.HasValue || odczyt.Indeks.HasValue || odczyt.Uv.HasValue);

    private static PowietrzeTeraz ObliczSrednia(IEnumerable<PowietrzeTeraz> odczyty)
    {
        var lista = odczyty.ToArray();
        return new PowietrzeTeraz(
            lista.Select(odczyt => odczyt.Czas).FirstOrDefault(czas => !string.IsNullOrWhiteSpace(czas)),
            Srednia(lista.Select(odczyt => odczyt.Pm10)),
            Srednia(lista.Select(odczyt => odczyt.Pm25)),
            Srednia(lista.Select(odczyt => odczyt.Indeks)),
            Srednia(lista.Select(odczyt => odczyt.Uv)));
    }

    private static double? Srednia(IEnumerable<double?> wartosci)
    {
        var dostepne = wartosci
            .Where(wartosc => wartosc.HasValue && double.IsFinite(wartosc.Value))
            .Select(wartosc => wartosc!.Value)
            .ToArray();

        return dostepne.Length == 0 ? null : dostepne.Average();
    }
}
