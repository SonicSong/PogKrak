namespace PogKrak.Models;

public enum ObszarKrakowa
{
    CalyKrakow,
    StareMiasto,
    Grzegorzki,
    PradnikCzerwony,
    PradnikBialy,
    Krowodrza,
    Bronowice,
    Zwierzyniec,
    Debniki,
    LagiewnikiBorekFalecki,
    Swoszowice,
    PodgorzeDuchackie,
    BiezanowProkocim,
    Podgorze,
    Czyzyny,
    Mistrzejowice,
    Bienczyce,
    WzgorzaKrzeslawickie,
    NowaHuta
}

public sealed record LokalizacjaDzielnicy(
    ObszarKrakowa Obszar,
    string Nazwa,
    double Szerokosc,
    double Dlugosc);

public static class KatalogDzielnicKrakowa
{
    // Punkty są przybliżonymi lokalizacjami reprezentatywnymi dla dzielnic, a nie granicami administracyjnymi.
    public static IReadOnlyList<LokalizacjaDzielnicy> Wszystkie { get; } = Array.AsReadOnly<LokalizacjaDzielnicy>(
    [
        new(ObszarKrakowa.StareMiasto, "I Stare Miasto", 50.0614, 19.9366),
        new(ObszarKrakowa.Grzegorzki, "II Grzegórzki", 50.0630, 19.9610),
        new(ObszarKrakowa.PradnikCzerwony, "III Prądnik Czerwony", 50.0910, 19.9720),
        new(ObszarKrakowa.PradnikBialy, "IV Prądnik Biały", 50.0990, 19.9230),
        new(ObszarKrakowa.Krowodrza, "V Krowodrza", 50.0750, 19.9160),
        new(ObszarKrakowa.Bronowice, "VI Bronowice", 50.0870, 19.8840),
        new(ObszarKrakowa.Zwierzyniec, "VII Zwierzyniec", 50.0590, 19.8630),
        new(ObszarKrakowa.Debniki, "VIII Dębniki", 50.0300, 19.9260),
        new(ObszarKrakowa.LagiewnikiBorekFalecki, "IX Łagiewniki-Borek Fałęcki", 50.0110, 19.9360),
        new(ObszarKrakowa.Swoszowice, "X Swoszowice", 49.9820, 19.9650),
        new(ObszarKrakowa.PodgorzeDuchackie, "XI Podgórze Duchackie", 50.0100, 19.9650),
        new(ObszarKrakowa.BiezanowProkocim, "XII Bieżanów-Prokocim", 50.0100, 20.0120),
        new(ObszarKrakowa.Podgorze, "XIII Podgórze", 50.0350, 19.9770),
        new(ObszarKrakowa.Czyzyny, "XIV Czyżyny", 50.0780, 20.0200),
        new(ObszarKrakowa.Mistrzejowice, "XV Mistrzejowice", 50.1060, 20.0050),
        new(ObszarKrakowa.Bienczyce, "XVI Bieńczyce", 50.0870, 20.0200),
        new(ObszarKrakowa.WzgorzaKrzeslawickie, "XVII Wzgórza Krzesławickie", 50.1010, 20.0710),
        new(ObszarKrakowa.NowaHuta, "XVIII Nowa Huta", 50.0740, 20.0530)
    ]);

    public static string NazwaObszaru(ObszarKrakowa obszar) => obszar switch
    {
        ObszarKrakowa.CalyKrakow => "Cały Kraków",
        _ => Wszystkie.FirstOrDefault(dzielnica => dzielnica.Obszar == obszar)?.Nazwa
             ?? throw new ArgumentOutOfRangeException(nameof(obszar), obszar, "Nieznany obszar Krakowa.")
    };

    public static string KrotkaNazwaObszaru(ObszarKrakowa obszar) => obszar switch
    {
        ObszarKrakowa.CalyKrakow => "Cały Kraków",
        ObszarKrakowa.StareMiasto => "I Stare M.",
        ObszarKrakowa.Grzegorzki => "II Grzegórzki",
        ObszarKrakowa.PradnikCzerwony => "III Prądnik Cz.",
        ObszarKrakowa.PradnikBialy => "IV Prądnik B.",
        ObszarKrakowa.Krowodrza => "V Krowodrza",
        ObszarKrakowa.Bronowice => "VI Bronowice",
        ObszarKrakowa.Zwierzyniec => "VII Zwierzyniec",
        ObszarKrakowa.Debniki => "VIII Dębniki",
        ObszarKrakowa.LagiewnikiBorekFalecki => "IX Łagiewniki",
        ObszarKrakowa.Swoszowice => "X Swoszowice",
        ObszarKrakowa.PodgorzeDuchackie => "XI Podgórze D.",
        ObszarKrakowa.BiezanowProkocim => "XII Bieżanów",
        ObszarKrakowa.Podgorze => "XIII Podgórze",
        ObszarKrakowa.Czyzyny => "XIV Czyżyny",
        ObszarKrakowa.Mistrzejowice => "XV Mistrzejowice",
        ObszarKrakowa.Bienczyce => "XVI Bieńczyce",
        ObszarKrakowa.WzgorzaKrzeslawickie => "XVII Wzgórza K.",
        ObszarKrakowa.NowaHuta => "XVIII Nowa Huta",
        _ => NazwaObszaru(obszar)
    };

    public static (double Szerokosc, double Dlugosc) WspolrzedneObszaru(ObszarKrakowa obszar)
    {
        if (obszar == ObszarKrakowa.CalyKrakow)
            return (50.0647, 19.9450);

        var dzielnica = Wszystkie.FirstOrDefault(d => d.Obszar == obszar)
            ?? throw new ArgumentOutOfRangeException(nameof(obszar), obszar, "Nieznany obszar Krakowa.");

        return (dzielnica.Szerokosc, dzielnica.Dlugosc);
    }
}