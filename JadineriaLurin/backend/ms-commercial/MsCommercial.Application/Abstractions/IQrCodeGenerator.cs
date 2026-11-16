namespace MsCommercial.Application.Abstractions;

/// <summary>Genera la imagen PNG del código QR SUNAT.</summary>
public interface IQrCodeGenerator
{
    byte[] Generate(string content);
}
