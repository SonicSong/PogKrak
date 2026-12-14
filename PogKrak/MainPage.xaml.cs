using PogKrak.ViewModels;

namespace PogKrak;

public partial class MainPage : ContentPage
{
    private readonly GlownaViewModel _viewModel;
    private bool _pobranoPrzyStarcie;

    public MainPage(GlownaViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_pobranoPrzyStarcie)
            return;

        _pobranoPrzyStarcie = true;
        await _viewModel.OdswiezCommand.ExecuteAsync(null);
    }
}