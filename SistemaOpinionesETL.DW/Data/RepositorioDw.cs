using System.Data;
using Microsoft.Data.SqlClient;
using SistemaOpinionesETL.DW.Modelos;

namespace SistemaOpinionesETL.DW.Data;

/* Carga (Load) hacia el Data Warehouse SistemaOpinionesDW.
   Cada dimension se carga con MERGE: inserta registros nuevos y
   actualiza los existentes (SCD Tipo 1). OUTPUT $action permite
   distinguir si la fila fue insertada o actualizada. */
public sealed class RepositorioDw : IDisposable
{
    private readonly SqlConnection _conexion;

    public RepositorioDw(string cadenaConexion)
    {
        _conexion = new SqlConnection(cadenaConexion);
        _conexion.Open();
    }

    private string EjecutarMerge(SqlCommand cmd)
    {
        var accion = cmd.ExecuteScalar()?.ToString();
        return accion switch
        {
            "INSERT" => "INSERTADO",
            "UPDATE" => "ACTUALIZADO",
            _ => "SIN_CAMBIOS"
        };
    }

    public string UpsertDimCliente(ClienteOrigen c)
    {
        using var cmd = new SqlCommand(
            @"MERGE DimCliente AS destino
              USING (SELECT @id_origen AS id_origen) AS origen
                 ON destino.id_cliente_origen = origen.id_origen
              WHEN MATCHED AND (destino.nombre <> @nombre
                             OR destino.email <> @email
                             OR ISNULL(destino.telefono, '') <> ISNULL(@telefono, '')
                             OR destino.fecha_registro <> @fecha_registro) THEN
                  UPDATE SET nombre = @nombre,
                             email = @email,
                             telefono = @telefono,
                             fecha_registro = @fecha_registro,
                             anio_registro = YEAR(@fecha_registro),
                             fecha_actualizacion = SYSDATETIME()
              WHEN NOT MATCHED THEN
                  INSERT (id_cliente_origen, nombre, email, telefono, fecha_registro, anio_registro)
                  VALUES (@id_origen, @nombre, @email, @telefono, @fecha_registro, YEAR(@fecha_registro))
              OUTPUT $action;", _conexion);
        cmd.Parameters.AddWithValue("@id_origen", c.IdCliente);
        cmd.Parameters.AddWithValue("@nombre", c.Nombre);
        cmd.Parameters.AddWithValue("@email", c.Email);
        cmd.Parameters.Add("@telefono", SqlDbType.VarChar, 20).Value = (object?)c.Telefono ?? DBNull.Value;
        cmd.Parameters.AddWithValue("@fecha_registro", c.FechaRegistro.Date);
        return EjecutarMerge(cmd);
    }

    public string UpsertDimProducto(ProductoOrigen p)
    {
        /* Transformaciones: categoria nula -> 'Sin categoria';
           atributo derivado rango_precio segun el precio. */
        var categoria = string.IsNullOrWhiteSpace(p.Categoria) ? "Sin categoria" : p.Categoria;
        var rango = p.Precio switch
        {
            < 100m => "Economico",
            <= 500m => "Medio",
            _ => "Premium"
        };

        using var cmd = new SqlCommand(
            @"MERGE DimProducto AS destino
              USING (SELECT @id_origen AS id_origen) AS origen
                 ON destino.id_producto_origen = origen.id_origen
              WHEN MATCHED AND (destino.nombre_producto <> @nombre
                             OR destino.categoria <> @categoria
                             OR destino.precio <> @precio
                             OR destino.rango_precio <> @rango) THEN
                  UPDATE SET nombre_producto = @nombre,
                             categoria = @categoria,
                             precio = @precio,
                             rango_precio = @rango,
                             fecha_actualizacion = SYSDATETIME()
              WHEN NOT MATCHED THEN
                  INSERT (id_producto_origen, nombre_producto, categoria, precio, rango_precio)
                  VALUES (@id_origen, @nombre, @categoria, @precio, @rango)
              OUTPUT $action;", _conexion);
        cmd.Parameters.AddWithValue("@id_origen", p.IdProducto);
        cmd.Parameters.AddWithValue("@nombre", p.NombreProducto);
        cmd.Parameters.AddWithValue("@categoria", categoria);
        cmd.Parameters.AddWithValue("@precio", p.Precio);
        cmd.Parameters.AddWithValue("@rango", rango);
        return EjecutarMerge(cmd);
    }

    public string UpsertDimFuente(FuenteOrigen f)
    {
        using var cmd = new SqlCommand(
            @"MERGE DimFuente AS destino
              USING (SELECT @id_origen AS id_origen) AS origen
                 ON destino.id_fuente_origen = origen.id_origen
              WHEN MATCHED AND (destino.nombre_fuente <> @nombre
                             OR destino.tipo_fuente <> @tipo) THEN
                  UPDATE SET nombre_fuente = @nombre,
                             tipo_fuente = @tipo,
                             fecha_actualizacion = SYSDATETIME()
              WHEN NOT MATCHED THEN
                  INSERT (id_fuente_origen, nombre_fuente, tipo_fuente)
                  VALUES (@id_origen, @nombre, @tipo)
              OUTPUT $action;", _conexion);
        cmd.Parameters.AddWithValue("@id_origen", f.IdFuente);
        cmd.Parameters.AddWithValue("@nombre", f.NombreFuente);
        cmd.Parameters.AddWithValue("@tipo", f.TipoFuente);
        return EjecutarMerge(cmd);
    }

    public string UpsertDimSentimiento(string sentimiento, string descripcion, int polaridad)
    {
        using var cmd = new SqlCommand(
            @"MERGE DimSentimiento AS destino
              USING (SELECT @sentimiento AS sentimiento) AS origen
                 ON destino.sentimiento = origen.sentimiento
              WHEN MATCHED AND (destino.descripcion <> @descripcion
                             OR destino.polaridad <> @polaridad) THEN
                  UPDATE SET descripcion = @descripcion, polaridad = @polaridad
              WHEN NOT MATCHED THEN
                  INSERT (sentimiento, descripcion, polaridad)
                  VALUES (@sentimiento, @descripcion, @polaridad)
              OUTPUT $action;", _conexion);
        cmd.Parameters.AddWithValue("@sentimiento", sentimiento);
        cmd.Parameters.AddWithValue("@descripcion", descripcion);
        cmd.Parameters.AddWithValue("@polaridad", polaridad);
        return EjecutarMerge(cmd);
    }

    public string InsertarDimTiempoSiNoExiste(DateTime fecha)
    {
        var f = fecha.Date;
        var diaSemana = f.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)f.DayOfWeek; // 1=Lunes .. 7=Domingo
        var trimestre = (f.Month - 1) / 3 + 1;

        using var cmd = new SqlCommand(
            @"IF NOT EXISTS (SELECT 1 FROM DimTiempo WHERE sk_tiempo = @sk)
              BEGIN
                  INSERT INTO DimTiempo (sk_tiempo, fecha, anio, trimestre, nombre_trimestre, mes,
                                         nombre_mes, dia, dia_semana, nombre_dia, es_fin_de_semana)
                  VALUES (@sk, @fecha, @anio, @trimestre, @nombre_trimestre, @mes,
                          @nombre_mes, @dia, @dia_semana, @nombre_dia, @es_finde);
                  SELECT 'INSERT';
              END
              ELSE SELECT 'SIN_CAMBIOS';", _conexion);
        cmd.Parameters.AddWithValue("@sk", int.Parse(f.ToString("yyyyMMdd")));
        cmd.Parameters.AddWithValue("@fecha", f);
        cmd.Parameters.AddWithValue("@anio", f.Year);
        cmd.Parameters.AddWithValue("@trimestre", trimestre);
        cmd.Parameters.AddWithValue("@nombre_trimestre", $"T{trimestre}");
        cmd.Parameters.AddWithValue("@mes", f.Month);
        cmd.Parameters.AddWithValue("@nombre_mes", NombresCalendario.Meses[f.Month - 1]);
        cmd.Parameters.AddWithValue("@dia", f.Day);
        cmd.Parameters.AddWithValue("@dia_semana", diaSemana);
        cmd.Parameters.AddWithValue("@nombre_dia", NombresCalendario.Dias[diaSemana - 1]);
        cmd.Parameters.AddWithValue("@es_finde", diaSemana >= 6);
        return EjecutarMerge(cmd);
    }

    public List<(string Dimension, int Total)> ObtenerResumenDimensiones()
    {
        var lista = new List<(string, int)>();
        using var cmd = new SqlCommand("SELECT dimension, total_registros FROM vw_ResumenDimensiones ORDER BY dimension", _conexion);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            lista.Add((reader.GetString(0), reader.GetInt32(1)));
        }
        return lista;
    }

    public void Dispose() => _conexion.Dispose();
}

internal static class NombresCalendario
{
    public static readonly string[] Meses =
    {
        "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio",
        "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"
    };

    public static readonly string[] Dias =
    {
        "Lunes", "Martes", "Miercoles", "Jueves", "Viernes", "Sabado", "Domingo"
    };
}
