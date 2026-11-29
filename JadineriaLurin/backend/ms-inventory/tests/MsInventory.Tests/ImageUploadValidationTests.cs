using System;
using System.IO;
using MsInventory.Application.Validation;
using Xunit;

namespace MsInventory.Tests;

public class ImageUploadValidationTests
{
    [Theory]
    [InlineData("foto.jpg", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 })]
    [InlineData("foto.jpeg", new byte[] { 0xFF, 0xD8, 0xFF, 0xE1, 0x00, 0x10 })]
    [InlineData("foto.png", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })]
    public void RealMagicBytes_AreAccepted(string fileName, byte[] content)
    {
        using var stream = new MemoryStream(content);

        Assert.Null(ImageUploadValidation.Validate(stream, fileName));
        Assert.Equal(0, stream.Position);
    }

    [Fact]
    public void WebpMagicBytes_AreAccepted()
    {
        var webp = new byte[16];
        webp[0] = (byte)'R'; webp[1] = (byte)'I'; webp[2] = (byte)'F'; webp[3] = (byte)'F';
        webp[8] = (byte)'W'; webp[9] = (byte)'E'; webp[10] = (byte)'B'; webp[11] = (byte)'P';
        using var stream = new MemoryStream(webp);

        Assert.Null(ImageUploadValidation.Validate(stream, "foto.webp"));
    }

    [Fact]
    public void ExecutableRenamedAsJpeg_IsRejectedWithClearMessage()
    {
        using var stream = new MemoryStream(new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00 });

        var error = ImageUploadValidation.Validate(stream, "virus.jpg", "La evidencia");

        Assert.NotNull(error);
        Assert.Contains("no es una imagen", error, StringComparison.Ordinal);
    }

    [Fact]
    public void JpegBytesWithExeExtension_AreRejected()
    {
        using var stream = new MemoryStream(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });

        var error = ImageUploadValidation.Validate(stream, "foto.exe");

        Assert.NotNull(error);
        Assert.Contains("no permitida", error, StringComparison.Ordinal);
    }

    [Fact]
    public void FileOverTenMegabytes_IsRejected()
    {
        var contenido = new byte[ImageUploadValidation.MaxFileSizeBytes + 1];
        contenido[0] = 0xFF; contenido[1] = 0xD8; contenido[2] = 0xFF;
        using var stream = new MemoryStream(contenido);

        var error = ImageUploadValidation.Validate(stream, "foto.jpg", "La evidencia");

        Assert.NotNull(error);
        Assert.Contains("10 MB", error, StringComparison.Ordinal);
    }
}
