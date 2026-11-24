using System.ComponentModel.DataAnnotations;

namespace Auth.Application.DTOs;

public class LoginRequestDto
{
    [Required(ErrorMessage = "El usuario o correo es obligatorio.")]
    public string UsernameOrEmail { get; set; } = string.Empty;

    /// <summary>Alias conservado para clientes legacy que envían `username`.</summary>
    public string Username
    {
        get => UsernameOrEmail;
        set => UsernameOrEmail = value;
    }

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    public string Password { get; set; } = string.Empty;
}
