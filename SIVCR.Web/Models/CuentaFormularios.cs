using System.ComponentModel.DataAnnotations;

namespace SIVCR.Web.Models;

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "Ingresá tu nombre de usuario.")]
    [Display(Name = "Usuario")]
    public string NombreUsuario { get; set; } = "";

    [Required(ErrorMessage = "Ingresá tu contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Clave { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public sealed class RegistroViewModel
{
    [Required(ErrorMessage = "Ingresá un nombre de usuario.")]
    [StringLength(40, MinimumLength = 3,
        ErrorMessage = "El usuario debe tener entre 3 y 40 caracteres.")]
    [RegularExpression(@"^[\p{L}\p{N}._-]+$",
        ErrorMessage = "Usá letras, números, puntos, guiones o guiones bajos.")]
    [Display(Name = "Usuario")]
    public string NombreUsuario { get; set; } = "";

    [Required(ErrorMessage = "Ingresá una contraseña.")]
    [StringLength(128, MinimumLength = 12,
        ErrorMessage = "La contraseña debe tener entre 12 y 128 caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Clave { get; set; } = "";

    [Required(ErrorMessage = "Confirmá tu contraseña.")]
    [Compare(nameof(Clave), ErrorMessage = "Las contraseñas no coinciden.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirmar contraseña")]
    public string ConfirmarClave { get; set; } = "";
}