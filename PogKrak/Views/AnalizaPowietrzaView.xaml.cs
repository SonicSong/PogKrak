using PogKrak.Models;

namespace PogKrak.Views;

public partial class AnalizaPowietrzaView : ContentView
{
    public AnalizaPowietrzaView()
    {
        InitializeComponent();
    }

    public void UstawDane(double? pm10, double? pm25, double? uv)
    {
        UstawKarte(Pm10Card, Pm10Status, Pm10Wartosc, Pm10Prog, Pm10Rada,
            OcenaPowietrza.OcenPm10(pm10));

        UstawKarte(Pm25Card, Pm25Status, Pm25Wartosc, Pm25Prog, Pm25Rada,
            OcenaPowietrza.OcenPm25(pm25));

        UstawKarte(UvCard, UvStatus, UvWartosc, UvProg, UvRada,
            OcenaPowietrza.OcenUv(uv));
    }

    private static void UstawKarte(Border karta, Label status, Label wartosc, Label prog, Label rada, WynikParametru wynik)
    {
        karta.BackgroundColor = wynik.KolorTla;
        status.Text = wynik.Status;
        wartosc.Text = wynik.WartoscTekst;
        prog.Text = wynik.ProgTekst;
        rada.Text = wynik.Rada;
    }
}
}