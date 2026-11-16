using MsCommercial.Domain.Enums;

namespace MsCommercial.Domain.Entities;

/// <summary>Correlativo secuencial por serie (B001, F001). Se incrementa de forma atómica.</summary>
public class SerieCorrelativo
{
    public string Serie { get; private set; } = null!;
    public int UltimoNumero { get; private set; }

    private SerieCorrelativo()
    {
    }

    public static SerieCorrelativo Crear(string serie, int ultimoNumero = 0)
    {
        if (string.IsNullOrWhiteSpace(serie))
            throw new Exceptions.CommercialDomainException("La serie del comprobante es obligatoria.");

        if (ultimoNumero < 0)
            throw new Exceptions.CommercialDomainException("El último correlativo no puede ser negativo.");

        return new SerieCorrelativo
        {
            Serie = serie.Trim().ToUpperInvariant(),
            UltimoNumero = ultimoNumero
        };
    }
}
