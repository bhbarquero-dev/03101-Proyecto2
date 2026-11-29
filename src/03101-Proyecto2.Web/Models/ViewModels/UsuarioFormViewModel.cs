using System.ComponentModel.DataAnnotations;
using _03101_Proyecto2.Contracts.Usuarios;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace _03101_Proyecto2.Web.Models.ViewModels;

/// <summary>
/// Formulario de nuevo usuario y de edición. Valida en el navegador el formato y las longitudes;
/// que el correo no esté registrado y que el rol exista lo decide la API (CA-03.2).
/// </summary>
public sealed class UsuarioFormViewModel
{
    /// <summary>Null en un usuario nuevo.</summary>
    public int? Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre admite como máximo 100 caracteres.")]
    [Display(Name = "Nombre completo")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [StringLength(256, ErrorMessage = "El correo admite como máximo 256 caracteres.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Seleccione el rol.")]
    [Display(Name = "Rol")]
    public int? IdRol { get; set; }

    /// <summary>Obligatoria al crear (lo revisa el controlador); al editar, vacía conserva la actual.</summary>
    [StringLength(100, MinimumLength = UsuarioRequest.LongitudMinimaContrasena,
        ErrorMessage = "La contraseña debe tener entre 8 y 100 caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string? Contrasena { get; set; }

    [Compare(nameof(Contrasena), ErrorMessage = "Las contraseñas no coinciden.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirmar contraseña")]
    public string? ConfirmarContrasena { get; set; }

    /// <summary>Datos de solo lectura para la pantalla de edición; no llegan en el formulario.</summary>
    [ValidateNever]
    public UsuarioDto? Actual { get; set; }

    /// <summary>Opciones del campo Rol; se cargan de la API.</summary>
    [ValidateNever]
    public IReadOnlyList<SelectListItem> Roles { get; set; } = [];

    public UsuarioRequest ARequest() => new()
    {
        Nombre = Nombre,
        Email = Email,
        Contrasena = string.IsNullOrEmpty(Contrasena) ? null : Contrasena,
        IdRol = IdRol
    };

    public static UsuarioFormViewModel Desde(UsuarioDto usuario) => new()
    {
        Id = usuario.Id,
        Nombre = usuario.Nombre,
        Email = usuario.Email,
        IdRol = usuario.IdRol,
        Actual = usuario
    };
}
