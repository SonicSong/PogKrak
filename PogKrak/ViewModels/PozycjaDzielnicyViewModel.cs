using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PogKrak.Models;

namespace PogKrak.ViewModels;

public partial class PozycjaDzielnicyViewModel : ObservableObject
{
    private readonly Func<PozycjaDzielnicyViewModel, Task> _wybierzZListyAsync;
    private readonly Func<PozycjaDzielnicyViewModel, Task> _wybierzKafelekAsync;
    private readonly Action<PozycjaDzielnicyViewModel> _przelaczUlubiona;

    public PozycjaDzielnicyViewModel(
        Func<PozycjaDzielnicyViewModel, Task> wybierzZListyAsync,
        Func<PozycjaDzielnicyViewModel, Task> wybierzKafelekAsync,
        Action<PozycjaDzielnicyViewModel> przelaczUlubiona)
    {
        _wybierzZListyAsync = wybierzZListyAsync;
        _wybierzKafelekAsync = wybierzKafelekAsync;
        _przelaczUlubiona = przelaczUlubiona;
    }

    public ObszarKrakowa Obszar { get; init; }
    public string PelnaNazwa { get; init; } = "";
    public string KrotkaNazwa { get; init; } = "";
    public string Podpis { get; init; } = "";
    public double Szerokosc { get; init; }
    public double Dlugosc { get; init; }

    [ObservableProperty]
    private bool _czyWybrana;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SymbolGwiazdki))]
    [NotifyPropertyChangedFor(nameof(TekstUlubionePrzycisk))]
    private bool _czyUlubiona;

    public string SymbolGwiazdki => CzyUlubiona ? "★" : "☆";

    public string TekstUlubionePrzycisk => CzyUlubiona
        ? "★ W ulubionych (usuń)"
        : "☆ Dodaj do ulubionych";

    [RelayCommand]
    private Task WybierzZListy() => _wybierzZListyAsync(this);

    [RelayCommand]
    private Task WybierzKafelek() => _wybierzKafelekAsync(this);

    [RelayCommand]
    private void PrzelaczUlubiona() => _przelaczUlubiona(this);
}
