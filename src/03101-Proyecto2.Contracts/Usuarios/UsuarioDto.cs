namespace _03101_Proyecto2.Contracts.Usuarios;

/// <summary>
/// Usuario tal como lo devuelve la API (GET /api/usuarios). Nunca incluye la contraseña ni su hash.
/// ProyectosResponsable y TareasAbiertas muestran cuánto trabajo tiene a cargo antes de desactivarlo.
/// </summary>
public sealed record UsuarioDto(
    int Id,
    string Nombre,
    string Email,
    int IdRol,
    string Rol,
    bool Activo,
    DateTime FechaRegistro,
    int ProyectosResponsable,
    int TareasAbiertas);
