namespace Auth.Application.Common.Models;

public class EmailSettings
{
    public const string SectionName = "Email";

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool UseStartTls { get; set; } = true;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
    public string FromName { get; set; } = "ms-auth";

    /// <summary>Timeout por operación SMTP. Evita que una recuperación quede colgada.</summary>
    public int TimeoutSeconds { get; set; } = 4;
}
