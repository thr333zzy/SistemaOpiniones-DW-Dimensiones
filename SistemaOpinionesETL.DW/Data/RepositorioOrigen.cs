using Microsoft.Data.SqlClient;
using SistemaOpinionesETL.DW.Modelos;

namespace SistemaOpinionesETL.DW.Data;

/* Lectura (Extract) desde la base de datos transaccional SistemaOpinionesETL. */
public sealed class RepositorioOrigen : IDisposable
{
    private readonly SqlConnection _conexion;

    public RepositorioOrigen(string cadenaConexion)
    {
        _conexion = new SqlConnection(cadenaConexion);
        _conexion.Open();
    }

    public List<ClienteOrigen> ObtenerClientes()
    {
        var lista = new List<ClienteOrigen>();
        using var cmd = new SqlCommand(
            "SELECT id_cliente, nombre, email, telefono, fecha_registro FROM Clientes ORDER BY id_cliente", _conexion);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            lista.Add(new ClienteOrigen(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.GetDateTime(4)));
        }
        return lista;
    }

    public List<ProductoOrigen> ObtenerProductos()
    {
        var lista = new List<ProductoOrigen>();
        using var cmd = new SqlCommand(
            "SELECT id_producto, nombre_producto, categoria, precio FROM Productos ORDER BY id_producto", _conexion);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            lista.Add(new ProductoOrigen(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.GetDecimal(3)));
        }
        return lista;
    }

    public List<FuenteOrigen> ObtenerFuentes()
    {
        var lista = new List<FuenteOrigen>();
        using var cmd = new SqlCommand(
            "SELECT id_fuente, nombre_fuente, tipo_fuente FROM Fuentes_Datos ORDER BY id_fuente", _conexion);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            lista.Add(new FuenteOrigen(reader.GetInt32(0), reader.GetString(1), reader.GetString(2)));
        }
        return lista;
    }

    /* Rango de fechas presentes en el negocio: registros de clientes,
       opiniones consolidadas y ventas. Define el calendario de DimTiempo. */
    public (DateTime Desde, DateTime Hasta) ObtenerRangoFechas()
    {
        using var cmd = new SqlCommand(
            @"SELECT MIN(f) AS desde, MAX(f) AS hasta
              FROM (
                  SELECT MIN(fecha_registro) AS f FROM Clientes
                  UNION ALL SELECT MAX(fecha_registro) FROM Clientes
                  UNION ALL SELECT MIN(fecha_opinion) FROM Opiniones
                  UNION ALL SELECT MAX(fecha_opinion) FROM Opiniones
                  UNION ALL SELECT MIN(fecha_venta) FROM Ventas
                  UNION ALL SELECT MAX(fecha_venta) FROM Ventas
              ) fechas
              WHERE f IS NOT NULL", _conexion);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read() || reader.IsDBNull(0))
        {
            throw new InvalidOperationException("La base transaccional no contiene fechas; ejecute primero el Loader de la Actividad 1.");
        }
        return (reader.GetDateTime(0), reader.GetDateTime(1));
    }

    public void Dispose() => _conexion.Dispose();
}
