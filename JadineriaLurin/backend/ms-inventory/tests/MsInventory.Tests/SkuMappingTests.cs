using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MsInventory.Application.Abstractions;
using MsInventory.Application.DTOs;
using MsInventory.Application.Interfaces;
using MsInventory.Application.Services;
using MsInventory.Domain.Abstractions;
using MsInventory.Domain.Entities;
using MsInventory.Domain.Enums;
using Moq;
using Xunit;

namespace MsInventory.Tests;

public class SkuMappingTests
{
    /// <summary>
    /// El POS envía product_plants.id en el lote de compensación; los lotes se
    /// indexan por especie_id. La resolución debe hacerse por SKU, no usar el
    /// id del producto como si fuera el de la especie.
    /// </summary>
    [Fact]
    public async Task ReleaseStockBatch_ResuelveLaEspeciePorSkuDelProducto()
    {
        var productoId = Guid.NewGuid();
        var especieId = Guid.NewGuid();
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var lote = LoteCultivo.Crear(
            "LOTE-SKU-1", especieId, 10, hoy.AddDays(-1), hoy.AddDays(30),
            EstadoLote.DisponibleVenta, "A", "N1", "M1");
        lote.DescontarStock(2);

        var repositorio = new Mock<IInventoryCatalogRepository>();
        repositorio
            .Setup(r => r.GetEspecieIdByProductIdAsync(productoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(especieId);
        repositorio
            .Setup(r => r.GetLotesDisponiblesParaEspecieAsync(especieId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<LoteCultivo> { lote });

        var servicio = new InventoryManagementService(
            repositorio.Object,
            Mock.Of<IFileStorageService>(),
            Mock.Of<IInventoryAlertNotifier>(),
            Mock.Of<IInventoryUnitOfWork>(),
            Mock.Of<IStockDeductionStore>());

        var resultado = await servicio.ReleaseStockBatchAsync(new ReleaseStockBatchDto
        {
            VentaId = Guid.NewGuid(),
            Items = new List<StockBatchItemDto>
            {
                new() { ProductoId = productoId, TipoItem = "Especie", Cantidad = 2 }
            }
        });

        Assert.Equal(10, lote.CantidadActual);
        Assert.Single(resultado.Items);
        repositorio.Verify(
            r => r.GetLotesDisponiblesParaEspecieAsync(especieId, It.IsAny<CancellationToken>()),
            Times.Once);
        repositorio.Verify(
            r => r.GetLotesDisponiblesParaEspecieAsync(productoId, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Descontar el último ejemplar deja el lote Agotado. La compensación debe
    /// reactivar ese lote exacto, no elegir otro disponible de la misma especie.
    /// </summary>
    [Fact]
    public async Task ReleaseStockBatch_ConCodigoLote_ReintegraLoteAgotadoExacto()
    {
        var productoId = Guid.NewGuid();
        var especieId = Guid.NewGuid();
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var agotado = LoteCultivo.Crear(
            "LOTE-AGOTADO", especieId, 2, hoy.AddDays(-1), hoy.AddDays(30),
            EstadoLote.DisponibleVenta, "A", "N1", "M1");
        agotado.DescontarStock(2);
        Assert.Equal(EstadoLote.Agotado, agotado.Estado);

        var repositorio = new Mock<IInventoryCatalogRepository>();
        repositorio
            .Setup(r => r.GetEspecieIdByProductIdAsync(productoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(especieId);
        repositorio
            .Setup(r => r.GetLoteByCodigoParaReintegroAsync("LOTE-AGOTADO", especieId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(agotado);

        var servicio = new InventoryManagementService(
            repositorio.Object,
            Mock.Of<IFileStorageService>(),
            Mock.Of<IInventoryAlertNotifier>(),
            Mock.Of<IInventoryUnitOfWork>(),
            Mock.Of<IStockDeductionStore>());

        var resultado = await servicio.ReleaseStockBatchAsync(new ReleaseStockBatchDto
        {
            VentaId = Guid.NewGuid(),
            Items = new List<StockBatchItemDto>
            {
                new() { ProductoId = productoId, TipoItem = "Especie", Cantidad = 2, CodigoLote = "LOTE-AGOTADO" }
            }
        });

        Assert.Equal(2, agotado.CantidadActual);
        Assert.Equal(EstadoLote.DisponibleVenta, agotado.Estado);
        Assert.Equal("LOTE-AGOTADO", resultado.Items[0].CodigoLote);
        repositorio.Verify(
            r => r.GetLotesDisponiblesParaEspecieAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
