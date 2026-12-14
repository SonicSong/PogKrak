namespace PogKrak.Models;

public record WynikParametru(
    string Nazwa,
    string WartoscTekst,
    string ProgTekst,
    string Status,
    string Rada,
    Color KolorTla
);

public static class OcenaPowietrza
{
    public static WynikParametru OcenPm10(double? pm10)
    {
        if (pm10 is null)
            return BrakDanych("Pył zawieszony PM10", "Norma dobowa GIOŚ/WHO: 50 µg/m³");

        double val = pm10.Value;
        string wartosc = $"{val:F1} µg/m³";
        string prog = "Norma dobowa: 50 µg/m³ (poziom informowania: 100 µg/m³)";

        if (val <= 50)
            return new WynikParametru("Pył zawieszony PM10", wartosc, prog, "DOBRY",
                "Powietrze w normie. Możesz bezpiecznie spacerować, uprawiać sport i wietrzyć mieszkanie.",
                Color.FromArgb("#2E7D32"));

        if (val <= 100)
            return new WynikParametru("Pył zawieszony PM10", wartosc, prog, "PRZEKROCZONY",
                "Przekroczona norma dobowa 50 µg/m³. Ogranicz długie spacery i nie wietrz mieszkania przy ruchliwych ulicach.",
                Color.FromArgb("#EF6C00"));

        return new WynikParametru("Pył zawieszony PM10", wartosc, prog, "ZŁY / ALARMOWY",
            "Wysokie stężenie smogu! Zostań w domu, zamknij okna i włącz oczyszczacz powietrza.",
            Color.FromArgb("#C62828"));
    }

    public static WynikParametru OcenPm25(double? pm25)
    {
        if (pm25 is null)
            return BrakDanych("Pył drobny PM2.5", "Zalecenie dobowe WHO: 15 µg/m³");

        double val = pm25.Value;
        string wartosc = $"{val:F1} µg/m³";
        string prog = "Zalecenie dobowe WHO: 15 µg/m³ (próg UE: 25 µg/m³)";

        if (val <= 15)
            return new WynikParametru("Pył drobny PM2.5", wartosc, prog, "DOBRY",
                "Stężenie zgodne z rygorystyczną normą WHO. Brak zagrożenia dla układu krążenia.",
                Color.FromArgb("#2E7D32"));

        if (val <= 35)
            return new WynikParametru("Pył drobny PM2.5", wartosc, prog, "UMIARKOWANY",
                "Przekroczone zalecenie WHO. Dzieci, seniorzy i astmatycy powinni ograniczyć wysiłek na zewnątrz.",
                Color.FromArgb("#EF6C00"));

        return new WynikParametru("Pył drobny PM2.5", wartosc, prog, "ZŁY",
            "Drobny pył przenika bezpośrednio do krwiobiegu. Unikaj aktywności na zewnątrz i rozważ maskę antysmogową.",
            Color.FromArgb("#C62828"));
    }

    public static WynikParametru OcenUv(double? uv)
    {
        if (uv is null)
            return BrakDanych("Indeks UV", "Próg ochrony WHO: od 3.0");

        double val = uv.Value;
        string wartosc = $"{val:F1}";
        string prog = "Skala WHO: 0–2 niskie, 3–5 umiarkowane, 6+ wysokie";

        if (val < 3)
            return new WynikParametru("Indeks UV", wartosc, prog, "NISKI",
                "Promieniowanie UV jest niskie. Nie wymaga stosowania filtrów przeciwsłonecznych.",
                Color.FromArgb("#2E7D32"));

        if (val < 6)
            return new WynikParametru("Indeks UV", wartosc, prog, "UMIARKOWANY",
                "W ciągu dnia użyj kremu z filtrem SPF 30 oraz okularów przeciwsłonecznych.",
                Color.FromArgb("#EF6C00"));

        return new WynikParametru("Indeks UV", wartosc, prog, "WYSOKI",
            "Unikaj bezpośredniego słońca w godz. 11:00–15:00 i stosuj krem SPF 50.",
            Color.FromArgb("#C62828"));
    }

    private static WynikParametru BrakDanych(string nazwa, string prog) =>
        new(nazwa, "Brak danych", prog, "NIEZNANY",
            "Kliknij punkt na mapie Krakowa, aby zobaczyć analizę.",
            Color.FromArgb("#546E7A"));
}