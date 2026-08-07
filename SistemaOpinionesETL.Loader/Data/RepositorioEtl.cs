using System.Data;
using Microsoft.Data.SqlClient;

namespace SistemaOpinionesETL.Loader.Data;

public sealed class RepositorioEtl : IDisposable
{
    private readonly SqlConnection _conexion;

    public RepositorioEtl(string cadenaConexion)
    {
        _conexion = new SqlConnection(cadenaConexion);
        _conexion.Open();
    }

    private static object AValorSql(object? valor) => valor ?? DBNull.Value;

    public Dictionary<string, int> ObtenerFuentes()
    {
        var dict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        using var cmd = new SqlCommand("SELECT id_fuente, nombre_fuente FROM Fuentes_Datos", _conexion);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            dict[reader.GetString(1)] = reader.GetInt32(0);
        }
        return dict;
    }

    public (int? Id, string Resultado) InsertarCliente(string nombre, string email, string? telefono, DateTime fechaRegistro)
    {
        using var cmd = new SqlCommand("sp_InsertCliente", _conexion) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@nombre", nombre);
        cmd.Parameters.AddWithValue("@email", email);
        cmd.Parameters.AddWithValue("@telefono", AValorSql(telefono));
        cmd.Parameters.AddWithValue("@fecha_registro", fechaRegistro);
        var pId = cmd.Parameters.Add("@id_cliente", SqlDbType.Int); pId.Direction = ParameterDirection.Output;
        var pRes = cmd.Parameters.Add("@Resultado", SqlDbType.NVarChar, 20); pRes.Direction = ParameterDirection.Output;
        cmd.ExecuteNonQuery();
        return (pId.Value as int?, pRes.Value?.ToString() ?? "ERROR");
    }

    public (int? Id, string Resultado) InsertarProducto(string nombreProducto, string? categoria, decimal precio)
    {
        using var cmd = new SqlCommand("sp_InsertProducto", _conexion) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@nombre_producto", nombreProducto);
        cmd.Parameters.AddWithValue("@categoria", AValorSql(categoria));
        cmd.Parameters.AddWithValue("@precio", precio);
        var pId = cmd.Parameters.Add("@id_producto", SqlDbType.Int); pId.Direction = ParameterDirection.Output;
        var pRes = cmd.Parameters.Add("@Resultado", SqlDbType.NVarChar, 20); pRes.Direction = ParameterDirection.Output;
        cmd.ExecuteNonQuery();
        return (pId.Value as int?, pRes.Value?.ToString() ?? "ERROR");
    }

    public (int? Id, string Resultado) InsertarEncuesta(int idCliente, int idProducto, string pregunta, string respuesta, DateTime fechaEncuesta)
    {
        using var cmd = new SqlCommand("sp_InsertEncuesta", _conexion) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@id_cliente", idCliente);
        cmd.Parameters.AddWithValue("@id_producto", idProducto);
        cmd.Parameters.AddWithValue("@pregunta", pregunta);
        cmd.Parameters.AddWithValue("@respuesta", respuesta);
        cmd.Parameters.AddWithValue("@fecha_encuesta", fechaEncuesta);
        var pId = cmd.Parameters.Add("@id_encuesta", SqlDbType.Int); pId.Direction = ParameterDirection.Output;
        var pRes = cmd.Parameters.Add("@Resultado", SqlDbType.NVarChar, 20); pRes.Direction = ParameterDirection.Output;
        cmd.ExecuteNonQuery();
        return (pId.Value as int?, pRes.Value?.ToString() ?? "ERROR");
    }

    public (int? Id, string Resultado) InsertarResenaWeb(int idCliente, int idProducto, string? sitioWeb, int calificacion, string? comentario, DateTime fechaResena)
    {
        using var cmd = new SqlCommand("sp_InsertResenaWeb", _conexion) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@id_cliente", idCliente);
        cmd.Parameters.AddWithValue("@id_producto", idProducto);
        cmd.Parameters.AddWithValue("@sitio_web", AValorSql(sitioWeb));
        cmd.Parameters.AddWithValue("@calificacion", calificacion);
        cmd.Parameters.AddWithValue("@comentario", AValorSql(comentario));
        cmd.Parameters.AddWithValue("@fecha_resena", fechaResena);
        var pId = cmd.Parameters.Add("@id_resena", SqlDbType.Int); pId.Direction = ParameterDirection.Output;
        var pRes = cmd.Parameters.Add("@Resultado", SqlDbType.NVarChar, 20); pRes.Direction = ParameterDirection.Output;
        cmd.ExecuteNonQuery();
        return (pId.Value as int?, pRes.Value?.ToString() ?? "ERROR");
    }

    public (int? Id, string Resultado) InsertarComentarioSocial(int? idCliente, int idProducto, string plataforma, string comentario, DateTime fechaPublicacion)
    {
        using var cmd = new SqlCommand("sp_InsertComentarioSocial", _conexion) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@id_cliente", AValorSql(idCliente));
        cmd.Parameters.AddWithValue("@id_producto", idProducto);
        cmd.Parameters.AddWithValue("@plataforma", plataforma);
        cmd.Parameters.AddWithValue("@comentario", comentario);
        cmd.Parameters.AddWithValue("@fecha_publicacion", fechaPublicacion);
        var pId = cmd.Parameters.Add("@id_comentario", SqlDbType.Int); pId.Direction = ParameterDirection.Output;
        var pRes = cmd.Parameters.Add("@Resultado", SqlDbType.NVarChar, 20); pRes.Direction = ParameterDirection.Output;
        cmd.ExecuteNonQuery();
        return (pId.Value as int?, pRes.Value?.ToString() ?? "ERROR");
    }

    public (int? Id, string Resultado) InsertarVenta(int idCliente, int idProducto, DateTime fechaVenta, int cantidad, decimal montoTotal)
    {
        using var cmd = new SqlCommand("sp_InsertVenta", _conexion) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@id_cliente", idCliente);
        cmd.Parameters.AddWithValue("@id_producto", idProducto);
        cmd.Parameters.AddWithValue("@fecha_venta", fechaVenta);
        cmd.Parameters.AddWithValue("@cantidad", cantidad);
        cmd.Parameters.AddWithValue("@monto_total", montoTotal);
        var pId = cmd.Parameters.Add("@id_venta", SqlDbType.Int); pId.Direction = ParameterDirection.Output;
        var pRes = cmd.Parameters.Add("@Resultado", SqlDbType.NVarChar, 20); pRes.Direction = ParameterDirection.Output;
        cmd.ExecuteNonQuery();
        return (pId.Value as int?, pRes.Value?.ToString() ?? "ERROR");
    }

    public void MarcarEncuestaClasificada(int idEncuesta, string sentimiento)
    {
        using var cmd = new SqlCommand("sp_MarcarEncuestaClasificada", _conexion) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@id_encuesta", idEncuesta);
        cmd.Parameters.AddWithValue("@sentimiento", sentimiento);
        cmd.ExecuteNonQuery();
    }

    public void MarcarResenaWebClasificada(int idResena, string sentimiento)
    {
        using var cmd = new SqlCommand("sp_MarcarResenaWebClasificada", _conexion) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@id_resena", idResena);
        cmd.Parameters.AddWithValue("@sentimiento", sentimiento);
        cmd.ExecuteNonQuery();
    }

    public void MarcarComentarioSocialClasificado(int idComentario, string sentimiento)
    {
        using var cmd = new SqlCommand("sp_MarcarComentarioSocialClasificado", _conexion) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@id_comentario", idComentario);
        cmd.Parameters.AddWithValue("@sentimiento", sentimiento);
        cmd.ExecuteNonQuery();
    }

    public (int? Id, string Resultado) ConsolidarOpinion(int? idCliente, int idProducto, int idFuente, int? calificacion, string? comentario, DateTime fechaOpinion, string sentimiento)
    {
        using var cmd = new SqlCommand("sp_ConsolidarOpinion", _conexion) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@id_cliente", AValorSql(idCliente));
        cmd.Parameters.AddWithValue("@id_producto", idProducto);
        cmd.Parameters.AddWithValue("@id_fuente", idFuente);
        cmd.Parameters.AddWithValue("@calificacion", AValorSql(calificacion));
        cmd.Parameters.AddWithValue("@comentario", AValorSql(comentario));
        cmd.Parameters.AddWithValue("@fecha_opinion", fechaOpinion);
        cmd.Parameters.AddWithValue("@sentimiento", sentimiento);
        var pId = cmd.Parameters.Add("@id_opinion", SqlDbType.Int); pId.Direction = ParameterDirection.Output;
        var pRes = cmd.Parameters.Add("@Resultado", SqlDbType.NVarChar, 20); pRes.Direction = ParameterDirection.Output;
        cmd.ExecuteNonQuery();
        return (pId.Value as int?, pRes.Value?.ToString() ?? "ERROR");
    }

    public void Dispose() => _conexion.Dispose();
}
