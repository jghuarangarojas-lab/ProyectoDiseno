using MsServices.Domain.Entities;
using MsServices.Domain.Enums;

namespace MsServices.Application.DTOs;

public static class DtoMapper
{
    public static ServicioCatalogoDto ToDto(this ServicioCatalogo servicio, decimal? precioActualizado = null) => new()
    {
        Id = servicio.Id,
        Nombre = servicio.Nombre,
        Descripcion = servicio.Descripcion,
        Categoria = servicio.Categoria,
        PrecioReferencial = precioActualizado ?? servicio.PrecioReferencial,
        ImagenUrl = servicio.ImagenUrl,
        Activo = servicio.Activo
    };

    public static ProyectoSummaryDto ToSummaryDto(this ProyectoPaisajismo proyecto) => new()
    {
        Id = proyecto.Id,
        CodigoProyecto = proyecto.CodigoProyecto,
        ClienteId = proyecto.ClienteId,
        ServicioCatalogoId = proyecto.ServicioCatalogoId,
        NombreProyecto = proyecto.NombreProyecto,
        DireccionObra = proyecto.DireccionObra,
        Estado = proyecto.Estado,
        PresupuestoTotal = proyecto.PresupuestoTotal,
        FechaCreacion = proyecto.FechaCreacion,
        TotalArchivos = proyecto.ArchivosTecnicos.Count,
        TotalCuotas = proyecto.Cuotas.Count,
        MontoPagado = proyecto.Cuotas
            .Where(c => c.EstadoPago == EstadoPago.Pagado)
            .Sum(c => c.Monto),
        TieneContrato = proyecto.Contrato is not null
    };

    public static ProyectoDetailDto ToDetailDto(this ProyectoPaisajismo proyecto) => new()
    {
        Id = proyecto.Id,
        CodigoProyecto = proyecto.CodigoProyecto,
        ClienteId = proyecto.ClienteId,
        ServicioCatalogoId = proyecto.ServicioCatalogoId,
        ServicioNombre = proyecto.ServicioCatalogo?.Nombre,
        NombreProyecto = proyecto.NombreProyecto,
        DescripcionRequerimiento = proyecto.DescripcionRequerimiento,
        DescripcionTecnica = proyecto.DescripcionTecnica,
        DireccionObra = proyecto.DireccionObra,
        PresupuestoTotal = proyecto.PresupuestoTotal,
        Estado = proyecto.Estado,
        FechaCreacion = proyecto.FechaCreacion,
        FechaActualizacion = proyecto.FechaActualizacion,
        ComentariosCliente = proyecto.ComentariosCliente,
        ArchivosTecnicos = proyecto.ArchivosTecnicos
            .OrderByDescending(a => a.FechaSubida)
            .Select(a => a.ToDto())
            .ToList(),
        Cuotas = proyecto.Cuotas
            .OrderBy(c => c.NumeroCuota)
            .Select(c => c.ToDto())
            .ToList(),
        Contrato = proyecto.Contrato?.ToDto()
    };

    public static ArchivoTecnicoDto ToDto(this ArchivoTecnico archivo) => new()
    {
        Id = archivo.Id,
        ProyectoId = archivo.ProyectoId,
        NombreArchivo = archivo.NombreArchivo,
        TipoArchivo = archivo.TipoArchivo,
        UrlArchivo = archivo.UrlArchivo,
        Version = archivo.Version,
        FechaSubida = archivo.FechaSubida
    };

    public static CuotaPagoDto ToDto(this CuotaPago cuota) => new()
    {
        Id = cuota.Id,
        ProyectoId = cuota.ProyectoId,
        NumeroCuota = cuota.NumeroCuota,
        Concepto = cuota.Concepto,
        Monto = cuota.Monto,
        FechaVencimiento = cuota.FechaVencimiento,
        EstadoPago = cuota.EstadoPago,
        FechaPago = cuota.FechaPago
    };

    public static ContratoDto ToDto(this Contrato contrato) => new()
    {
        Id = contrato.Id,
        ProyectoId = contrato.ProyectoId,
        FechaFirma = contrato.FechaFirma,
        IpCliente = contrato.IpCliente,
        CoordenadasGps = contrato.CoordenadasGps,
        HashSha256 = contrato.HashSha256,
        PdfUrl = contrato.PdfUrl,
        FirmadoPor = contrato.FirmadoPor
    };

    public static CitaCalendarioDto ToDto(this CitaMantenimiento cita) => new()
    {
        Id = cita.Id,
        ClienteId = cita.ClienteId,
        ProyectoId = cita.ProyectoId,
        JardineroId = cita.JardineroId,
        TipoServicio = cita.TipoServicio,
        FechaInicio = cita.FechaInicio,
        FechaFin = cita.FechaFin,
        Direccion = cita.Direccion,
        EstadoPago = cita.EstadoPago,
        EstadoCita = cita.EstadoCita,
        NotasCampo = cita.NotasCampo
    };
}
