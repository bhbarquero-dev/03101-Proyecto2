using _03101_Proyecto2.Api.Security;
using _03101_Proyecto2.Api.Services;
using _03101_Proyecto2.Contracts.Auth;
using _03101_Proyecto2.Contracts.Indicadores;
using Microsoft.AspNetCore.Mvc;

namespace _03101_Proyecto2.Api.Controllers;

/// <summary>Indicadores del dashboard (HU-06). Se calculan en cada solicitud, sin caché (CA-06.2).</summary>
[ApiController]
[Route("api/indicadores")]
public sealed class IndicadoresController(IndicadoresService indicadores) : ControllerBase
{
    /// <summary>
    /// Proyectos activos, tareas por estado, tareas del usuario conectado y avance por proyecto.
    /// El Administrador recibe además la carga de trabajo por usuario.
    /// </summary>
    /// <response code="200">Indicadores calculados con los datos actuales.</response>
    [HttpGet]
    [ProducesResponseType<IndicadoresResponse>(StatusCodes.Status200OK)]
    public Task<IndicadoresResponse> Obtener(CancellationToken ct) =>
        indicadores.ObtenerAsync(User.ObtenerIdUsuario(), User.IsInRole(Roles.Administrador), ct);
}
