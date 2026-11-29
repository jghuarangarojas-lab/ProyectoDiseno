using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MsServices.Application.DTOs;
using MsServices.Application.Services;
using MsServices.Domain.Entities;
using MsServices.Domain.Enums;
using MsServices.Domain.Exceptions;
using MsServices.Infrastructure.Pdf;
using MsServices.Infrastructure.Persistence;
using MsServices.Infrastructure.Persistence.Repositories;
using MsServices.Infrastructure.Storage;
using Xunit;

namespace MsServices.Tests;

public sealed class ProyectoServiceTests : IDisposable
{
    private readonly string _storageRoot = Path.Combine(Path.GetTempPath(), $"ms-services-test-{Guid.NewGuid():N}");
    private readonly SqliteConnection _connection;
    private readonly ServicesDbContext _db;
    private readonly ProyectoService _sut;
    private readonly ServicioCatalogo _servicio;

    public ProyectoServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ServicesDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new ServicesDbContext(options);
        _db.Database.EnsureCreated();

        _servicio = ServicioCatalogo.Crear(
            "Diseño integral", "Diseño e instalación de jardín", CategoriaServicio.Paisajismo, 4800m, null);
        _db.ServiciosCatalogo.Add(_servicio);
        _db.SaveChanges();

        var storage = new LocalFileStorageService(Options.Create(new LocalFileStorageOptions
        {
            RootPath = _storageRoot,
            BaseUrl = "/files"
        }));

        var pdf = new ContractPdfService(Options.Create(new ContractPdfOptions()));

        _sut = new ProyectoService(
            new ProyectoPaisajismoRepository(_db),
            new ServicioCatalogoRepository(_db),
            storage,
            pdf);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();

        if (Directory.Exists(_storageRoot))
            Directory.Delete(_storageRoot, recursive: true);
    }

    private Task<ProyectoDetailDto> CrearProyectoAsync() => _sut.CreateAsync(new CreateProyectoDto
    {
        ClienteId = Guid.NewGuid(),
        ServicioCatalogoId = _servicio.Id,
        NombreProyecto = "Jardín con estanque",
        DescripcionRequerimiento = "Jardín frontal con estanque y riego tecnificado",
        DireccionObra = "Lurín, Lima"
    });

    private async Task<ProyectoDetailDto> PrepararDisenoAprobadoAsync(decimal presupuesto = 3000m)
    {
        var creado = await CrearProyectoAsync();

        await _sut.UpdateProposalAsync(creado.Id, new UpdateProposalDto
        {
            PresupuestoTotal = presupuesto,
            DescripcionTecnica = "Especies nativas y riego por goteo.",
            AvanzarEstado = nameof(EstadoProyectoEnum.PresupuestoEnviado)
        });

        return await _sut.ApproveDesignAsync(creado.Id, new ApproveDesignDto
        {
            ComentariosCliente = "Diseño aprobado por el cliente"
        });
    }

    [Fact]
    public async Task CreateAsync_ConServicioInexistente_LanzaNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.CreateAsync(new CreateProyectoDto
        {
            ClienteId = Guid.NewGuid(),
            ServicioCatalogoId = Guid.NewGuid(),
            NombreProyecto = "X",
            DescripcionRequerimiento = "X",
            DireccionObra = "X"
        }));
    }

    [Fact]
    public async Task CreateAsync_ConServicioInactivo_EsRechazado()
    {
        _servicio.Desactivar();
        await _db.SaveChangesAsync();

        await Assert.ThrowsAsync<DomainException>(CrearProyectoAsync);
    }

    [Fact]
    public async Task CreateAsync_RegistraProyectoEnSolicitud()
    {
        var proyecto = await CrearProyectoAsync();

        Assert.Equal(EstadoProyectoEnum.Solicitud, proyecto.Estado);
        Assert.Equal("Jardín con estanque", proyecto.NombreProyecto);
        Assert.Equal(_servicio.Id, proyecto.ServicioCatalogoId);
        Assert.Single(await _sut.ListAsync(null, proyecto.ClienteId));
    }

    [Fact]
    public async Task SetInstallmentsAsync_SumaDistintaAlPresupuesto_EsRechazada()
    {
        var proyecto = await PrepararDisenoAprobadoAsync(3000m);

        var ex = await Assert.ThrowsAsync<DomainException>(() => _sut.SetInstallmentsAsync(
            proyecto.Id,
            new SetCustomInstallmentsDto
            {
                Cuotas =
                {
                    new CuotaInputDto
                    {
                        NumeroCuota = 1, Concepto = "Inicial", Monto = 1000m,
                        FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30))
                    },
                    new CuotaInputDto
                    {
                        NumeroCuota = 2, Concepto = "Final", Monto = 1500m,
                        FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(60))
                    }
                }
            }));

        Assert.Contains("presupuesto", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SetInstallmentsAsync_SumaExacta_RegistraCronogramaPersonalizado()
    {
        var proyecto = await PrepararDisenoAprobadoAsync(3000m);

        var cuotas = await _sut.SetInstallmentsAsync(proyecto.Id, new SetCustomInstallmentsDto
        {
            Cuotas =
            {
                new CuotaInputDto
                {
                    NumeroCuota = 1, Concepto = "Inicial", Monto = 1000m,
                    FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30))
                },
                new CuotaInputDto
                {
                    NumeroCuota = 2, Concepto = "Segunda", Monto = 1000m,
                    FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(60))
                },
                new CuotaInputDto
                {
                    NumeroCuota = 3, Concepto = "Final", Monto = 1000m,
                    FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(90))
                }
            }
        });

        Assert.Equal(3, cuotas.Count);
        Assert.Equal(3000m, cuotas.Sum(c => c.Monto));
        Assert.All(cuotas, c => Assert.Equal(EstadoPago.Pendiente, c.EstadoPago));
    }

    [Fact]
    public async Task SignContractAsync_SinDisenoAprobado_EsRechazado()
    {
        var proyecto = await CrearProyectoAsync();

        var ex = await Assert.ThrowsAsync<DomainException>(() => _sut.SignContractAsync(
            proyecto.Id,
            new SignContractDto { FirmaClienteBase64 = Convert.ToBase64String(CreateTinyPng()) },
            "127.0.0.1",
            "cliente@correo.com"));

        Assert.Contains("Diseño Aprobado", ex.Message);
    }

    [Fact]
    public async Task SignContractAsync_SinCuotas_EsRechazado()
    {
        var proyecto = await PrepararDisenoAprobadoAsync();

        await Assert.ThrowsAsync<DomainException>(() => _sut.SignContractAsync(
            proyecto.Id,
            new SignContractDto { FirmaClienteBase64 = Convert.ToBase64String(CreateTinyPng()) },
            "127.0.0.1",
            null));
    }

    [Fact]
    public async Task FlujoCompleto_AprobarDisenoCuotasFirmarYGenerarPdf()
    {
        var proyecto = await PrepararDisenoAprobadoAsync(3000m);

        await _sut.SetInstallmentsAsync(proyecto.Id, new SetCustomInstallmentsDto
        {
            Cuotas =
            {
                new CuotaInputDto
                {
                    NumeroCuota = 1, Concepto = "Inicial", Monto = 1500m,
                    FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30))
                },
                new CuotaInputDto
                {
                    NumeroCuota = 2, Concepto = "Final", Monto = 1500m,
                    FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(60))
                }
            }
        });

        var contrato = await _sut.SignContractAsync(
            proyecto.Id,
            new SignContractDto
            {
                FirmaClienteBase64 = $"data:image/png;base64,{Convert.ToBase64String(CreateTinyPng())}",
                CoordenadasGps = "-12.2167,-76.9333"
            },
            "203.0.113.10",
            "cliente@correo.com");

        Assert.Equal(proyecto.Id, contrato.ProyectoId);
        Assert.Equal("203.0.113.10", contrato.IpCliente);
        Assert.Equal("-12.2167,-76.9333", contrato.CoordenadasGps);
        Assert.Equal("cliente@correo.com", contrato.FirmadoPor);
        Assert.Equal(64, contrato.HashSha256.Length);

        var detalle = await _sut.GetByIdAsync(proyecto.Id);
        Assert.Equal(EstadoProyectoEnum.Contratado, detalle.Estado);
        Assert.NotNull(detalle.Contrato);

        var pdf = await _sut.GetContractPdfAsync(proyecto.Id);
        Assert.True(pdf.Content.Length > 1000);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf.Content, 0, 4));
        Assert.EndsWith(".pdf", pdf.FileName);
    }

    [Fact]
    public async Task AddFileAsync_ExtensionNoPermitida_EsRechazada()
    {
        var proyecto = await CrearProyectoAsync();

        await Assert.ThrowsAsync<DomainException>(() => _sut.AddFileAsync(
            proyecto.Id,
            TipoArchivo.FichaTecnica,
            "v1",
            new MemoryStream(new byte[] { 1, 2, 3 }),
            "documento.exe"));
    }

    [Fact]
    public async Task AddFileAsync_ExeRenombradoPdf_SeRechaza()
    {
        var proyecto = await CrearProyectoAsync();

        await Assert.ThrowsAsync<DomainException>(() => _sut.AddFileAsync(
            proyecto.Id,
            TipoArchivo.Plano2D,
            "v1",
            new MemoryStream(new byte[] { 0x4D, 0x5A, 0x90, 0x00 }),
            "plano-jardin.pdf"));
    }

    [Fact]
    public async Task AddFileAsync_ConPlanoValido_LoRegistra()
    {
        var proyecto = await CrearProyectoAsync();
        var pdf = System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\n% prueba");

        var archivo = await _sut.AddFileAsync(
            proyecto.Id,
            TipoArchivo.Plano2D,
            "v1",
            new MemoryStream(pdf),
            "plano-jardin.pdf");

        Assert.Equal(TipoArchivo.Plano2D, archivo.TipoArchivo);
        Assert.Equal("plano-jardin.pdf", archivo.NombreArchivo);
        Assert.StartsWith("/files/proyectos/", archivo.UrlArchivo);

        var archivos = await _sut.ListFilesAsync(proyecto.Id);
        Assert.Single(archivos);
    }

    private static byte[] CreateTinyPng() => Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");
}
