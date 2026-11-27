using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using IbgeNomes.Models;
using IbgeNomes.Services;

namespace IbgeNomes.ViewModels;

/// <summary>
/// Orquestra a consulta encadeada: Localidades (estados → municípios) → Nomes (Censo 2022).
/// A View só faz binding; toda a lógica de chamada às APIs fica aqui e nos Services.
/// </summary>
public class MainViewModel : INotifyPropertyChanged
{
    private readonly IbgeLocalidadesService _localidades;
    private readonly IbgeNomesService _nomes;
    private CancellationTokenSource? _cts;

    private Estado? _estadoSelecionado;
    private Municipio? _municipioSelecionado;
    private bool _carregando;
    private string _mensagem = "";
    private string _tituloResultado = "";
    private string _destaqueMulher = "—";
    private string _destaqueHomem = "—";
    private string _destaqueSobrenome = "—";

    public MainViewModel(IbgeLocalidadesService localidades, IbgeNomesService nomes)
    {
        _localidades = localidades;
        _nomes = nomes;
    }

    public ObservableCollection<Estado> Estados { get; } = new();
    public ObservableCollection<Municipio> Municipios { get; } = new();
    public ObservableCollection<NomeFrequencia> Mulheres { get; } = new();
    public ObservableCollection<NomeFrequencia> Homens { get; } = new();
    public ObservableCollection<NomeFrequencia> Sobrenomes { get; } = new();

    public Estado? EstadoSelecionado
    {
        get => _estadoSelecionado;
        set
        {
            if (Set(ref _estadoSelecionado, value) && value is not null)
                _ = AoSelecionarEstadoAsync(value);
        }
    }

    public Municipio? MunicipioSelecionado
    {
        get => _municipioSelecionado;
        set
        {
            if (Set(ref _municipioSelecionado, value) && value is not null && _estadoSelecionado is not null)
                _ = CarregarNomesAsync(value.Id, $"{value.Nome} - {_estadoSelecionado.Sigla}");
        }
    }

    public bool Carregando { get => _carregando; private set => Set(ref _carregando, value); }
    public string Mensagem
    {
        get => _mensagem;
        private set { if (Set(ref _mensagem, value)) OnChanged(nameof(TemMensagem)); }
    }
    public bool TemMensagem => !string.IsNullOrEmpty(_mensagem);
    public string TituloResultado { get => _tituloResultado; private set => Set(ref _tituloResultado, value); }
    public string DestaqueMulher { get => _destaqueMulher; private set => Set(ref _destaqueMulher, value); }
    public string DestaqueHomem { get => _destaqueHomem; private set => Set(ref _destaqueHomem, value); }
    public string DestaqueSobrenome { get => _destaqueSobrenome; private set => Set(ref _destaqueSobrenome, value); }

    /// <summary>Chamado ao abrir o app: popula o dropdown de estados.</summary>
    public async Task InicializarAsync()
    {
        if (Estados.Count > 0) return;
        Carregando = true;
        Mensagem = "";
        try
        {
            foreach (var e in await _localidades.ObterEstadosAsync())
                Estados.Add(e);
        }
        catch (Exception ex)
        {
            Mensagem = MensagemDeErro(ex, "Não foi possível carregar os estados.");
        }
        finally { Carregando = false; }
    }

    private async Task AoSelecionarEstadoAsync(Estado estado)
    {
        Municipios.Clear();
        _municipioSelecionado = null;
        OnChanged(nameof(MunicipioSelecionado));

        // Consulta automática dos nomes do estado e, em paralelo, carrega os municípios.
        var nomes = CarregarNomesAsync(estado.Id, $"{estado.Nome} ({estado.Sigla})");
        try
        {
            foreach (var m in await _localidades.ObterMunicipiosAsync(estado.Id))
                Municipios.Add(m);
        }
        catch (Exception ex)
        {
            Mensagem = MensagemDeErro(ex, "Não foi possível carregar os municípios.");
        }
        await nomes;
    }

    private async Task CarregarNomesAsync(int idLocalidade, string rotulo)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        Carregando = true;
        Mensagem = "";
        try
        {
            var r = await _nomes.ObterNomesAsync(idLocalidade, rotulo, ct);
            if (ct.IsCancellationRequested) return;

            Preencher(Mulheres, r.Mulheres);
            Preencher(Homens, r.Homens);
            Preencher(Sobrenomes, r.Sobrenomes);
            TituloResultado = $"Mais comuns em {r.Localidade}";
            DestaqueMulher = r.Mulheres.FirstOrDefault()?.Nome ?? "—";
            DestaqueHomem = r.Homens.FirstOrDefault()?.Nome ?? "—";
            DestaqueSobrenome = r.Sobrenomes.FirstOrDefault()?.Nome ?? "—";
        }
        catch (OperationCanceledException) { /* uma consulta mais nova substituiu esta */ }
        catch (Exception ex)
        {
            Mensagem = MensagemDeErro(ex, "Não foi possível consultar os nomes.");
        }
        finally
        {
            if (!ct.IsCancellationRequested) Carregando = false;
        }
    }

    private static void Preencher<T>(ObservableCollection<T> destino, IEnumerable<T> origem)
    {
        destino.Clear();
        foreach (var item in origem) destino.Add(item);
    }

    private static string MensagemDeErro(Exception ex, string padrao) => ex switch
    {
        HttpRequestException => $"{padrao} Verifique sua conexão com a internet e tente novamente.",
        TaskCanceledException => $"{padrao} A requisição demorou demais.",
        _ => $"{padrao} {ex.Message}"
    };

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnChanged([CallerMemberName] string? n = null) => PropertyChanged?.Invoke(this, new(n));
    private bool Set<T>(ref T campo, T valor, [CallerMemberName] string? n = null)
    {
        if (EqualityComparer<T>.Default.Equals(campo, valor)) return false;
        campo = valor;
        OnChanged(n);
        return true;
    }
}
