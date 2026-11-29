using System.Security.Claims;
using _03101_Proyecto2.Contracts.Auth;
using _03101_Proyecto2.Contracts.Usuarios;
using _03101_Proyecto2.Web.Models.ViewModels;
using _03101_Proyecto2.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace _03101_Proyecto2.Web.Controllers;

/// <summary>
/// Gestión de usuarios (HU-03), solo para el Administrador. El menú oculta la opción al Usuario
/// (CA-07.1) y, si entra por la dirección, este atributo lo lleva a Acceso denegado; la API,
/// además, rechaza la solicitud con 403 (CA-03.4).
/// </summary>
[Authorize(Roles = Roles.Administrador)]
public sealed class UsuariosController(UsuariosApiClient usuariosApi, CatalogosApiClient catalogosApi) : Controller
{
    /// <summary>Clave de TempData para un aviso de error que muestra el layout.</summary>
    public const string ClaveError = "MensajeError";

    /// <summary>Id del Administrador que tiene la sesión, para no ofrecerle desactivarse a sí mismo.</summary>
    public static int? IdSesion(ClaimsPrincipal usuario) =>
        int.TryParse(usuario.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await usuariosApi.ListarAsync(ct));

    [HttpGet]
    public async Task<IActionResult> Crear(CancellationToken ct)
    {
        var modelo = new UsuarioFormViewModel();
        await CargarRolesAsync(modelo, ct);
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(UsuarioFormViewModel modelo, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(modelo.Contrasena))
        {
            ModelState.AddModelError(nameof(modelo.Contrasena), "La contraseña es obligatoria.");
        }

        if (ModelState.IsValid)
        {
            var resultado = await usuariosApi.CrearAsync(modelo.ARequest(), ct);
            if (resultado.Exitoso)
            {
                TempData[ProyectosController.ClaveMensaje] = $"Se creó el usuario «{resultado.Datos!.Nombre}».";
                return RedirectToAction(nameof(Index));
            }

            // 400: correo repetido, contraseña corta o rol inexistente, junto al campo (CA-03.2).
            ModelState.AgregarErroresApi<UsuarioFormViewModel>(resultado.Errores);
        }

        // Las contraseñas no se devuelven al navegador: hay que escribirlas de nuevo.
        modelo.Contrasena = modelo.ConfirmarContrasena = null;
        await CargarRolesAsync(modelo, ct);
        return View(modelo);
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id, CancellationToken ct)
    {
        var resultado = await usuariosApi.ObtenerAsync(id, ct);
        if (!resultado.Exitoso)
        {
            return UsuarioNoEncontrado();
        }

        var modelo = UsuarioFormViewModel.Desde(resultado.Datos!);
        await CargarRolesAsync(modelo, ct);
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(int id, UsuarioFormViewModel modelo, CancellationToken ct)
    {
        modelo.Id = id;
        if (ModelState.IsValid)
        {
            var resultado = await usuariosApi.ActualizarAsync(id, modelo.ARequest(), ct);
            if (resultado.Exitoso)
            {
                TempData[ProyectosController.ClaveMensaje] = "Se guardaron los cambios del usuario.";
                return RedirectToAction(nameof(Index));
            }

            if (resultado.NoEncontrado)
            {
                return UsuarioNoEncontrado();
            }

            ModelState.AgregarErroresApi<UsuarioFormViewModel>(resultado.Errores);
        }

        var actual = await usuariosApi.ObtenerAsync(id, ct);
        if (!actual.Exitoso)
        {
            return UsuarioNoEncontrado();
        }

        modelo.Actual = actual.Datos;
        modelo.Contrasena = modelo.ConfirmarContrasena = null;
        await CargarRolesAsync(modelo, ct);
        return View(modelo);
    }

    /// <summary>Baja lógica (CA-03.3): la cuenta ya no inicia sesión, pero conserva su historial.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desactivar(int id, CancellationToken ct)
    {
        var resultado = await usuariosApi.DesactivarAsync(id, ct);
        if (resultado.NoEncontrado)
        {
            return UsuarioNoEncontrado();
        }

        if (resultado.Exitoso)
        {
            TempData[ProyectosController.ClaveMensaje] = "El usuario quedó inactivo y ya no puede iniciar sesión.";
        }
        else
        {
            TempData[ClaveError] = PrimerError(resultado.Errores) ?? "No se pudo desactivar el usuario.";
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Vuelve a activar una cuenta: se reenvían sus datos actuales con Activo = true.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivar(int id, CancellationToken ct)
    {
        var actual = await usuariosApi.ObtenerAsync(id, ct);
        if (!actual.Exitoso)
        {
            return UsuarioNoEncontrado();
        }

        var datos = actual.Datos!;
        var resultado = await usuariosApi.ActualizarAsync(id, new UsuarioRequest
        {
            Nombre = datos.Nombre,
            Email = datos.Email,
            IdRol = datos.IdRol,
            Activo = true
        }, ct);

        if (resultado.Exitoso)
        {
            TempData[ProyectosController.ClaveMensaje] = $"«{datos.Nombre}» puede volver a iniciar sesión.";
        }
        else
        {
            TempData[ClaveError] = PrimerError(resultado.Errores) ?? "No se pudo reactivar el usuario.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task CargarRolesAsync(UsuarioFormViewModel modelo, CancellationToken ct)
    {
        var catalogos = await catalogosApi.ObtenerAsync(ct);
        modelo.Roles = catalogos.Roles
            .Select(r => new SelectListItem(r.Nombre, r.Id.ToString()))
            .ToList();
    }

    private static string? PrimerError(IReadOnlyDictionary<string, string[]>? errores) =>
        errores?.Values.SelectMany(m => m).FirstOrDefault();

    private ViewResult UsuarioNoEncontrado()
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        return View("NoEncontrado");
    }
}
