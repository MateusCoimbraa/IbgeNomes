using IbgeNomes.ViewModels;

namespace IbgeNomes.Views;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _vm;
    private char _aba = 'M';

    public MainPage(MainViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
        AtualizarAba();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.InicializarAsync();
    }

    private void OnAbaClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: string p } && p.Length == 1)
        {
            _aba = p[0];
            AtualizarAba();
        }
    }

    private void AtualizarAba()
    {
        ListaNomes.ItemsSource = _aba switch
        {
            'H' => _vm.Homens,
            'S' => _vm.Sobrenomes,
            _ => _vm.Mulheres
        };

        Destacar(BtnMulheres, _aba == 'M');
        Destacar(BtnHomens, _aba == 'H');
        Destacar(BtnSobrenomes, _aba == 'S');
    }

    private static void Destacar(Button b, bool ativo)
    {
        b.BackgroundColor = ativo ? Color.FromArgb("#3A86FF") : Color.FromArgb("#E3E8F2");
        b.TextColor = ativo ? Colors.White : Color.FromArgb("#14213D");
    }
}
