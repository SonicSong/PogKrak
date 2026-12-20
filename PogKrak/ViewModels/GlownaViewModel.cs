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
    private const string KluczUlubionychPreferencji = "pogkrak_ulubione_dzielnice_v1";

    private readonly PowietrzeSerwis _powietrzeSerwis;
    private readonly PogodaSerwis _pogodaSerwis;
    private CancellationTokenSource? _ctsPobierania;
    private int _licznikZadanPobierania;

    public ObservableCollection<GodzinaPrognozy> PrognozaGodzinowa { get; } = new();
    public ObservableCollection<GodzinaPrognozy> PrognozaListaWidoczna { get; } = new();

    public ObservableCollection<PozycjaDzielnicyViewModel> WszystkieDzielnice { get; } = new();
    public ObservableCollection<PozycjaDzielnicyViewModel> UlubioneDzielnice { get; } = new();

    public event EventHandler? DaneWykresuZmienione;

    // IsBusy steruje ActivityIndicatorem oraz blokadą przycisku "Odśwież"
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OdswiezCommand))]
    private bool _isBusy;

    // Osobne pole dla RefreshView: RefreshView sam ustawia IsRefreshing=true przed wywołaniem komendy
    [ObservableProperty]
    private bool _isRefreshing;

    // Nawigacja po dzielnicach (wspólna dla Strony Głównej i Mapy)
    [ObservableProperty]
    private ObszarKrakowa _wybranyObszar = ObszarKrakowa.CalyKrakow;

    [ObservableProperty]
    private PozycjaDzielnicyViewModel _aktywnaDzielnica = null!;

    [ObservableProperty]
    private bool _czyMenuDzielnicOtwarte;

    [ObservableProperty]
    private bool _brakUlubionych;

    // Przełącznik Lista / Wykres dla prognozy godzinowej
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CzyWidokListy))]
    [NotifyPropertyChangedFor(nameof(PokazPustyKomunikatListy))]
    private bool _czyWidokWykresu;

    public bool CzyWidokListy => !CzyWidokWykresu;

    public bool PokazPustyKomunikatListy => CzyWidokListy && PrognozaGodzinowa.Count == 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CzyWykresTemperatury))]
    private bool _czyWykresWiatru;

    public bool CzyWykresTemperatury => !CzyWykresWiatru;

    [ObservableProperty]
    private int _wybranyIndeksWykresu = -1;

    [ObservableProperty]
    private string _podsumowanieWykresuTekst = "Dotknij wykresu, aby sprawdzić konkretną godzinę";

    // Surowe wartości z API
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
    private string _miastoTekst = "Cały Kraków — średnia z dzielnic";

    [ObservableProperty]
    private string _naglowekMapyTekst = "Cały Kraków · aktualne warunki";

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

    // Kolory i krótkie etykiety według progów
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

        InicjalizujDzielniceIUlubione();
    }

    private void InicjalizujDzielniceIUlubione()
    {
        var zapisaneUlubione = WczytajUlubioneZPreferencji();

        var (krakowLat, krakowLon) = KatalogDzielnicKrakowa.WspolrzedneObszaru(ObszarKrakowa.CalyKrakow);
        var pozycjaCalyKrakow = new PozycjaDzielnicyViewModel(
            WybierzDzielnice,
            WybierzKafelekDzielnicy,
            PrzelaczUlubiona)
        {
            Obszar = ObszarKrakowa.CalyKrakow,
            PelnaNazwa = "Cały Kraków",
            KrotkaNazwa = "Cały Kraków",
            Podpis = "Średnia ze wszystkich dzielnic",
            Szerokosc = krakowLat,
            Dlugosc = krakowLon,
            CzyWybrana = true,
            CzyUlubiona = zapisaneUlubione.Contains(ObszarKrakowa.CalyKrakow),
        };
        WszystkieDzielnice.Add(pozycjaCalyKrakow);
        AktywnaDzielnica = pozycjaCalyKrakow;

        foreach (var dzielnica in KatalogDzielnicKrakowa.Wszystkie)
        {
            WszystkieDzielnice.Add(new PozycjaDzielnicyViewModel(
                WybierzDzielnice,
                WybierzKafelekDzielnicy,
                PrzelaczUlubiona)
            {
                Obszar = dzielnica.Obszar,
                PelnaNazwa = dzielnica.Nazwa,
                KrotkaNazwa = KatalogDzielnicKrakowa.KrotkaNazwaObszaru(dzielnica.Obszar),
                Podpis = $"{dzielnica.Szerokosc.ToString("F2", CultureInfo.InvariantCulture)}°N, {dzielnica.Dlugosc.ToString("F2", CultureInfo.InvariantCulture)}°E",
                Szerokosc = dzielnica.Szerokosc,
                Dlugosc = dzielnica.Dlugosc,
                CzyWybrana = false,
                CzyUlubiona = zapisaneUlubione.Contains(dzielnica.Obszar),
            });
        }

        OdswiezKolekcjeUlubionych();
        AktualizujTekstyObszaru(pozycjaCalyKrakow);
    }

    private static HashSet<ObszarKrakowa> WczytajUlubioneZPreferencji()
    {
        if (!Preferences.Default.ContainsKey(KluczUlubionychPreferencji))
        {
            var startowe = new HashSet<ObszarKrakowa>
            {
                ObszarKrakowa.CalyKrakow,
                ObszarKrakowa.StareMiasto,
                ObszarKrakowa.Krowodrza,
                ObszarKrakowa.Podgorze,
            };
            ZapiszUlubioneWPreferencjach(startowe);
            return startowe;
        }

        string zapisane = Preferences.Default.Get(KluczUlubionychPreferencji, "");
        var wynik = new HashSet<ObszarKrakowa>();

        foreach (string czesc in zapisane.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Enum.TryParse<ObszarKrakowa>(czesc, out var obszar) && Enum.IsDefined(obszar))
                wynik.Add(obszar);
        }

        return wynik;
    }

    private static void ZapiszUlubioneWPreferencjach(IEnumerable<ObszarKrakowa> ulubione)
    {
        string tekst = string.Join(",", ulubione);
        Preferences.Default.Set(KluczUlubionychPreferencji, tekst);
    }

    private void OdswiezKolekcjeUlubionych()
    {
        UlubioneDzielnice.Clear();
        foreach (var pozycja in WszystkieDzielnice)
        {
            if (pozycja.CzyUlubiona)
                UlubioneDzielnice.Add(pozycja);
        }

        BrakUlubionych = UlubioneDzielnice.Count == 0;
    }

    private void AktualizujTekstyObszaru(PozycjaDzielnicyViewModel pozycja)
    {
        if (pozycja.Obszar == ObszarKrakowa.CalyKrakow)
        {
            MiastoTekst = "Cały Kraków · średnia z dzielnic";
            NaglowekMapyTekst = "Cały Kraków · aktualne warunki";
        }
        else
        {
            MiastoTekst = $"{pozycja.PelnaNazwa} ({pozycja.Podpis})";
            NaglowekMapyTekst = $"{pozycja.PelnaNazwa} · aktualne warunki";
        }
    }

    private bool MoznaPobrac() => !IsBusy;

    [RelayCommand]
    private void OtworzMenuDzielnic() => CzyMenuDzielnicOtwarte = true;

    [RelayCommand]
    private void ZamknijMenuDzielnic() => CzyMenuDzielnicOtwarte = false;

    [RelayCommand]
    private void PrzelaczMenuDzielnic() => CzyMenuDzielnicOtwarte = !CzyMenuDzielnicOtwarte;

    [RelayCommand]
    private async Task WybierzDzielnice(PozycjaDzielnicyViewModel? pozycja)
    {
        if (pozycja is null)
            return;

        UstawAktywnaDzielnice(pozycja);
        await PobierzDaneAsync(przezGest: false, wymusPrzerwaniePoprzedniego: true);
    }

    [RelayCommand]
    private async Task WybierzKafelekDzielnicy(PozycjaDzielnicyViewModel? pozycja)
    {
        if (pozycja is null)
            return;

        CzyMenuDzielnicOtwarte = false;
        UstawAktywnaDzielnice(pozycja);
        await PobierzDaneAsync(przezGest: false, wymusPrzerwaniePoprzedniego: true);
    }

    private void UstawAktywnaDzielnice(PozycjaDzielnicyViewModel wybrana)
    {
        foreach (var element in WszystkieDzielnice)
            element.CzyWybrana = ReferenceEquals(element, wybrana);

        AktywnaDzielnica = wybrana;
        WybranyObszar = wybrana.Obszar;
        AktualizujTekstyObszaru(wybrana);
    }

    [RelayCommand]
    private void PrzelaczUlubiona(PozycjaDzielnicyViewModel? pozycja)
    {
        var cel = pozycja ?? AktywnaDzielnica;
        if (cel is null)
            return;

        cel.CzyUlubiona = !cel.CzyUlubiona;
        OdswiezKolekcjeUlubionych();
        ZapiszUlubioneWPreferencjach(UlubioneDzielnice.Select(d => d.Obszar));
    }

    [RelayCommand]
    private void PokazListeGodzin()
    {
        if (!CzyWidokWykresu)
            return;

        CzyWidokWykresu = false;
        SynchronizujWidocznaListeGodzin();
    }

    [RelayCommand]
    private void PokazWykresGodzin()
    {
        if (CzyWidokWykresu)
            return;

        CzyWidokWykresu = true;
        SynchronizujWidocznaListeGodzin();
        DaneWykresuZmienione?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void UstawWykresTemperatury()
    {
        if (!CzyWykresWiatru)
            return;

        CzyWykresWiatru = false;
        AktualizujPodsumowanieWykresu();
        DaneWykresuZmienione?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void UstawWykresWiatru()
    {
        if (CzyWykresWiatru)
            return;

        CzyWykresWiatru = true;
        AktualizujPodsumowanieWykresu();
        DaneWykresuZmienione?.Invoke(this, EventArgs.Empty);
    }

    public void UstawWybranyPunktWykresu(int indeks)
    {
        if (indeks < 0 || indeks >= PrognozaGodzinowa.Count)
        {
            WybranyIndeksWykresu = -1;
            AktualizujPodsumowanieWykresu();
            DaneWykresuZmienione?.Invoke(this, EventArgs.Empty);
            return;
        }

        WybranyIndeksWykresu = indeks;
        AktualizujPodsumowanieWykresu();
        DaneWykresuZmienione?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand(CanExecute = nameof(MoznaPobrac))]
    private async Task Odswiez()
    {
        await PobierzDaneAsync(przezGest: false, wymusPrzerwaniePoprzedniego: false);
    }

    [RelayCommand]
    private async Task OdswiezGestem()
    {
        await PobierzDaneAsync(przezGest: true, wymusPrzerwaniePoprzedniego: false);
    }

    private async Task PobierzDaneAsync(bool przezGest, bool wymusPrzerwaniePoprzedniego)
    {
        if (_ctsPobierania is not null)
        {
            if (!wymusPrzerwaniePoprzedniego)
            {
                if (przezGest)
                    IsRefreshing = false;
                return;
            }

            await _ctsPobierania.CancelAsync();
        }

        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
        {
            if (przezGest)
                IsRefreshing = false;

            UstawBlad("Brak internetu. Połącz się z siecią i spróbuj jeszcze raz.");
            await PokazAlertAsync("Brak internetu", "Połącz się z siecią i spróbuj jeszcze raz.");
            return;
        }

        var lokalneCts = new CancellationTokenSource();
        _ctsPobierania = lokalneCts;
        Interlocked.Increment(ref _licznikZadanPobierania);

        if (!przezGest)
            IsBusy = true;

        var obszarDoPobrania = WybranyObszar;
        var (szerokosc, dlugosc) = KatalogDzielnicKrakowa.WspolrzedneObszaru(obszarDoPobrania);

        try
        {
            var zadaniePowietrze = _powietrzeSerwis.PobierzDlaObszaruAsync(obszarDoPobrania, lokalneCts.Token);
            var zadaniePogoda = _pogodaSerwis.PobierzAsync(szerokosc, dlugosc, lokalneCts.Token);

            await Task.WhenAll(zadaniePowietrze, zadaniePogoda);

            if (lokalneCts.IsCancellationRequested)
                return;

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
        catch (OperationCanceledException) when (lokalneCts.IsCancellationRequested)
        {
            // Przerwano poprzednie zapytanie po kliknięciu innej dzielnicy.
        }
        catch (HttpRequestException ex)
        {
            if (!lokalneCts.IsCancellationRequested)
            {
                string tekst = ex.StatusCode == HttpStatusCode.NotFound
                    ? "Nie ma takich danych."
                    : "Nie udało się połączyć z serwerem.";
                UstawBlad(tekst);
                await PokazAlertAsync("Nie pobrano danych", tekst);
            }
        }
        catch (TaskCanceledException)
        {
            if (!lokalneCts.IsCancellationRequested)
            {
                const string tekst = "Serwer długo nie odpowiada.";
                UstawBlad(tekst);
                await PokazAlertAsync("Nie pobrano danych", tekst);
            }
        }
        catch (JsonException)
        {
            if (!lokalneCts.IsCancellationRequested)
            {
                const string tekst = "Serwer zwrócił nieprawidłowy format danych.";
                UstawBlad(tekst);
                await PokazAlertAsync("Nie pobrano danych", tekst);
            }
        }
        finally
        {
            if (ReferenceEquals(_ctsPobierania, lokalneCts))
                _ctsPobierania = null;

            lokalneCts.Dispose();

            if (Interlocked.Decrement(ref _licznikZadanPobierania) <= 0)
            {
                _licznikZadanPobierania = 0;
                IsBusy = false;
                IsRefreshing = false;
            }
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

        if (czasy is not null && temperatury is not null)
        {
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

        if (WybranyIndeksWykresu >= PrognozaGodzinowa.Count)
            WybranyIndeksWykresu = -1;

        SynchronizujWidocznaListeGodzin();
        AktualizujPodsumowanieWykresu();
        OnPropertyChanged(nameof(PokazPustyKomunikatListy));
        DaneWykresuZmienione?.Invoke(this, EventArgs.Empty);
    }

    private void SynchronizujWidocznaListeGodzin()
    {
        PrognozaListaWidoczna.Clear();
        if (CzyWidokWykresu)
            return;

        foreach (var godzina in PrognozaGodzinowa)
            PrognozaListaWidoczna.Add(godzina);
    }

    private void AktualizujPodsumowanieWykresu()
    {
        if (PrognozaGodzinowa.Count == 0)
        {
            PodsumowanieWykresuTekst = "Brak danych prognozy godzinowej.";
            return;
        }

        if (WybranyIndeksWykresu >= 0 && WybranyIndeksWykresu < PrognozaGodzinowa.Count)
        {
            var p = PrognozaGodzinowa[WybranyIndeksWykresu];
            PodsumowanieWykresuTekst = $"Wybrano {p.Godzina} · Temp: {p.Temperatura:N1} °C · Wiatr: {p.Wiatr:N1} km/h";
            return;
        }

        if (CzyWykresWiatru)
        {
            double minW = PrognozaGodzinowa.Min(p => p.Wiatr);
            double maxW = PrognozaGodzinowa.Max(p => p.Wiatr);
            PodsumowanieWykresuTekst = $"Wiatr dziś: od {minW:N1} do {maxW:N1} km/h · dotknij wykresu po szczegóły";
        }
        else
        {
            double minT = PrognozaGodzinowa.Min(p => p.Temperatura);
            double maxT = PrognozaGodzinowa.Max(p => p.Temperatura);
            PodsumowanieWykresuTekst = $"Temperatura dziś: od {minT:N1} °C do {maxT:N1} °C · dotknij wykresu po szczegóły";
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
