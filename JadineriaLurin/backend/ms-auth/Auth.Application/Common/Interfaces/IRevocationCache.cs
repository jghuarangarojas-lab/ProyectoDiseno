namespace Auth.Application.Common.Interfaces;

/// <summary>
/// Cache en memoria de JWT revocados. La base de datos sigue siendo la fuente
/// de verdad: sólo se cachean revocaciones confirmadas, nunca tokens válidos.
/// </summary>
public interface IRevocationCache
{
    bool IsRevoked(string jti);

    void MarkRevoked(string jti, DateTimeOffset expiresAt);
}
