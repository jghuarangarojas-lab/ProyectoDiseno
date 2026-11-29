using MsCommercial.Domain.Enums;
using MsCommercial.Domain.Exceptions;
using MsCommercial.Domain.ValueObjects;

namespace MsCommercial.Domain.Entities;

public class Venta
{
    /// <summary>IGV peruano incluido en el precio de catálogo.</summary>
    public const decimal TasaIgv = 0.18m;

    private readonly List<DetalleVenta> _detalles = new();

    public Guid Id { get; private set; }
    public string CodigoVenta { get; private set; } = null!;
    public Guid CajaTurnoId { get; private set; }
    public DateTime FechaVenta { get; private set; }
    public Guid? ClienteId { get; private set; }
    public string ClienteNombre { get; private set; } = null!;
    public ClienteTipoDoc ClienteTipoDoc { get; private set; }
    public string? ClienteNumeroDoc { get; private set; }
    public Guid CajeroId { get; private set; }
    public TipoVenta TipoVenta { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal DescuentoTotal { get; private set; }
    public decimal Igv { get; private set; }
    public decimal Total { get; private set; }
    public MedioPago MedioPago { get; private set; }
    public decimal MontoRecibido { get; private set; }
    public decimal Vuelto { get; private set; }
    public bool RequiereEnvio { get; private set; }

    public IReadOnlyCollection<DetalleVenta> Detalles => _detalles.AsReadOnly();

    public Comprobante? Comprobante { get; private set; }

    private Venta()
    {
    }

    public static Venta Crear(
        string codigoVenta,
        Guid cajaTurnoId,
        Guid cajeroId,
        Guid? clienteId,
        string clienteNombre,
        ClienteTipoDoc clienteTipoDoc,
        string? clienteNumeroDoc,
        TipoVenta tipoVenta,
        MedioPago medioPago,
        decimal montoRecibido,
        bool requiereEnvio,
        IReadOnlyList<ItemVentaInput> items,
        DescuentoMayorista politicaMayorista,
        DateTime? fechaVenta = null,
        Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(codigoVenta))
            throw new CommercialDomainException("El código de venta es obligatorio.");

        if (cajaTurnoId == Guid.Empty)
            throw new CommercialDomainException("La venta debe estar asociada a un turno de caja.");

        if (cajeroId == Guid.Empty)
            throw new CommercialDomainException("La venta debe registrar al cajero que la procesó.");

        if (items is null || items.Count == 0)
            throw new CommercialDomainException("La venta debe contener al menos un item.");

        politicaMayorista.Validar();

        var numeroDoc = NormalizarDocumento(clienteTipoDoc, clienteNumeroDoc);
        var nombreCliente = string.IsNullOrWhiteSpace(clienteNombre) ? "Cliente varios" : clienteNombre.Trim();

        var venta = new Venta
        {
            Id = id ?? Guid.NewGuid(),
            CodigoVenta = codigoVenta.Trim(),
            CajaTurnoId = cajaTurnoId,
            FechaVenta = (fechaVenta ?? DateTime.UtcNow).ToUniversalTime(),
            ClienteId = clienteId,
            ClienteNombre = nombreCliente,
            ClienteTipoDoc = clienteTipoDoc,
            ClienteNumeroDoc = numeroDoc,
            CajeroId = cajeroId,
            TipoVenta = tipoVenta,
            MedioPago = medioPago,
            RequiereEnvio = requiereEnvio
        };

        foreach (var item in items)
        {
            var descuento = tipoVenta == TipoVenta.Mayorista
                ? politicaMayorista.Calcular(item.PrecioUnitario, item.Cantidad)
                : 0m;

            venta._detalles.Add(new DetalleVenta(
                venta.Id,
                item.ProductoId,
                item.Sku,
                item.ProductoNombre,
                item.TipoItem,
                item.Cantidad,
                item.PrecioUnitario,
                descuento));
        }

        var total = Math.Round(venta._detalles.Sum(d => d.SubtotalItem), 2, MidpointRounding.AwayFromZero);

        // El precio de catálogo incluye IGV: se desagrega hacia atrás.
        var subtotal = Math.Round(total / (1m + TasaIgv), 2, MidpointRounding.AwayFromZero);

        venta.Total = total;
        venta.Subtotal = subtotal;
        venta.Igv = Math.Round(total - subtotal, 2, MidpointRounding.AwayFromZero);
        venta.DescuentoTotal = Math.Round(venta._detalles.Sum(d => d.DescuentoItem), 2, MidpointRounding.AwayFromZero);

        if (medioPago == MedioPago.Efectivo)
        {
            if (montoRecibido < total)
                throw new CommercialDomainException(
                    $"El monto recibido (S/ {montoRecibido:0.00}) es menor al total de la venta (S/ {total:0.00}).");

            venta.MontoRecibido = Math.Round(montoRecibido, 2, MidpointRounding.AwayFromZero);
            venta.Vuelto = Math.Round(montoRecibido - total, 2, MidpointRounding.AwayFromZero);
        }
        else
        {
            venta.MontoRecibido = total;
            venta.Vuelto = 0m;
        }

        return venta;
    }

    private static string? NormalizarDocumento(ClienteTipoDoc tipoDoc, string? numeroDoc)
    {
        var numero = string.IsNullOrWhiteSpace(numeroDoc) ? null : numeroDoc.Trim();

        switch (tipoDoc)
        {
            case ClienteTipoDoc.DNI:
                if (numero is null || numero.Length != 8 || !numero.All(char.IsDigit))
                    throw new CommercialDomainException("El DNI del cliente debe tener exactamente 8 dígitos.");
                return numero;

            case ClienteTipoDoc.RUC:
                if (numero is null || numero.Length != 11 || !numero.All(char.IsDigit))
                    throw new CommercialDomainException("El RUC del cliente debe tener exactamente 11 dígitos.");
                return numero;

            default:
                return numero;
        }
    }
}
