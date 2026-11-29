using _03101_Proyecto2.Api.Security;
using _03101_Proyecto2.Api.Services;
using _03101_Proyecto2.Contracts.Auth;
using _03101_Proyecto2.Contracts.Usuarios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace _03101_Proyecto2.Api.Controllers;

/// <summary>
/// Gestión de usuarios (HU-03). Todo el recurso es del Administrador: con un token de Usuario
/// cualquier solicitud responde 403 (CA-03.4), también las de lectura, porque exponen correos.
/// </summary>
[ApiController]
[Route("api/usuarios")]
[Authorize(Roles = Roles.Administrador)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class UsuariosController(UsuariosService usuarios) : ControllerBase
{
    /// <summary>Lista todos los usuarios, activos e inactivos.</summary>
    /// <response code="200">Lista de usuarios.</response>
    /// <response code="403">El usuario no es Administrador (CA-03.4).</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<UsuarioDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<UsuarioDto>> Listar(CancellationToken ct) => usuarios.ListarAsync(ct);

    /// <summary>Detalle de un usuario.</summary>
    /// <response code="200">El usuario.</response>
    /// <response code="403">El usuario no es Administrador.</response>
    /// <response code="404">El usuario no existe.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<UsuarioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UsuarioDto>> Obtener(int id, CancellationToken ct)
    {
        var usuario = await usuarios.ObtenerAsync(id, ct);
        return usuario is null ? NoEncontrado() : usuario;
    }

    /// <summary>Crea un usuario activo; la contraseña se guarda solo como hash (CA-03.1).</summary>
    /// <response code="201">Usuario creado; el encabezado Location apunta a su detalle.</response>
    /// <response code="400">Datos incompletos, correo ya registrado, contraseña corta o rol inexistente (CA-03.2).</response>
    /// <response code="403">El usuario no es Administrador (CA-03.4).</response>
    [HttpPost]
    [ProducesResponseType<UsuarioDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear(UsuarioRequest datos, CancellationToken ct)
    {
        var resultado = await usuarios.CrearAsync(datos, ct);
        return resultado.Estado == EstadoResultado.Exito
            ? CreatedAtAction(nameof(Obtener), new { id = resultado.Valor!.Id }, resultado.Valor)
            : Responder(resultado);
    }

    /// <summary>Actualiza un usuario. Una contraseña vacía conserva la actual; Activo = true lo reactiva.</summary>
    /// <response code="200">Usuario actualizado.</response>
    /// <response code="400">Datos inválidos, o el Administrador intenta quitarse su rol o desactivarse.</response>
    /// <response code="403">El usuario no es Administrador.</response>
    /// <response code="404">El usuario no existe.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType<UsuarioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Actualizar(int id, UsuarioRequest datos, CancellationToken ct) =>
        Responder(await usuarios.ActualizarAsync(id, datos, User.ObtenerIdUsuario(), ct));

    /// <summary>
    /// Desactiva un usuario (CA-03.3). Es una baja lógica: conserva su historial de proyectos y tareas,
    /// ya no puede iniciar sesión (CA-01.3) y deja de aparecer en las listas de asignación.
    /// </summary>
    /// <response code="204">Usuario desactivado (también si ya lo estaba).</response>
    /// <response code="400">El Administrador intenta desactivar su propia cuenta.</response>
    /// <response code="403">El usuario no es Administrador.</response>
    /// <response code="404">El usuario no existe.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Desactivar(int id, CancellationToken ct)
    {
        var resultado = await usuarios.DesactivarAsync(id, User.ObtenerIdUsuario(), ct);
        return resultado.Estado == EstadoResultado.Exito ? NoContent() : Responder(resultado);
    }

    private IActionResult Responder<T>(ResultadoServicio<T> resultado)
    {
        switch (resultado.Estado)
        {
            case EstadoResultado.Exito:
                return Ok(resultado.Valor);
            case EstadoResultado.NoEncontrado:
                return NoEncontrado();
            default:
                foreach (var (campo, mensajes) in resultado.Errores!)
                {
                    foreach (var mensaje in mensajes)
                    {
                        ModelState.AddModelError(campo, mensaje);
                    }
                }

                return ValidationProblem(ModelState);
        }
    }

    private ObjectResult NoEncontrado() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "El usuario no existe.");
}
