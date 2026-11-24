using Auth.Domain.Common;

namespace Auth.Domain.Entities;

public class Role : BaseEntity
{
    /// <summary>Código técnico del rol (ADMIN, CASHIER, ...).</summary>
    public string Name { get; private set; } = string.Empty;

    public string Codigo { get; private set; } = string.Empty;
    public string Nombre { get; private set; } = string.Empty;
    public string Descripcion { get; private set; } = string.Empty;

    public ICollection<User> Users { get; private set; } = new List<User>();
    public ICollection<UsuarioRol> UsuarioRoles { get; private set; } = new List<UsuarioRol>();
    public ICollection<RolPermiso> RolPermisos { get; private set; } = new List<RolPermiso>();

    private Role()
    {
    }

    public Role(string name) : this(name, null, null)
    {
    }

    public Role(string name, string? nombre, string? descripcion)
    {
        if (string.IsNullOrWhiteSpace(name) || !Names.All.Contains(name))
        {
            throw new Domain.Exceptions.DomainException($"El rol '{name}' no es válido.");
        }

        Name = name;
        Codigo = name;
        Nombre = string.IsNullOrWhiteSpace(nombre) ? Names.GetDisplayName(name) : nombre.Trim();
        Descripcion = string.IsNullOrWhiteSpace(descripcion) ? Names.GetDescription(name) : descripcion.Trim();
    }

    public static class Names
    {
        public const string Admin = "ADMIN";
        public const string Cashier = "CASHIER";
        public const string Botanist = "BOTANIST";
        public const string Gardener = "GARDENER";
        public const string Driver = "DRIVER";

        // Roles legacy que se conservan para no romper integraciones existentes.
        public const string Warehouse = "WAREHOUSE";
        public const string Delivery = "DELIVERY";

        public static readonly string[] BaseCodes =
        {
            Admin, Cashier, Botanist, Gardener, Driver
        };

        public static readonly IReadOnlyCollection<string> All =
            new[] { Admin, Cashier, Botanist, Gardener, Driver, Warehouse, Delivery };

        private static readonly IReadOnlyDictionary<string, string> DisplayNames =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [Admin] = "Administrador General",
                [Cashier] = "Cajero POS",
                [Botanist] = "Botánico / Encargado de Invernadero",
                [Gardener] = "Jardinero Técnico de Campo",
                [Driver] = "Repartidor Logístico",
                [Warehouse] = "Almacenero (legacy)",
                [Delivery] = "Repartidor (legacy)"
            };

        private static readonly IReadOnlyDictionary<string, string> Descriptions =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [Admin] = "Acceso total a la plataforma y administración de identidades.",
                [Cashier] = "Operación de punto de venta y consulta de catálogo.",
                [Botanist] = "Gestión de invernaderos, especies, riego e IoT.",
                [Gardener] = "Trabajo de campo, cultivos, servicios y mantenimiento.",
                [Driver] = "Planificación de rutas y entregas.",
                [Warehouse] = "Rol legacy de almacén, conservado por compatibilidad.",
                [Delivery] = "Rol legacy de reparto, conservado por compatibilidad."
            };

        public static string GetDisplayName(string code) =>
            DisplayNames.TryGetValue(code, out var value) ? value : code;

        public static string GetDescription(string code) =>
            Descriptions.TryGetValue(code, out var value) ? value : string.Empty;
    }
}
