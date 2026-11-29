using System.Security.Cryptography;
using MsServices.Application.Abstractions;
using MsServices.Application.DTOs;
using MsServices.Application.Interfaces.Services;
using MsServices.Domain.Abstractions;
using MsServices.Domain.Entities;
using MsServices.Application.Validation;
using MsServices.Domain.Enums;
using MsServices.Domain.Exceptions;

namespace MsServices.Application.Services;

public sealed class ProyectoService : IProyectoService
{
    private const long MaxFileBytes = 25 * 1024 * 1024;
    private const long MaxSignatureBytes = 5 * 1024 * 1024;

    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".webp"
    };

    private static readonly HashSet<string> AllowedTechnicalExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".webp", ".pdf", ".dwg", ".dxf"
    };

    private readonly IProyectoPaisajismoRepository _proyectos;
    private readonly IServicioCatalogoRepository _catalogo;
    private readonly IFileStorageService _storage;
    private readonly IContractPdfService _contractPdf;

    public ProyectoService(
        IProyectoPaisajismoRepository proyectos,
        IServicioCatalogoRepository catalogo,
        IFileStorageService storage,
        IContractPdfService contractPdf)
    {
        _proyectos = proyectos;
        _catalogo = catalogo;
        _storage = storage;
        _contractPdf = contractPdf;
    }

    public async Task<ProyectoDetailDto> CreateAsync(
        CreateProyectoDto dto,
        CancellationToken cancellationToken = default)
    {
        var servicio = await _catalogo.GetByIdAsync(dto.ServicioCatalogoId, cancellationToken)
            ?? throw new NotFoundException($"No existe el servicio de catálogo {dto.ServicioCatalogoId}.");

        if (!servicio.Activo)
            throw new DomainException($"El servicio '{servicio.Nombre}' no está disponible en el catálogo.");

        var proyecto = ProyectoPaisajismo.Crear(
            dto.ClienteId,
            dto.ServicioCatalogoId,
            dto.NombreProyecto,
            dto.DescripcionRequerimiento,
            dto.DireccionObra,
            DateTime.UtcNow);

        await _proyectos.AddAsync(proyecto, cancellationToken);
        await _proyectos.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(proyecto.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<ProyectoSummaryDto>> ListAsync(
        EstadoProyectoEnum? estado,
        Guid? clienteId,
        CancellationToken cancellationToken = default)
    {
        var proyectos = await _proyectos.ListAsync(estado, clienteId, cancellationToken);
        return proyectos.Select(p => p.ToSummaryDto()).ToList();
    }

    public async Task<ProyectoDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var proyecto = await RequireAsync(id, cancellationToken);
        return proyecto.ToDetailDto();
    }

    public async Task<ProyectoDetailDto> UpdateProposalAsync(
        Guid id,
        UpdateProposalDto dto,
        CancellationToken cancellationToken = default)
    {
        var proyecto = await RequireAsync(id, cancellationToken);

        proyecto.RegistrarPropuesta(
            dto.PresupuestoTotal,
            dto.DescripcionTecnica,
            dto.AvanzarEstado,
            DateTime.UtcNow);

        await _proyectos.SaveChangesAsync(cancellationToken);
        return proyecto.ToDetailDto();
    }

    public async Task<ProyectoDetailDto> ApproveDesignAsync(
        Guid id,
        ApproveDesignDto dto,
        CancellationToken cancellationToken = default)
    {
        var proyecto = await RequireAsync(id, cancellationToken);

        proyecto.AprobarDiseno(dto.ComentariosCliente, DateTime.UtcNow);

        await _proyectos.SaveChangesAsync(cancellationToken);
        return proyecto.ToDetailDto();
    }

    public async Task<ArchivoTecnicoDto> AddFileAsync(
        Guid projectId,
        TipoArchivo tipoArchivo,
        string version,
        Stream content,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        var proyecto = await RequireAsync(projectId, cancellationToken);

        if (string.IsNullOrWhiteSpace(version))
            throw new DomainException("Debe indicar la versión del archivo (por ejemplo, v1, v2 o Rev-A).");

        if (content.CanSeek && content.Length == 0)
            throw new DomainException("El archivo está vacío.");

        if (content.CanSeek && content.Length > MaxFileBytes)
            throw new DomainException("El archivo supera el tamaño máximo permitido de 25 MB.");

        var extension = Path.GetExtension(fileName);
        if (!AllowedTechnicalExtensions.Contains(extension))
            throw new DomainException(
                $"Extensión de archivo no permitida: '{extension}'. Use: {string.Join(", ", AllowedTechnicalExtensions)}.");

        if (tipoArchivo == TipoArchivo.Render3D && !TechnicalFileValidator.EsImagen(extension))
            throw new DomainException("Los renders 3D deben ser imágenes (png, jpg, jpeg o webp).");

        var contenidoError = TechnicalFileValidator.Validate(content, fileName);
        if (contenidoError is not null)
            throw new DomainException(contenidoError);

        if (content.CanSeek)
            content.Position = 0;

        var url = await _storage.SaveAsync(
            content,
            fileName,
            $"proyectos/{proyecto.Id:N}/archivos",
            cancellationToken);

        var archivo = ArchivoTecnico.Crear(
            proyecto.Id,
            fileName,
            tipoArchivo,
            url,
            version,
            DateTime.UtcNow);

        proyecto.AgregarArchivo(archivo, DateTime.UtcNow);
        await _proyectos.SaveChangesAsync(cancellationToken);

        return archivo.ToDto();
    }

    public async Task<IReadOnlyList<ArchivoTecnicoDto>> ListFilesAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var proyecto = await RequireAsync(projectId, cancellationToken);
        return proyecto.ArchivosTecnicos
            .OrderByDescending(a => a.FechaSubida)
            .Select(a => a.ToDto())
            .ToList();
    }

    public async Task<IReadOnlyList<CuotaPagoDto>> SetInstallmentsAsync(
        Guid projectId,
        SetCustomInstallmentsDto dto,
        CancellationToken cancellationToken = default)
    {
        var proyecto = await RequireAsync(projectId, cancellationToken);

        if (proyecto.Cuotas.Any(c => c.EstadoPago == EstadoPago.Pagado))
            throw new DomainException(
                "No se puede reemplazar el cronograma porque ya existen cuotas pagadas. " +
                "Registre los ajustes como nuevas cuotas o anule el pago desde contraloría.");

        var cuotas = dto.Cuotas.Select(c => CuotaPago.Crear(
            proyecto.Id,
            c.NumeroCuota,
            c.Concepto,
            c.Monto,
            c.FechaVencimiento)).ToList();

        proyecto.EstablecerCuotas(cuotas, DateTime.UtcNow);
        await _proyectos.SaveChangesAsync(cancellationToken);

        return proyecto.Cuotas.OrderBy(c => c.NumeroCuota).Select(c => c.ToDto()).ToList();
    }

    public async Task<CuotaPagoDto> PayInstallmentAsync(
        Guid cuotaId,
        CancellationToken cancellationToken = default)
    {
        var cuota = await _proyectos.GetCuotaByIdAsync(cuotaId, cancellationToken)
            ?? throw new NotFoundException($"No existe la cuota {cuotaId}.");

        cuota.MarcarPagada(DateTime.UtcNow);
        await _proyectos.SaveChangesAsync(cancellationToken);

        return cuota.ToDto();
    }

    public async Task<ContratoDto> SignContractAsync(
        Guid projectId,
        SignContractDto dto,
        string clientIp,
        string? signedBy,
        CancellationToken cancellationToken = default)
    {
        var proyecto = await RequireAsync(projectId, cancellationToken);
        proyecto.AsegurarFirmaPermitida();

        var firmaBytes = DecodeSignature(dto.FirmaClienteBase64);
        var pdfBytes = await _contractPdf.GenerateAsync(proyecto, firmaBytes, signedBy, cancellationToken);

        if (pdfBytes.Length == 0)
            throw new DomainException("El generador de PDF devolvió un documento vacío.");

        await using var pdfStream = new MemoryStream(pdfBytes);
        var pdfUrl = await _storage.SaveAsync(
            pdfStream,
            $"contrato-{proyecto.CodigoProyecto}-{DateTime.UtcNow:yyyyMMddHHmmss}.pdf",
            $"proyectos/{proyecto.Id:N}/contratos",
            cancellationToken);

        var hash = Convert.ToHexString(SHA256.HashData(pdfBytes));
        var now = DateTime.UtcNow;

        var contrato = Contrato.Firmar(
            proyecto.Id,
            dto.FirmaClienteBase64,
            string.IsNullOrWhiteSpace(clientIp) ? "IP no disponible" : clientIp,
            dto.CoordenadasGps,
            hash,
            pdfUrl,
            signedBy,
            now);

        proyecto.AsignarContrato(contrato, now);
        proyecto.MarcarContratado(now);

        await _proyectos.SaveChangesAsync(cancellationToken);
        return contrato.ToDto();
    }

    public async Task<ContractPdfFileDto> GetContractPdfAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var proyecto = await RequireAsync(projectId, cancellationToken);
        var contrato = proyecto.Contrato
            ?? throw new NotFoundException($"El proyecto {projectId} aún no tiene un contrato firmado.");

        var bytes = await _storage.ReadAsync(contrato.PdfUrl, cancellationToken);
        return new ContractPdfFileDto
        {
            Content = bytes,
            FileName = $"contrato-{proyecto.CodigoProyecto}.pdf"
        };
    }

    private async Task<ProyectoPaisajismo> RequireAsync(Guid projectId, CancellationToken cancellationToken) =>
        await _proyectos.GetByIdAsync(projectId, cancellationToken)
        ?? throw new NotFoundException($"No existe el proyecto {projectId}.");

    private static byte[] DecodeSignature(string rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
            throw new DomainException("La firma del cliente es obligatoria.");

        var value = rawValue.Trim();
        var commaIndex = value.IndexOf(',', StringComparison.Ordinal);
        if (value.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && commaIndex > 0)
            value = value[(commaIndex + 1)..];

        value = value.Replace("\r", string.Empty).Replace("\n", string.Empty);

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(value);
        }
        catch (FormatException)
        {
            throw new DomainException("La firma enviada no es una imagen Base64 válida.");
        }

        if (bytes.Length == 0)
            throw new DomainException("La imagen de la firma está vacía.");

        if (bytes.Length > MaxSignatureBytes)
            throw new DomainException("La imagen de la firma supera el máximo permitido de 5 MB.");

        return bytes;
    }
}
