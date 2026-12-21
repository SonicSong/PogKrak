using System.ComponentModel;
using PogKrak.ViewModels;

namespace PogKrak.Views;

public partial class PanelDzielnicView : ContentView
{
    private GlownaViewModel? _podpietyViewModel;
    private uint _numerAnimacji;

    public PanelDzielnicView()
    {
        InitializeComponent();
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();

        if (_podpietyViewModel is not null)
            _podpietyViewModel.PropertyChanged -= OnViewModelPropertyChanged;

        _podpietyViewModel = BindingContext as GlownaViewModel;

        if (_podpietyViewModel is not null)
        {
            _podpietyViewModel.PropertyChanged += OnViewModelPropertyChanged;
            UstawStanNatychmiast(_podpietyViewModel.CzyMenuDzielnicOtwarte);
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(GlownaViewModel.CzyMenuDzielnicOtwarte) || _podpietyViewModel is null)
            return;

        bool otwarte = _podpietyViewModel.CzyMenuDzielnicOtwarte;
        MainThread.BeginInvokeOnMainThread(() => _ = AnimujPanelAsync(otwarte));
    }

    private void UstawStanNatychmiast(bool otwarte)
    {
        IsVisible = otwarte;
        TloPrzyciemnienia.Opacity = otwarte ? 1 : 0;
        KartaPanelu.TranslationX = otwarte ? 0 : 320;
    }

    private async Task AnimujPanelAsync(bool otworz)
    {
        uint biezacaAnimacja = ++_numerAnimacji;
        TloPrzyciemnienia.CancelAnimations();
        KartaPanelu.CancelAnimations();

        if (otworz)
        {
            IsVisible = true;
            await Task.WhenAll(
                TloPrzyciemnienia.FadeToAsync(1, 200, Easing.CubicOut),
                KartaPanelu.TranslateToAsync(0, 0, 220, Easing.CubicOut));
        }
        else
        {
            await Task.WhenAll(
                TloPrzyciemnienia.FadeToAsync(0, 170, Easing.CubicIn),
                KartaPanelu.TranslateToAsync(320, 0, 180, Easing.CubicIn));

            if (biezacaAnimacja == _numerAnimacji && _podpietyViewModel?.CzyMenuDzielnicOtwarte == false)
                IsVisible = false;
        }
    }
}
