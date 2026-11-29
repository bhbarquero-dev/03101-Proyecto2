using _03101_Proyecto2.Contracts.Usuarios;

namespace _03101_Proyecto2.Web.Services;

/// <summary>Cliente HTTP de los endpoints de usuarios de la API (/api/usuarios).</summary>
public sealed class UsuariosApiClient(HttpClient http) : ApiClientBase(http)
{
    private const string Ruta = "api/usuarios";

    public Task<IReadOnlyList<UsuarioDto>> ListarAsync(CancellationToken ct) =>
        ObtenerAsync<IReadOnlyList<UsuarioDto>>(Ruta, ct);

    public Task<ResultadoApi<UsuarioDto>> ObtenerAsync(int id, CancellationToken ct) =>
        EnviarAsync<UsuarioDto>(HttpMethod.Get, $"{Ruta}/{id}", null, ct);

    public Task<ResultadoApi<UsuarioDto>> CrearAsync(UsuarioRequest datos, CancellationToken ct) =>
        EnviarAsync<UsuarioDto>(HttpMethod.Post, Ruta, datos, ct);

    public Task<ResultadoApi<UsuarioDto>> ActualizarAsync(int id, UsuarioRequest datos, CancellationToken ct) =>
        EnviarAsync<UsuarioDto>(HttpMethod.Put, $"{Ruta}/{id}", datos, ct);

    public Task<ResultadoApi<object>> DesactivarAsync(int id, CancellationToken ct) =>
        EnviarAsync<object>(HttpMethod.Delete, $"{Ruta}/{id}", null, ct);
}
