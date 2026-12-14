using System.ComponentModel;
using System.Globalization;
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

    public MapaPage(GlownaViewModel viewModel, KrakowMapService mapService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _mapService = mapService;
        BindingContext = viewModel;

        _map = _mapService.CreateMap();
        _pin = _map.Pins[0];
        MapaHost.Children.Add(_map);

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        AktualizujDanePinezki();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(AktualizujDanePinezki);
    }

    private void AktualizujDanePinezki()
    {
        var (kolorIndeksu, statusIndeksu) = ProgiJakosci.OcenIndeksEuropejski(_viewModel.IndeksEuropejski);
        var (_, statusPm10) = ProgiJakosci.OcenPm10(_viewModel.Pm10);
        var (_, statusPm25) = ProgiJakosci.OcenPm25(_viewModel.Pm25);
        var (_, statusUv) = ProgiJakosci.OcenUv(_viewModel.IndeksUv);

        _pin.Label = $"Kraków — {statusIndeksu}";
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
