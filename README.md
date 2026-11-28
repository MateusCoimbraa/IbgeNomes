# Nomes do Brasil — IBGE Data Insights

Aplicativo **.NET MAUI (Android)** que consome **duas APIs públicas do IBGE em cadeia** para responder:
*"Quais são os nomes mais comuns de homens e mulheres em cada estado ou município brasileiro?"*

## Integrantes
> - Mateus Coimbra de Oliveira
> - Maria Fernanda Candido Dionisio

## Vídeo de demonstração

- Link: [Assistir no Google Drive](https://drive.google.com/file/d/1cTn-8lM1voQpwClLJnYEvJoQC9-Fkmu8/view?usp=sharing)

## Como funciona (consulta encadeada)

1. Ao abrir, o app chama a API de **Localidades** e popula o `Picker` de **Estados**.
2. Ao escolher um estado, o app (a) consulta automaticamente a API de **Nomes** com o `id` do estado e (b) carrega os municípios daquele estado no segundo `Picker`.
3. Ao escolher um município, o app consulta a API de **Nomes** com o `id` do município.
4. O JSON é separado em **Mulheres**, **Homens** e **Sobrenomes**: um resumo com o 1º de cada lista e uma lista rolável (`CollectionView`) com posição, nome, quantidade de pessoas e barra proporcional ao 1º colocado.

| API | Endpoint |
|---|---|
| Localidades — estados | `https://servicodados.ibge.gov.br/api/v1/localidades/estados` |
| Localidades — municípios do estado | `https://servicodados.ibge.gov.br/api/v1/localidades/estados/{id}/municipios` |
| Nomes — Censo 2022 | `https://servicodados.ibge.gov.br/api/v3/nomes/2022/localidade/{id_localidade}` |

Os municípios são buscados por estado (em vez de baixar os ~5.570 de uma vez) para a tela responder rápido.

## Arquitetura em camadas

```
IbgeNomes/
├── Models/                      Camada de Modelos
│   ├── Localidade.cs            Estado, Municipio
│   └── NomesLocalidade.cs       NomesLocalidade, NomeFrequencia
├── Services/                    Camada de Serviços / Integração
│   ├── IbgeLocalidadesService.cs  HttpClient + JSON das Localidades
│   └── IbgeNomesService.cs        HttpClient + JSON dos Nomes
├── ViewModels/
│   └── MainViewModel.cs         Orquestra a consulta encadeada (binding)
├── Views/                       Camada de Apresentação
│   ├── MainPage.xaml            Pickers, resumo, abas e CollectionView
│   └── MainPage.xaml.cs
├── MauiProgram.cs               Injeção de dependência (HttpClient, ViewModel, View)
└── Platforms/Android/
```

## Como executar

Pré-requisitos: **.NET 8 SDK** e a workload MAUI (`dotnet workload install maui`), mais Android SDK/emulador (Visual Studio 2022 com "Desenvolvimento para dispositivos móveis com .NET" ou VS Code + extensão .NET MAUI).

```bash
git clone <URL-DO-REPOSITORIO>
cd IbgeNomes
dotnet build -t:Run -f net10.0-android
```

Ou abra `IbgeNomes.csproj` no Visual Studio, escolha um emulador Android e pressione F5. O dispositivo precisa de acesso à internet.