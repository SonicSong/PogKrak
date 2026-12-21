using System.ComponentModel;
using System.Globalization;
using Microsoft.Maui.Maps;
using PogKrak.Models;
using PogKrak.Services;
using PogKrak.ViewModels;

namespace PogKrak.Views;

public partial class MapaPage : ContentPage
{
    private readonly GlownaViewModel _viewModel;
    private readonly KrakowMapService _mapService;
    private readonly Microsoft.Maui.Controls.Maps.Map _map;
    private readonly Microsoft.Maui.Controls.Maps.Pin _pin;
    private ObszarKrakowa _ostatnioWycentrowanyObszar;

    public MapaPage(GlownaViewModel viewModel, KrakowMapService mapService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _mapService = mapService;
        BindingContext = viewModel;

        _map = _mapService.CreateMap();
        _pin = _map.Pins[0];
        MapaHost.Children.Add(_map);

        _ostatnioWycentrowanyObszar = _viewModel.WybranyObszar;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        AktualizujPinezkeIObszarMapy(przesunKamere: true);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_viewModel.Temperatura is null && _viewModel.Pm10 is null && !_viewModel.IsBusy)
            await _viewModel.OdswiezCommand.ExecuteAsync(null);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        bool zmienionoObszar = e.PropertyName == nameof(GlownaViewModel.WybranyObszar)
                               && _ostatnioWycentrowanyObszar != _viewModel.WybranyObszar;

        if (zmienionoObszar)
            _ostatnioWycentrowanyObszar = _viewModel.WybranyObszar;

        MainThread.BeginInvokeOnMainThread(() => AktualizujPinezkeIObszarMapy(przesunKamere: zmienionoObszar));
    }

    private void AktualizujPinezkeIObszarMapy(bool przesunKamere)
    {
        var obszar = _viewModel.WybranyObszar;
        string nazwaObszaru = KatalogDzielnicKrakowa.NazwaObszaru(obszar);
        var (szerokosc, dlugosc) = KatalogDzielnicKrakowa.WspolrzedneObszaru(obszar);
        var lokalizacja = new Location(szerokosc, dlugosc);

        _pin.Location = lokalizacja;

        if (przesunKamere)
        {
            double promienKm = obszar == ObszarKrakowa.CalyKrakow ? 5.5 : 1.7;
            _map.MoveToRegion(MapSpan.FromCenterAndRadius(lokalizacja, Distance.FromKilometers(promienKm)));
        }

        var (_, statusIndeksu) = ProgiJakosci.OcenIndeksEuropejski(_viewModel.IndeksEuropejski);
        var (_, statusPm10) = ProgiJakosci.OcenPm10(_viewModel.Pm10);
        var (_, statusPm25) = ProgiJakosci.OcenPm25(_viewModel.Pm25);
        var (_, statusUv) = ProgiJakosci.OcenUv(_viewModel.IndeksUv);

        _pin.Label = $"{nazwaObszaru} — {statusIndeksu}";
        _mapService.UpdateMarker(_pin,
            $"Jakość powietrza: {statusIndeksu} (EAQI {Formatuj(_viewModel.IndeksEuropejski)})\n" +
            $"PM10: {Formatuj(_viewModel.Pm10)} µg/m³ — {statusPm10}\n" +
            $"PM2.5: {Formatuj(_viewModel.Pm25)} µg/m³ — {statusPm25}\n" +
            $"UV: {Formatuj(_viewModel.IndeksUv)} — {statusUv}\n" +
            $"Temperatura: {Formatuj(_viewModel.Temperatura)} °C\n" +
            $"Wiatr: {Formatuj(_viewModel.Wiatr)} km/h");
    }

    private static string Formatuj(double? wartosc) =>
        wartosc?.ToString("N1", CultureInfo.CurrentCulture) ?? "brak danych";
}
