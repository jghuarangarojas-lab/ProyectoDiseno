using QRCoder;

namespace MsCommercial.Infrastructure.Documents;

public sealed class QrCodeGenerator : Application.Abstractions.IQrCodeGenerator
{
    public byte[] Generate(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("El contenido del código QR es obligatorio.", nameof(content));

        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);
        using var qrCode = new PngByteQRCode(data);
        return qrCode.GetGraphic(10);
    }
}
