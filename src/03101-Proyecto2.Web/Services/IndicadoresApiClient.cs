using _03101_Proyecto2.Contracts.Indicadores;

namespace _03101_Proyecto2.Web.Services;

/// <summary>Cliente HTTP del endpoint de indicadores de la API (/api/indicadores).</summary>
public sealed class IndicadoresApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<IndicadoresResponse> ObtenerAsync(CancellationToken ct) =>
        ObtenerAsync<IndicadoresResponse>("api/indicadores", ct);
}
