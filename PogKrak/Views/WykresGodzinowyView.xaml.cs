using PogKrak.Models;
using PogKrak.ViewModels;

namespace PogKrak.Views;

public partial class WykresGodzinowyView : ContentView, IDrawable
{
    private const float MarginesLewy = 46f;
    private const float MarginesPrawy = 16f;
    private const float MarginesGorny = 26f;
    private const float MarginesDolny = 28f;

    private GlownaViewModel? _viewModel;

    public WykresGodzinowyView()
    {
        InitializeComponent();
        WykresCanvas.Drawable = this;

        if (Application.Current is not null)
            Application.Current.RequestedThemeChanged += OnRequestedThemeChanged;
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();

        if (_viewModel is not null)
            _viewModel.DaneWykresuZmienione -= OnDaneWykresuZmienione;

        _viewModel = BindingContext as GlownaViewModel;

        if (_viewModel is not null)
        {
            _viewModel.DaneWykresuZmienione += OnDaneWykresuZmienione;
            WykresCanvas.Invalidate();
        }
    }

    private void OnDaneWykresuZmienione(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() => WykresCanvas.Invalidate());
    }

    private void OnRequestedThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() => WykresCanvas.Invalidate());
    }

    private void OnWykresInteraction(object? sender, TouchEventArgs e)
    {
        if (_viewModel is null || _viewModel.PrognozaGodzinowa.Count == 0 || e.Touches.Length == 0)
            return;

        double szerokosc = WykresCanvas.Width;
        double szerokoscObszaru = szerokosc - MarginesLewy - MarginesPrawy;
        if (szerokoscObszaru <= 1)
            return;

        int liczba = _viewModel.PrognozaGodzinowa.Count;
        double relX = Math.Clamp(e.Touches[0].X - MarginesLewy, 0, szerokoscObszaru);
        int indeks = liczba == 1
            ? 0
            : (int)Math.Round(relX / szerokoscObszaru * (liczba - 1));

        indeks = Math.Clamp(indeks, 0, liczba - 1);
        _viewModel.UstawWybranyPunktWykresu(indeks);
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();

        bool trybCiemny = Application.Current?.RequestedTheme == AppTheme.Dark;
        Color kolorSiatki = trybCiemny ? Color.FromArgb("#334155") : Color.FromArgb("#E2E8F0");
        Color kolorTekstu = trybCiemny ? Color.FromArgb("#94A3B8") : Color.FromArgb("#475569");
        Color kolorAkcentu = _viewModel?.CzyWykresWiatru == true
            ? (trybCiemny ? Color.FromArgb("#2DD4BF") : Color.FromArgb("#0F766E"))
            : (trybCiemny ? Color.FromArgb("#38BDF8") : Color.FromArgb("#0B5394"));
        Color kolorWypelnienia = kolorAkcentu.WithAlpha(trybCiemny ? 0.22f : 0.16f);

        var punktyDanych = _viewModel?.PrognozaGodzinowa;
        if (punktyDanych is null || punktyDanych.Count == 0)
        {
            canvas.FontColor = kolorTekstu;
            canvas.FontSize = 13f;
            canvas.DrawString(
                "Brak danych prognozy do narysowania wykresu.",
                0,
                0,
                dirtyRect.Width,
                dirtyRect.Height,
                HorizontalAlignment.Center,
                VerticalAlignment.Center);
            canvas.RestoreState();
            return;
        }

        bool czyWiatr = _viewModel!.CzyWykresWiatru;
        string jednostka = czyWiatr ? "" : "°";
        int n = punktyDanych.Count;

        float lewo = MarginesLewy;
        float gora = MarginesGorny;
        float szerokosc = Math.Max(10f, dirtyRect.Width - MarginesLewy - MarginesPrawy);
        float wysokosc = Math.Max(10f, dirtyRect.Height - MarginesGorny - MarginesDolny);
        float dol = gora + wysokosc;

        double[] wartosci = new double[n];
        for (int i = 0; i < n; i++)
            wartosci[i] = czyWiatr ? punktyDanych[i].Wiatr : punktyDanych[i].Temperatura;

        double minWartosc = wartosci.Min();
        double maxWartosc = wartosci.Max();

        double rozpietosc = maxWartosc - minWartosc;
        if (rozpietosc < 2.0)
        {
            minWartosc -= 1.0;
            maxWartosc += 1.0;
        }
        else
        {
            double margines = rozpietosc * 0.15;
            minWartosc -= margines;
            maxWartosc += margines;
        }

        if (czyWiatr && minWartosc < 0)
            minWartosc = 0;

        double zakres = Math.Max(0.1, maxWartosc - minWartosc);

        // Poziome linie siatki i oś Y
        const int liczbaPoziomow = 4;
        canvas.StrokeSize = 1f;
        canvas.FontSize = 10.5f;
        canvas.FontColor = kolorTekstu;

        for (int p = 0; p < liczbaPoziomow; p++)
        {
            float udzial = p / (float)(liczbaPoziomow - 1);
            float y = gora + udzial * wysokosc;
            double wartoscPoziomu = maxWartosc - udzial * zakres;

            canvas.StrokeColor = kolorSiatki;
            canvas.StrokeDashPattern = [4f, 4f];
            canvas.DrawLine(lewo, y, lewo + szerokosc, y);

            string etykietaY = czyWiatr
                ? $"{wartoscPoziomu:F0}"
                : $"{wartoscPoziomu:F0}{jednostka}";
            canvas.DrawString(
                etykietaY,
                0,
                y - 8f,
                lewo - 6f,
                16f,
                HorizontalAlignment.Right,
                VerticalAlignment.Center);
        }

        canvas.StrokeDashPattern = null;

        // Współrzędne punktów na płótnie
        PointF[] wspolrzedne = new PointF[n];
        int indeksMin = 0;
        int indeksMax = 0;

        for (int i = 0; i < n; i++)
        {
            float x = n == 1 ? lewo + szerokosc / 2f : lewo + (i / (float)(n - 1)) * szerokosc;
            float norm = (float)((wartosci[i] - minWartosc) / zakres);
            float y = dol - norm * wysokosc;
            wspolrzedne[i] = new PointF(x, y);

            if (wartosci[i] < wartosci[indeksMin])
                indeksMin = i;
            if (wartosci[i] > wartosci[indeksMax])
                indeksMax = i;
        }

        // Wypełnienie pod wykresem
        if (n >= 2)
        {
            var sciezkaTla = new PathF();
            sciezkaTla.MoveTo(wspolrzedne[0].X, dol);
            for (int i = 0; i < n; i++)
                sciezkaTla.LineTo(wspolrzedne[i].X, wspolrzedne[i].Y);
            sciezkaTla.LineTo(wspolrzedne[n - 1].X, dol);
            sciezkaTla.Close();

            canvas.FillColor = kolorWypelnienia;
            canvas.FillPath(sciezkaTla);

            // Główna linia wykresu
            var sciezkaLinii = new PathF();
            sciezkaLinii.MoveTo(wspolrzedne[0].X, wspolrzedne[0].Y);
            for (int i = 1; i < n; i++)
                sciezkaLinii.LineTo(wspolrzedne[i].X, wspolrzedne[i].Y);

            canvas.StrokeColor = kolorAkcentu;
            canvas.StrokeSize = 2.6f;
            canvas.StrokeLineJoin = LineJoin.Round;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.DrawPath(sciezkaLinii);
        }

        // Oś X (co 4 godziny) i kropki na krzywej
        int krokGodzin = Math.Max(1, n / 6);
        canvas.FontSize = 10.5f;
        for (int i = 0; i < n; i += krokGodzin)
        {
            var pt = wspolrzedne[i];
            canvas.FillColor = kolorAkcentu;
            canvas.FillCircle(pt.X, pt.Y, 3.2f);

            canvas.FontColor = kolorTekstu;
            canvas.DrawString(
                punktyDanych[i].Godzina,
                pt.X - 20f,
                dol + 6f,
                40f,
                18f,
                HorizontalAlignment.Center,
                VerticalAlignment.Top);
        }

        // Wyróżnienie wybranej godziny (po dotknięciu) lub punktów Min/Max
        int wybrany = _viewModel.WybranyIndeksWykresu;
        if (wybrany >= 0 && wybrany < n)
        {
            var pt = wspolrzedne[wybrany];

            canvas.StrokeColor = kolorAkcentu.WithAlpha(0.55f);
            canvas.StrokeSize = 1.4f;
            canvas.StrokeDashPattern = [3f, 3f];
            canvas.DrawLine(pt.X, gora, pt.X, dol);
            canvas.StrokeDashPattern = null;

            canvas.FillColor = trybCiemny ? Color.FromArgb("#1E293B") : Colors.White;
            canvas.FillCircle(pt.X, pt.Y, 6.5f);
            canvas.StrokeColor = kolorAkcentu;
            canvas.StrokeSize = 2.6f;
            canvas.DrawCircle(pt.X, pt.Y, 6.5f);

            string tekstPigułki = czyWiatr
                ? $"{punktyDanych[wybrany].Godzina} · {wartosci[wybrany]:N1} km/h"
                : $"{punktyDanych[wybrany].Godzina} · {wartosci[wybrany]:N1} °C";
            RysujEtykietePunktu(canvas, pt, tekstPigułki, kolorAkcentu, dirtyRect.Width);
        }
        else
        {
            string tekstMax = czyWiatr
                ? $"max {wartosci[indeksMax]:N1}"
                : $"max {wartosci[indeksMax]:N1}°";
            RysujEtykietePunktu(canvas, wspolrzedne[indeksMax], tekstMax, kolorAkcentu, dirtyRect.Width);

            if (indeksMin != indeksMax)
            {
                string tekstMin = czyWiatr
                    ? $"min {wartosci[indeksMin]:N1}"
                    : $"min {wartosci[indeksMin]:N1}°";
                RysujEtykietePunktu(canvas, wspolrzedne[indeksMin], tekstMin, kolorTekstu, dirtyRect.Width);
            }
        }

        canvas.RestoreState();
    }

    private static void RysujEtykietePunktu(ICanvas canvas, PointF punkt, string tekst, Color kolorTla, float szerokoscPlotna)
    {
        float szer = Math.Max(58f, tekst.Length * 6.4f + 14f);
        float wys = 20f;
        float x = Math.Clamp(punkt.X - szer / 2f, 4f, Math.Max(4f, szerokoscPlotna - szer - 4f));
        float y = Math.Max(2f, punkt.Y - wys - 8f);

        canvas.FillColor = kolorTla;
        canvas.FillRoundedRectangle(x, y, szer, wys, 6f);

        canvas.FontColor = Colors.White;
        canvas.FontSize = 10.5f;
        canvas.DrawString(tekst, x, y, szer, wys, HorizontalAlignment.Center, VerticalAlignment.Center);
    }
}
