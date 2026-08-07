namespace SistemaOpinionesETL.DW.Modelos;

public sealed record ClienteOrigen(int IdCliente, string Nombre, string Email, string? Telefono, DateTime FechaRegistro);

public sealed record ProductoOrigen(int IdProducto, string NombreProducto, string? Categoria, decimal Precio);

public sealed record FuenteOrigen(int IdFuente, string NombreFuente, string TipoFuente);
