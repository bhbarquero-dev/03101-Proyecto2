using System.Linq.Expressions;
using _03101_Proyecto2.Api.Data;
using _03101_Proyecto2.Api.Entities;
using _03101_Proyecto2.Contracts.Usuarios;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace _03101_Proyecto2.Api.Services;

/// <summary>Reglas de negocio de la gestión de usuarios (HU-03). Solo el Administrador llega aquí.</summary>
public sealed class UsuariosService(GestionProyectosContext db, IPasswordHasher<Usuario> hasher)
{
    private static readonly int[] EstadosAbiertos = [Estado.Ids.Pendiente, Estado.Ids.EnProgreso];

    /// <summary>Proyección a DTO en una sola consulta: nombre del rol y conteos, sin el hash de la contraseña.</summary>
    private static readonly Expression<Func<Usuario, UsuarioDto>> ADto = u => new UsuarioDto(
        u.Id,
        u.Nombre,
        u.Email,
        u.IdRol,
        u.Rol.Nombre,
        u.Activo,
        u.FechaRegistro,
        u.ProyectosResponsable.Count(p => p.IdEstado == Estado.Ids.Activo),
        u.TareasAsignadas.Count(t => EstadosAbiertos.Contains(t.IdEstado)));

    /// <summary>Lista los usuarios: los activos primero y luego por nombre.</summary>
    public async Task<IReadOnlyList<UsuarioDto>> ListarAsync(CancellationToken ct) =>
        await db.Usuarios.AsNoTracking()
            .OrderByDescending(u => u.Activo)
            .ThenBy(u => u.Nombre)
            .Select(ADto)
            .ToListAsync(ct);

    public Task<UsuarioDto?> ObtenerAsync(int id, CancellationToken ct) =>
        db.Usuarios.AsNoTracking().Where(u => u.Id == id).Select(ADto).SingleOrDefaultAsync(ct);

    /// <summary>Crea el usuario activo; la contraseña se guarda solo como hash PBKDF2 (CA-03.1).</summary>
    public async Task<ResultadoServicio<UsuarioDto>> CrearAsync(UsuarioRequest datos, CancellationToken ct)
    {
        var errores = new Dictionary<string, string[]>();
        if (string.IsNullOrEmpty(datos.Contrasena))
        {
            errores[nameof(UsuarioRequest.Contrasena)] = ["La contraseña es obligatoria."];
        }

        await ValidarAsync(datos, idActual: null, errores, ct);
        if (errores.Count > 0)
        {
            return ResultadoServicio<UsuarioDto>.Invalido(errores);
        }

        var usuario = new Usuario { Activo = true };
        Copiar(datos, usuario);
        usuario.ContrasenaHash = hasher.HashPassword(usuario, datos.Contrasena!);
        db.Usuarios.Add(usuario);

        // El Id lo asigna SQL Server al guardar; por eso se lee después, a través de la función.
        return await GuardarAsync(() => usuario.Id, ct);
    }

    /// <summary>
    /// Actualiza nombre, correo y rol; cambia la contraseña solo si viene una nueva y reactiva la
    /// cuenta si Activo es true. El Administrador no puede quitarse su propio rol ni desactivarse,
    /// para que el sistema no se quede sin nadie que lo administre.
    /// </summary>
    public async Task<ResultadoServicio<UsuarioDto>> ActualizarAsync(
        int id, UsuarioRequest datos, int idSolicitante, CancellationToken ct)
    {
        var usuario = await db.Usuarios.SingleOrDefaultAsync(u => u.Id == id, ct);
        if (usuario is null)
        {
            return ResultadoServicio<UsuarioDto>.NoEncontrado();
        }

        var errores = new Dictionary<string, string[]>();
        if (id == idSolicitante && datos.IdRol != Rol.Ids.Administrador)
        {
            errores[nameof(UsuarioRequest.IdRol)] = ["No puede quitarse el rol de Administrador a sí mismo."];
        }

        if (id == idSolicitante && datos.Activo == false)
        {
            errores[nameof(UsuarioRequest.Activo)] = ["No puede desactivar su propia cuenta."];
        }

        await ValidarAsync(datos, id, errores, ct);
        if (errores.Count > 0)
        {
            return ResultadoServicio<UsuarioDto>.Invalido(errores);
        }

        Copiar(datos, usuario);
        if (!string.IsNullOrEmpty(datos.Contrasena))
        {
            usuario.ContrasenaHash = hasher.HashPassword(usuario, datos.Contrasena);
        }

        if (datos.Activo is { } activo)
        {
            usuario.Activo = activo;
        }

        return await GuardarAsync(() => id, ct);
    }

    /// <summary>
    /// Baja lógica (CA-03.3): Activo pasa a falso y el usuario conserva sus proyectos y tareas.
    /// Desactivar una cuenta ya inactiva no es un error.
    /// </summary>
    public async Task<ResultadoServicio<bool>> DesactivarAsync(int id, int idSolicitante, CancellationToken ct)
    {
        if (id == idSolicitante)
        {
            return ResultadoServicio<bool>.Invalido(nameof(UsuarioRequest.Activo), "No puede desactivar su propia cuenta.");
        }

        var usuario = await db.Usuarios.SingleOrDefaultAsync(u => u.Id == id, ct);
        if (usuario is null)
        {
            return ResultadoServicio<bool>.NoEncontrado();
        }

        if (usuario.Activo)
        {
            usuario.Activo = false;
            await db.SaveChangesAsync(ct);
        }

        return ResultadoServicio<bool>.Exito(true);
    }

    /// <summary>Correo no registrado por otro usuario y rol existente (CA-03.2).</summary>
    private async Task ValidarAsync(UsuarioRequest datos, int? idActual, Dictionary<string, string[]> errores, CancellationToken ct)
    {
        var email = NormalizarEmail(datos.Email);
        if (await db.Usuarios.AnyAsync(u => u.Email == email && u.Id != idActual, ct))
        {
            errores[nameof(UsuarioRequest.Email)] = [CorreoRegistrado];
        }

        if (!await db.Roles.AnyAsync(r => r.Id == datos.IdRol, ct))
        {
            errores[nameof(UsuarioRequest.IdRol)] = ["El rol no existe."];
        }
    }

    /// <summary>
    /// Guarda los cambios. Si otra solicitud registró el mismo correo entre la validación y el guardado,
    /// el índice único UQ_Usuarios_Email lo rechaza y se responde igual que en la validación.
    /// </summary>
    private async Task<ResultadoServicio<UsuarioDto>> GuardarAsync(Func<int> id, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return ResultadoServicio<UsuarioDto>.Invalido(nameof(UsuarioRequest.Email), CorreoRegistrado);
        }

        var dto = await db.Usuarios.AsNoTracking().Where(u => u.Id == id()).Select(ADto).SingleAsync(ct);
        return ResultadoServicio<UsuarioDto>.Exito(dto);
    }

    private const string CorreoRegistrado = "Ya existe un usuario con ese correo.";

    /// <summary>El correo es el identificador de inicio de sesión: se guarda sin espacios y en minúsculas.</summary>
    private static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();

    private static void Copiar(UsuarioRequest datos, Usuario usuario)
    {
        usuario.Nombre = datos.Nombre.Trim();
        usuario.Email = NormalizarEmail(datos.Email);
        usuario.IdRol = datos.IdRol!.Value;
    }
}
