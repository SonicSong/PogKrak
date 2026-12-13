namespace PogKrak.Models;

// Pojedynczy wiersz prognozy godzinowej w CollectionView (połączenie list Czas, Temperatura i Wiatr pod tym samym indeksem)
public class GodzinaPrognozy
{
    public string Godzina { get; init; } = "";
    public double Temperatura { get; init; }
    public double Wiatr { get; init; }
    public Color KolorTemperatury { get; init; } = Colors.Gray;
}
