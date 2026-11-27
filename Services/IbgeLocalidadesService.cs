using System.Net.Http.Json;
using IbgeNomes.Models;

namespace IbgeNomes.Services;

/// <summary>Cliente da API de Localidades do IBGE (estados e municípios).</summary>
public class IbgeLocalidadesService
{
    private const string BaseUrl = "https://servicodados.ibge.gov.br/api/v1/localidades";
    private readonly HttpClient _http;

    public IbgeLocalidadesService(HttpClient http) => _http = http;

    public async Task<List<Estado>> ObterEstadosAsync(CancellationToken ct = default)
    {
        var estados = await _http.GetFromJsonAsync<List<Estado>>($"{BaseUrl}/estados?orderBy=nome", ct);
        return estados ?? new List<Estado>();
    }

    /// <summary>Busca só os municípios da UF escolhida (evita baixar os 5.570 de uma vez).</summary>
    public async Task<List<Municipio>> ObterMunicipiosAsync(int estadoId, CancellationToken ct = default)
    {
        var municipios = await _http.GetFromJsonAsync<List<Municipio>>(
            $"{BaseUrl}/estados/{estadoId}/municipios?orderBy=nome", ct);
        return municipios ?? new List<Municipio>();
    }
}
