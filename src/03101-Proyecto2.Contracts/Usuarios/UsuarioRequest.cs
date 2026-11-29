using System.ComponentModel.DataAnnotations;

namespace _03101_Proyecto2.Contracts.Usuarios;

/// <summary>
/// Datos para crear (POST /api/usuarios) o editar (PUT /api/usuarios/{id}) un usuario.
/// La contraseña es obligatoria al crear; al editar, si viene vacía se conserva la actual.
/// </summary>
public sealed class UsuarioRequest
{
    /// <summary>Longitud mínima de la contraseña (CA-03.1).</summary>
    public const int LongitudMinimaContrasena = 8;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre admite como máximo 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [StringLength(256, ErrorMessage = "El correo admite como máximo 256 caracteres.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    public string Email { get; set; } = string.Empty;

    [StringLength(100, MinimumLength = LongitudMinimaContrasena,
        ErrorMessage = "La contraseña debe tener entre 8 y 100 caracteres.")]
    public string? Contrasena { get; set; }

    [Required(ErrorMessage = "El rol es obligatorio.")]
    [Range(1, int.MaxValue, ErrorMessage = "El rol es obligatorio.")]
    public int? IdRol { get; set; }

    /// <summary>
    /// Solo al editar: true reactiva una cuenta desactivada y null conserva el estado actual.
    /// Un usuario nuevo siempre queda activo; para desactivar se usa DELETE (CA-03.3).
    /// </summary>
    public bool? Activo { get; set; }
}
