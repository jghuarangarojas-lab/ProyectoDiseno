namespace MsCommercial.Domain.Enums;

public enum TipoItem
{
    PlantaLote = 1,
    Insumo = 2
}

public static class TipoItemExtensions
{
    public static string ToCode(this TipoItem tipo) => tipo switch
    {
        TipoItem.PlantaLote => "PlantaLote",
        TipoItem.Insumo => "Insumo",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, null)
    };

    public static TipoItem FromCode(string? code)
    {
        var normalized = (code ?? string.Empty).Trim().ToUpperInvariant().Replace("_", string.Empty);
        return normalized switch
        {
            "" or "PLANTALOTE" or "PLANTA" => TipoItem.PlantaLote,
            "INSUMO" => TipoItem.Insumo,
            _ => throw new Exceptions.CommercialDomainException(
                $"Tipo de item inválido: '{code}'. Valores permitidos: PlantaLote, Insumo.")
        };
    }
}
