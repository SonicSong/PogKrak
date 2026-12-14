namespace PogKrak.Models;

// Progi norm środowiskowych w warstwie Modelu (zgodnie z MAUI w pigułce, str. 31: GIOŚ / UE / EEA / WHO).
// Trzymamy je w jednym miejscu w Modelu, żeby reguły domenowe nie były rozrzucone po XAML ani duplikowane w widokach.
public static class ProgiJakosci
{
    // PM10 (µg/m³): norma dobowa UE/GIOŚ = 50, poziom informowania w Polsce = 100
    public const double Pm10NormaDobowa = 50.0;
    public const double Pm10PoziomInformowania = 100.0;

    // PM2.5 (µg/m³): zalecenie dobowe WHO = 15, norma roczna/próg ostrzegawczy = 35
    public const double Pm25ZalecenieWho = 15.0;
    public const double Pm25ProgPodwyzszony = 35.0;

    // Europejski indeks jakości powietrza (EAQI): 0-40 dobra/dość dobra, 40-60 umiarkowana, >60 zła
    public const double EaqiDobry = 40.0;
    public const double EaqiUmiarkowany = 60.0;

    // Indeks UV (WHO): 0-2 niski (<3), 3-5 umiarkowany (<6), >=6 wysoki
    public const double UvNiski = 3.0;
    public const double UvUmiarkowany = 6.0;

    public static readonly Color KolorDobry = Color.FromArgb("#2E7D32");       // zielony
    public static readonly Color KolorUmiarkowany = Color.FromArgb("#D97706"); // żółto-pomarańczowy
    public static readonly Color KolorZly = Color.FromArgb("#C62828");         // czerwony
    public static readonly Color KolorBrakDanych = Color.FromArgb("#64748B");  // szary

    public static (Color Kolor, string Status) OcenPm10(double? wartosc)
    {
        if (wartosc is null) return (KolorBrakDanych, "Brak danych");
        if (wartosc <= Pm10NormaDobowa) return (KolorDobry, "W normie");
        if (wartosc <= Pm10PoziomInformowania) return (KolorUmiarkowany, "Powyżej normy");
        return (KolorZly, "Alarmowy");
    }

    public static (Color Kolor, string Status) OcenPm25(double? wartosc)
    {
        if (wartosc is null) return (KolorBrakDanych, "Brak danych");
        if (wartosc <= Pm25ZalecenieWho) return (KolorDobry, "W normie");
        if (wartosc <= Pm25ProgPodwyzszony) return (KolorUmiarkowany, "Umiarkowany");
        return (KolorZly, "Wysoki");
    }

    public static (Color Kolor, string Status) OcenIndeksEuropejski(double? wartosc)
    {
        if (wartosc is null) return (KolorBrakDanych, "Brak danych");
        if (wartosc <= 20) return (KolorDobry, "Dobra");
        if (wartosc <= EaqiDobry) return (KolorDobry, "Dość dobra");
        if (wartosc <= EaqiUmiarkowany) return (KolorUmiarkowany, "Umiarkowana");
        if (wartosc <= 80) return (KolorZly, "Zła");
        if (wartosc <= 100) return (KolorZly, "Bardzo zła");
        return (KolorZly, "Skrajnie zła");
    }

    public static (Color Kolor, string Status) OcenUv(double? wartosc)
    {
        if (wartosc is null) return (KolorBrakDanych, "Brak danych");
        if (wartosc < UvNiski) return (KolorDobry, "Niski");
        if (wartosc < UvUmiarkowany) return (KolorUmiarkowany, "Umiarkowany");
        if (wartosc < 8) return (KolorZly, "Wysoki");
        if (wartosc < 11) return (KolorZly, "Bardzo wysoki");
        return (KolorZly, "Ekstremalny");
    }

    public static Color KolorDlaTemperatury(double temperatura)
    {
        if (temperatura <= 0) return Color.FromArgb("#0284C7");  // mróz - chłodny błękit
        if (temperatura < 15) return Color.FromArgb("#0F766E");  // umiarkowanie - morski
        if (temperatura < 25) return Color.FromArgb("#2E7D32");  // ciepło - zielony
        return Color.FromArgb("#D97706");                        // gorąco - bursztynowy
    }
}
