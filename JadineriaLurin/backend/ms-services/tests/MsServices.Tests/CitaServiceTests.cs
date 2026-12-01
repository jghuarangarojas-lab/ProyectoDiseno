using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MsServices.Application.DTOs;
using MsServices.Application.Services;
using MsServices.Domain.Entities;
using MsServices.Domain.Enums;
using MsServices.Domain.Exceptions;
using MsServices.Infrastructure.Persistence;
using MsServices.Infrastructure.Persistence.Repositories;
using Xunit;

namespace MsServices.Tests;

public sealed class CitaServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ServicesDbContext _db;
    private readonly CitaService _sut;
    private readonly Guid _jardineroId = Guid.NewGuid();
    // La agenda rechaza fechas pasadas: la base de las pruebas debe ser futura.
    private static readonly DateTime Base =
        DateTime.UtcNow.Date.AddDays(7).AddHours(9);

    public CitaServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ServicesDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new ServicesDbContext(options);
        _db.Database.EnsureCreated();

        _sut = new CitaService(
            new CitaMantenimientoRepository(_db),
            new ProyectoPaisajismoRepository(_db));
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private CreateCitaDto CrearDto(DateTime inicio, DateTime fin, Guid? jardineroId = null) => new()
    {
        ClienteId = Guid.NewGuid(),
        JardineroId = jardineroId ?? _jardineroId,
        TipoServicio = TipoServicioMantenimiento.Poda,
        FechaInicio = inicio,
        FechaFin = fin,
        Direccion = "Av. Los Jardines 123, Lurín",
        EstadoPago = EstadoPagoCita.Pendiente
    };

    [Fact]
    public async Task CreateAsync_SinSolapamiento_RegistraCita()
    {
        var cita = await _sut.CreateAsync(CrearDto(Base, Base.AddHours(2)));

        Assert.Equal(EstadoCita.Programada, cita.EstadoCita);
        Assert.Equal(_jardineroId, cita.JardineroId);
    }

    [Fact]
    public async Task CreateAsync_FechaPasada_LanzaDomainException()
    {
        var ayer = DateTime.UtcNow.AddDays(-1);

        var ex = await Assert.ThrowsAsync<DomainException>(
            () => _sut.CreateAsync(CrearDto(ayer, ayer.AddHours(1))));

        Assert.Contains("pasada", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateAsync_MismoJardineroMismoHorarioOtraDireccion_LanzaConflicto()
    {
        var primera = CrearDto(Base, Base.AddHours(2));
        primera.Direccion = "Av. Los Jardines 123, Lurín";
        await _sut.CreateAsync(primera);

        var segunda = CrearDto(Base, Base.AddHours(2));
        segunda.Direccion = "Calle Las Flores 456, Lurín";

        var ex = await Assert.ThrowsAsync<ConflictException>(
            () => _sut.CreateAsync(segunda));

        Assert.Contains("jardinero", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateAsync_ConJardineroOcupado_LanzaConflicto()
    {
        await _sut.CreateAsync(CrearDto(Base, Base.AddHours(2)));

        var ex = await Assert.ThrowsAsync<ConflictException>(
            () => _sut.CreateAsync(CrearDto(Base.AddHours(1), Base.AddHours(3))));

        Assert.Contains("jardinero", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateAsync_CitaAdyacente_NoEsConflicto()
    {
        await _sut.CreateAsync(CrearDto(Base, Base.AddHours(2)));

        var siguiente = await _sut.CreateAsync(CrearDto(Base.AddHours(2), Base.AddHours(4)));

        Assert.Equal(EstadoCita.Programada, siguiente.EstadoCita);
    }

    [Fact]
    public async Task CreateAsync_MismoHorarioOtroJardinero_EsPermitido()
    {
        await _sut.CreateAsync(CrearDto(Base, Base.AddHours(2)));

        var otra = await _sut.CreateAsync(
            CrearDto(Base, Base.AddHours(2), jardineroId: Guid.NewGuid()));

        Assert.Equal(EstadoCita.Programada, otra.EstadoCita);
    }

    [Fact]
    public async Task CreateAsync_CitaCanceladaNoBloquea()
    {
        var cita = await _sut.CreateAsync(CrearDto(Base, Base.AddHours(2)));

        await _sut.UpdateStatusAsync(cita.Id, new UpdateCitaStatusDto
        {
            EstadoCita = EstadoCita.Cancelada,
            NotasCampo = "Cliente canceló"
        });

        var nueva = await _sut.CreateAsync(CrearDto(Base.AddMinutes(30), Base.AddHours(2)));

        Assert.Equal(EstadoCita.Programada, nueva.EstadoCita);
    }

    [Fact]
    public async Task CreateAsync_ProyectoInexistente_LanzaNotFound()
    {
        var dto = CrearDto(Base, Base.AddHours(2));
        dto.ProyectoId = Guid.NewGuid();

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.CreateAsync(dto));
    }

    [Fact]
    public async Task ListAsync_FiltraPorJardineroYRango()
    {
        await _sut.CreateAsync(CrearDto(Base, Base.AddHours(1)));
        await _sut.CreateAsync(CrearDto(Base.AddDays(1), Base.AddDays(1).AddHours(1)));
        await _sut.CreateAsync(CrearDto(Base.AddDays(2), Base.AddDays(2).AddHours(1), Guid.NewGuid()));

        var delJardinero = await _sut.ListAsync(null, null, _jardineroId, null, null);
        Assert.Equal(2, delJardinero.Count);

        var delDia = await _sut.ListAsync(Base, Base.AddHours(12), null, null, null);
        Assert.Single(delDia);
    }

    [Fact]
    public async Task ListAsync_RangoInvalido_EsRechazado()
    {
        await Assert.ThrowsAsync<DomainException>(
            () => _sut.ListAsync(Base.AddHours(2), Base, null, null, null));
    }

    [Fact]
    public async Task UpdateStatusAsync_ActualizaEstadoPagoYNotas()
    {
        var cita = await _sut.CreateAsync(CrearDto(Base, Base.AddHours(2)));

        var actualizada = await _sut.UpdateStatusAsync(cita.Id, new UpdateCitaStatusDto
        {
            EstadoCita = EstadoCita.Completada,
            EstadoPago = EstadoPagoCita.Pagado,
            NotasCampo = "Trabajo concluido"
        });

        Assert.Equal(EstadoCita.Completada, actualizada.EstadoCita);
        Assert.Equal(EstadoPagoCita.Pagado, actualizada.EstadoPago);
        Assert.Equal("Trabajo concluido", actualizada.NotasCampo);
    }
}
