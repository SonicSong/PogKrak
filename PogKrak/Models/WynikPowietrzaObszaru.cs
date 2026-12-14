namespace PogKrak.Models;

public sealed record PunktModelowyPowietrza(
    string Nazwa,
    double Szerokosc,
    double Dlugosc,
    PowietrzeTeraz Odczyt);

public sealed record WynikPowietrzaObszaru(
    ObszarKrakowa Obszar,
    string Nazwa,
    PowietrzeTeraz? Srednia,
    IReadOnlyList<PunktModelowyPowietrza> Punkty,
    string? Komunikat);