namespace MsInventory.Domain.Enums;

/// <summary>Tipo de catálogo al que pertenece una categoría.</summary>
public enum TipoCatalogo
{
    Planta,
    Insumo
}

public enum TipoPlanta
{
    Ornamental,
    Frutal,
    Suculenta,
    CubreSuelos,
    Arbol
}

public enum EstadoLote
{
    EnGerminacion,
    Crecimiento,
    DisponibleVenta,
    Cuarentena,
    Agotado,
    Vencido
}

public enum CausaMerma
{
    Plaga,
    HongoEnfermedad,
    EstresHidrico,
    DanoMecanico,
    Vencimiento
}

public enum TipoInsumo
{
    Sustrato,
    Maceta,
    Fertilizante,
    Agroquimico,
    Herramienta
}

public enum NivelAlertaVencimiento
{
    Normal,
    PorVencer,
    Vencido
}

public enum TipoItemStock
{
    Especie,
    Insumo
}

/// <summary>
/// Parseo tolerantemente capitalizado de los enumeradores expuestos por la API.
/// Los DTO usan cadenas para que el contrato sea estable frente a reordenamientos.
/// </summary>
public static class InventoryEnumParser
{
    public static T Parse<T>(string? value, string campo) where T : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new Exceptions.DomainException($"El campo '{campo}' es obligatorio.");

        var text = Normalizar(value);
        foreach (var nombre in Enum.GetNames<T>())
        {
            if (string.Equals(Normalizar(nombre), text, StringComparison.Ordinal))
                return Enum.Parse<T>(nombre);
        }

        throw new Exceptions.DomainException(
            $"Valor inválido para '{campo}': '{value}'. Válidos: {string.Join(", ", Enum.GetNames<T>())}.");
    }

    public static T? ParseOptional<T>(string? value, string campo) where T : struct, Enum =>
        string.IsNullOrWhiteSpace(value) ? null : Parse<T>(value, campo);

    public static string ToCode<T>(T value) where T : struct, Enum => value.ToString();

    private static string Normalizar(string value) =>
        new string(value.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
}
