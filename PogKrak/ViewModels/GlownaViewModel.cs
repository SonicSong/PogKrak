using System.Collections.ObjectModel;
using System.Globalization;
using System.Net;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PogKrak.Models;
using PogKrak.Services;

namespace PogKrak.ViewModels;

public partial class GlownaViewModel : ObservableObject
{
    private readonly PowietrzeSerwis _powietrzeSerwis;
    private readonly PogodaSerwis _pogodaSerwis;
    private bool _trwaPobieranie;

    public ObservableCollection<GodzinaPrognozy> PrognozaGodzinowa { get; } = new();

    // IsBusy steruje ActivityIndicatorem oraz blokadą przycisku "Odśwież"
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OdswiezCommand))]
    private bool _isBusy;

    // Osobne pole dla RefreshView (Część B z karty pracy): RefreshView sam ustawia IsRefreshing=true przed wywołaniem komendy
    [ObservableProperty]
    private bool _isRefreshing;

    // Surowe wartości z API (gotowe też do łatwego przekazania na stronę zespołu „Co to znaczy”)
    [ObservableProperty]
    private double? _temperatura;

    [ObservableProperty]
    private double? _wiatr;

    [ObservableProperty]
    private double? _pm10;

    [ObservableProperty]
    private double? _pm25;

    [ObservableProperty]
    private double? _indeksEuropejski;

    [ObservableProperty]
    private double? _indeksUv;

    // Sformatowane teksty do wyświetlenia na ekranie
    [ObservableProperty]
    private string _miastoTekst = "Kraków (50.06°N, 19.94°E)";

    [ObservableProperty]
    private string _ostatniaAktualizacja = "Oczekiwanie na pobranie danych…";

    [ObservableProperty]
    private string _temperaturaTekst = "— °C";

    [ObservableProperty]
    private string _wiatrTekst = "Wiatr: — km/h";

    [ObservableProperty]
    private string _pm10Tekst = "—";

    [ObservableProperty]
    private string _pm25Tekst = "—";

    [ObservableProperty]
    private string _indeksTekst = "—";

    [ObservableProperty]
    private string _uvTekst = "—";

    // Kolory i krótkie etykiety według progów (Część B)
    [ObservableProperty]
    private Color _kolorPm10 = ProgiJakosci.KolorBrakDanych;

    [ObservableProperty]
    private string _statusPm10 = "Brak danych";

    [ObservableProperty]
    private Color _kolorPm25 = ProgiJakosci.KolorBrakDanych;

    [ObservableProperty]
    private string _statusPm25 = "Brak danych";

    [ObservableProperty]
    private Color _kolorIndeksu = ProgiJakosci.KolorBrakDanych;

    [ObservableProperty]
    private string _statusIndeksu = "Brak danych";

    [ObservableProperty]
    private Color _kolorUv = ProgiJakosci.KolorBrakDanych;

    [ObservableProperty]
    private string _statusUv = "Brak danych";

    // Komunikat błędu widoczny także bezpośrednio na stronie
    [ObservableProperty]
    private string _komunikatBledu = "";

    [ObservableProperty]
    private bool _maBlad;

    public GlownaViewModel(PowietrzeSerwis powietrzeSerwis, PogodaSerwis pogodaSerwis)
    {
        _powietrzeSerwis = powietrzeSerwis;
        _pogodaSerwis = pogodaSerwis;
    }

    private bool MoznaPobrac() => !IsBusy;

    [RelayCommand(CanExecute = nameof(MoznaPobrac))]
    private async Task Odswiez()
    {
        await PobierzDaneAsync(przezGest: false);
    }

    [RelayCommand]
    private async Task OdswiezGestem()
    {
        await PobierzDaneAsync(przezGest: true);
    }

    private async Task PobierzDaneAsync(bool przezGest)
    {
        if (_trwaPobieranie)
        {
            if (przezGest)
                IsRefreshing = false;
            return;
        }

        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
        {
            if (przezGest)
                IsRefreshing = false;

            UstawBlad("Brak internetu. Połącz się z siecią i spróbuj jeszcze raz.");
            await PokazAlertAsync("Brak internetu", "Połącz się z siecią i spróbuj jeszcze raz.");
            return;
        }

        _trwaPobieranie = true;
        if (!przezGest)
            IsBusy = true;

        try
        {
            var zadaniePowietrze = _powietrzeSerwis.PobierzDlaObszaruAsync(ObszarKrakowa.CalyKrakow);
            var zadaniePogoda = _pogodaSerwis.PobierzAsync();

            await Task.WhenAll(zadaniePowietrze, zadaniePogoda);

            var powietrze = await zadaniePowietrze;
            var pogoda = await zadaniePogoda;

            ZastosujDanePogody(pogoda);
            ZastosujDanePowietrza(powietrze.Srednia);

            string? czasApi = pogoda?.Teraz?.Czas ?? powietrze.Srednia?.Czas;
            OstatniaAktualizacja = FormatujCzasAktualizacji(czasApi);
            if (powietrze.Srednia is null)
                UstawBlad(powietrze.Komunikat ?? "Brak dostępnych danych o jakości powietrza.");
            else
                WyczyscBlad();
        }
        catch (HttpRequestException ex)
        {
            string tekst = ex.StatusCode == HttpStatusCode.NotFound
                ? "Nie ma takich danych."
                : "Nie udało się połączyć z serwerem.";
            UstawBlad(tekst);
            await PokazAlertAsync("Nie pobrano danych", tekst);
        }
        catch (TaskCanceledException)
        {
            const string tekst = "Serwer długo nie odpowiada.";
            UstawBlad(tekst);
            await PokazAlertAsync("Nie pobrano danych", tekst);
        }
        catch (JsonException)
        {
            const string tekst = "Serwer zwrócił nieprawidłowy format danych.";
            UstawBlad(tekst);
            await PokazAlertAsync("Nie pobrano danych", tekst);
        }
        finally
        {
            IsBusy = false;
            IsRefreshing = false;
            _trwaPobieranie = false;
        }
    }

    private void ZastosujDanePogody(OdpowiedzPogoda? pogoda)
    {
        Temperatura = pogoda?.Teraz?.Temperatura;
        Wiatr = pogoda?.Teraz?.Wiatr;

        TemperaturaTekst = Temperatura.HasValue ? $"{Temperatura.Value:N1} °C" : "— °C";
        WiatrTekst = Wiatr.HasValue ? $"Wiatr: {Wiatr.Value:N1} km/h" : "Wiatr: brak danych";

        PrognozaGodzinowa.Clear();

        var czasy = pogoda?.Godzinowo?.Czas;
        var temperatury = pogoda?.Godzinowo?.Temperatura;
        var wiatry = pogoda?.Godzinowo?.Wiatr;

        if (czasy is null || temperatury is null)
            return;

        // Połączenie osobnych list Czas[i], Temperatura[i] i Wiatr[i] w jeden wiersz CollectionView
        int liczba = Math.Min(czasy.Count, temperatury.Count);
        for (int i = 0; i < liczba; i++)
        {
            double temp = temperatury[i] ?? 0.0;
            double wiatr = (wiatry is not null && i < wiatry.Count) ? (wiatry[i] ?? 0.0) : 0.0;

            PrognozaGodzinowa.Add(new GodzinaPrognozy
            {
                Godzina = FormatujGodzine(czasy[i]),
                Temperatura = temp,
                Wiatr = wiatr,
                KolorTemperatury = ProgiJakosci.KolorDlaTemperatury(temp),
            });
        }
    }

    private void ZastosujDanePowietrza(PowietrzeTeraz? powietrze)
    {
        Pm10 = powietrze?.Pm10;
        Pm25 = powietrze?.Pm25;
        IndeksEuropejski = powietrze?.Indeks;
        IndeksUv = powietrze?.Uv;

        Pm10Tekst = Pm10.HasValue ? $"{Pm10.Value:N1}" : "—";
        Pm25Tekst = Pm25.HasValue ? $"{Pm25.Value:N1}" : "—";
        IndeksTekst = IndeksEuropejski.HasValue ? $"{IndeksEuropejski.Value:N0}" : "—";
        UvTekst = IndeksUv.HasValue ? $"{IndeksUv.Value:N1}" : "—";

        (KolorPm10, StatusPm10) = ProgiJakosci.OcenPm10(Pm10);
        (KolorPm25, StatusPm25) = ProgiJakosci.OcenPm25(Pm25);
        (KolorIndeksu, StatusIndeksu) = ProgiJakosci.OcenIndeksEuropejski(IndeksEuropejski);
        (KolorUv, StatusUv) = ProgiJakosci.OcenUv(IndeksUv);
    }

    private void UstawBlad(string komunikat)
    {
        KomunikatBledu = komunikat;
        MaBlad = true;
    }

    private void WyczyscBlad()
    {
        KomunikatBledu = "";
        MaBlad = false;
    }

    private static string FormatujGodzine(string surowyCzas)
    {
        if (DateTime.TryParse(surowyCzas, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return dt.ToString("HH:mm");

        int tIndex = surowyCzas.IndexOf('T');
        return tIndex >= 0 && surowyCzas.Length >= tIndex + 6
            ? surowyCzas.Substring(tIndex + 1, 5)
            : surowyCzas;
    }

    private static string FormatujCzasAktualizacji(string? surowyCzas)
    {
        if (!string.IsNullOrWhiteSpace(surowyCzas) &&
            DateTime.TryParse(surowyCzas, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
        {
            return $"Pomiar z godz. {dt:HH:mm} ({dt:dd.MM.yyyy})";
        }

        return $"Pobrano o {DateTime.Now:HH:mm}";
    }

    private static async Task PokazAlertAsync(string tytul, string tresc)
    {
        if (Shell.Current is not null)
            await Shell.Current.DisplayAlertAsync(tytul, tresc, "OK");
    }
}
