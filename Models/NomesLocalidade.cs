namespace IbgeNomes.Models;

/// <summary>Um item de ranking (nome ou sobrenome) com sua frequência no Censo 2022.</summary>
public class NomeFrequencia
{
    public int Posicao { get; set; }
    public string Nome { get; set; } = "";
    public long Frequencia { get; set; }
    public double Percentual { get; set; }

    /// <summary>Fração (0 a 1) em relação ao 1º colocado; usada na barra proporcional.</summary>
    public double Proporcao { get; set; }

    public string FrequenciaFormatada => Frequencia.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));
}

/// <summary>Resultado da API de Nomes para uma localidade, já separado por categoria.</summary>
public class NomesLocalidade
{
    public string Localidade { get; set; } = "";
    public List<NomeFrequencia> Mulheres { get; set; } = new();
    public List<NomeFrequencia> Homens { get; set; } = new();
    public List<NomeFrequencia> Sobrenomes { get; set; } = new();
}
