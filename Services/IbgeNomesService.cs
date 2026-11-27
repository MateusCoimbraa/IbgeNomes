using System.Text.Json;
using IbgeNomes.Models;

namespace IbgeNomes.Services;

/// <summary>
/// Cliente da API de Nomes do IBGE (Censo 2022):
/// GET https://servicodados.ibge.gov.br/api/v3/nomes/2022/localidade/{id}
///
/// O parser é deliberadamente tolerante: aceita a resposta como objeto ou como
/// array, procura as listas de mulheres/homens/sobrenomes por vários nomes
/// possíveis de campo e lê cada item (nome, frequência, percentual) de forma
/// flexível. Assim a camada de Models permanece estável mesmo que a API mude
/// pequenos detalhes do JSON.
/// </summary>
public class IbgeNomesService
{
    private const string BaseUrl = "https://servicodados.ibge.gov.br/api/v3/nomes/2022/localidade";
    private static readonly string[] ChavesMulheres = { "mulheres", "feminino", "femininos", "f", "nomesFemininos" };
    private static readonly string[] ChavesHomens = { "homens", "masculino", "masculinos", "m", "nomesMasculinos" };
    private static readonly string[] ChavesSobrenomes = { "sobrenomes", "sobrenome", "surnames" };

    private readonly HttpClient _http;

    public IbgeNomesService(HttpClient http) => _http = http;

    public async Task<NomesLocalidade> ObterNomesAsync(int localidadeId, string nomeLocalidade, CancellationToken ct = default)
    {
        using var resposta = await _http.GetAsync($"{BaseUrl}/{localidadeId}", ct);
        resposta.EnsureSuccessStatusCode();

        await using var stream = await resposta.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        var raiz = doc.RootElement;
        if (raiz.ValueKind == JsonValueKind.Array && raiz.GetArrayLength() > 0 &&
            raiz[0].ValueKind == JsonValueKind.Object)
        {
            raiz = raiz[0];
        }

        var resultado = new NomesLocalidade
        {
            Localidade = nomeLocalidade,
            Mulheres = LerLista(raiz, ChavesMulheres),
            Homens = LerLista(raiz, ChavesHomens),
            Sobrenomes = LerLista(raiz, ChavesSobrenomes)
        };

        if (resultado.Mulheres.Count == 0 && resultado.Homens.Count == 0 && resultado.Sobrenomes.Count == 0)
        {
            var campos = raiz.ValueKind == JsonValueKind.Object
                ? string.Join(", ", raiz.EnumerateObject().Select(p => p.Name))
                : raiz.ValueKind.ToString();
            throw new InvalidOperationException(
                $"A API não retornou nomes para esta localidade (campos recebidos: {campos}).");
        }

        return resultado;
    }

    private static List<NomeFrequencia> LerLista(JsonElement raiz, string[] chaves)
    {
        if (raiz.ValueKind != JsonValueKind.Object) return new();

        foreach (var prop in raiz.EnumerateObject())
        {
            if (!chaves.Any(c => string.Equals(c, prop.Name, StringComparison.OrdinalIgnoreCase)))
                continue;

            var itens = EncontrarArray(prop.Value);
            if (itens is null) continue;

            var lista = new List<NomeFrequencia>();
            foreach (var item in itens.Value.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object) continue;
                var nome = LerTexto(item, "nome", "name");
                if (string.IsNullOrWhiteSpace(nome)) continue;

                lista.Add(new NomeFrequencia
                {
                    Nome = Capitalizar(nome),
                    Frequencia = (long)LerNumero(item, "frequencia", "quantidade", "freq", "populacao"),
                    Percentual = LerNumero(item, "percent", "percentual", "porcentagem"),
                    Posicao = (int)LerNumero(item, "rank", "ranking", "posicao")
                });
            }

            // Garante ordem por posição/frequência e preenche posição/proporção quando ausentes.
            lista = lista
                .OrderBy(n => n.Posicao == 0 ? int.MaxValue : n.Posicao)
                .ThenByDescending(n => n.Frequencia)
                .ToList();

            var maior = lista.Count > 0 ? Math.Max(lista[0].Frequencia, 1) : 1;
            for (int i = 0; i < lista.Count; i++)
            {
                if (lista[i].Posicao == 0) lista[i].Posicao = i + 1;
                lista[i].Proporcao = Math.Clamp((double)lista[i].Frequencia / maior, 0, 1);
            }
            return lista;
        }
        return new();
    }

    /// <summary>A lista pode vir direto como array ou dentro de um objeto (ex.: { "ranking": [...] }).</summary>
    private static JsonElement? EncontrarArray(JsonElement el)
    {
        if (el.ValueKind == JsonValueKind.Array) return el;
        if (el.ValueKind == JsonValueKind.Object)
        {
            foreach (var p in el.EnumerateObject())
                if (p.Value.ValueKind == JsonValueKind.Array) return p.Value;
        }
        return null;
    }

    private static string LerTexto(JsonElement item, params string[] chaves)
    {
        foreach (var p in item.EnumerateObject())
            if (chaves.Any(c => string.Equals(c, p.Name, StringComparison.OrdinalIgnoreCase)) &&
                p.Value.ValueKind == JsonValueKind.String)
                return p.Value.GetString() ?? "";
        return "";
    }

    private static double LerNumero(JsonElement item, params string[] chaves)
    {
        foreach (var p in item.EnumerateObject())
        {
            if (!chaves.Any(c => string.Equals(c, p.Name, StringComparison.OrdinalIgnoreCase))) continue;
            if (p.Value.ValueKind == JsonValueKind.Number && p.Value.TryGetDouble(out var d)) return d;
            if (p.Value.ValueKind == JsonValueKind.String &&
                double.TryParse(p.Value.GetString(), System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out var s)) return s;
        }
        return 0;
    }

    private static string Capitalizar(string texto) =>
        System.Globalization.CultureInfo.GetCultureInfo("pt-BR").TextInfo.ToTitleCase(texto.ToLowerInvariant());
}
