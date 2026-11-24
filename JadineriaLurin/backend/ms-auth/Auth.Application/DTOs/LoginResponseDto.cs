namespace Auth.Application.DTOs;

public class LoginResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public AuthenticatedUserDto User { get; set; } = new();

    // Compatibilidad con el contrato legacy del frontend POS.
    public string Token
    {
        get => AccessToken;
        set => AccessToken = value;
    }

    public string Username
    {
        get => User.Username;
        set => User.Username = value;
    }

    public string Email
    {
        get => User.Email;
        set => User.Email = value;
    }

    public string Role
    {
        get => User.Roles.FirstOrDefault() ?? string.Empty;
        set
        {
            if (!string.IsNullOrWhiteSpace(value) && User.Roles.Count == 0)
            {
                User.Roles.Add(value);
            }
        }
    }

    public DateTime ExpiresAtUtc
    {
        get => ExpiresAt;
        set => ExpiresAt = value;
    }
}
