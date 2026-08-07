using System.Diagnostics;
using SistemaOpinionesETL.DW.Data;
using SistemaOpinionesETL.DW.Etl;

/* =====================================================================
   Carga de dimensiones del Data Warehouse SistemaOpinionesDW.
   Extrae de la BD transaccional SistemaOpinionesETL (poblada por el
   Loader de la Actividad 1) y carga las 5 dimensiones del modelo
   estrella con logica de upsert (MERGE, SCD Tipo 1), de forma que el
   proceso es idempotente: puede ejecutarse varias veces sin duplicar.
   ===================================================================== */

const string cadenaOrigen = "Server=localhost;Database=SistemaOpinionesETL;Trusted_Connection=True;TrustServerCertificate=True;";
const string cadenaDw = "Server=localhost;Database=SistemaOpinionesDW;Trusted_Connection=True;TrustServerCertificate=True;";

Console.WriteLine("=== Carga de Dimensiones - Data Warehouse SistemaOpinionesDW ===");
Console.WriteLine($"Origen : BD transaccional SistemaOpinionesETL");
Console.WriteLine($"Destino: Data Warehouse SistemaOpinionesDW");
Console.WriteLine();

using var origen = new RepositorioOrigen(cadenaOrigen);
using var dw = new RepositorioDw(cadenaDw);

var resultados = new List<ResultadoCargaDimension>
{
    CargarDimTiempo(origen, dw),
    CargarDimCliente(origen, dw),
    CargarDimProducto(origen, dw),
    CargarDimFuente(origen, dw),
    CargarDimSentimiento(dw)
};

ImprimirResumen(resultados, dw);

return;

/* DimTiempo: genera el calendario completo (un registro por dia) entre
   la fecha minima y maxima observadas en el negocio. */
static ResultadoCargaDimension CargarDimTiempo(RepositorioOrigen origen, RepositorioDw dw)
{
    var resultado = new ResultadoCargaDimension { Dimension = "DimTiempo" };
    var sw = Stopwatch.StartNew();

    var (desde, hasta) = origen.ObtenerRangoFechas();
    Console.WriteLine($"[DimTiempo] Generando calendario del {desde:yyyy-MM-dd} al {hasta:yyyy-MM-dd}...");

    for (var fecha = desde.Date; fecha <= hasta.Date; fecha = fecha.AddDays(1))
    {
        resultado.Leidos++;
        var estado = dw.InsertarDimTiempoSiNoExiste(fecha);
        if (estado == "INSERTADO") resultado.Insertados++;
        else resultado.SinCambios++;
    }

    resultado.DuracionMs = sw.ElapsedMilliseconds;
    return resultado;
}

static ResultadoCargaDimension CargarDimCliente(RepositorioOrigen origen, RepositorioDw dw)
{
    var resultado = new ResultadoCargaDimension { Dimension = "DimCliente" };
    var sw = Stopwatch.StartNew();

    foreach (var cliente in origen.ObtenerClientes())
    {
        resultado.Leidos++;
        Acumular(resultado, dw.UpsertDimCliente(cliente));
    }

    resultado.DuracionMs = sw.ElapsedMilliseconds;
    return resultado;
}

static ResultadoCargaDimension CargarDimProducto(RepositorioOrigen origen, RepositorioDw dw)
{
    var resultado = new ResultadoCargaDimension { Dimension = "DimProducto" };
    var sw = Stopwatch.StartNew();

    foreach (var producto in origen.ObtenerProductos())
    {
        resultado.Leidos++;
        Acumular(resultado, dw.UpsertDimProducto(producto));
    }

    resultado.DuracionMs = sw.ElapsedMilliseconds;
    return resultado;
}

static ResultadoCargaDimension CargarDimFuente(RepositorioOrigen origen, RepositorioDw dw)
{
    var resultado = new ResultadoCargaDimension { Dimension = "DimFuente" };
    var sw = Stopwatch.StartNew();

    foreach (var fuente in origen.ObtenerFuentes())
    {
        resultado.Leidos++;
        Acumular(resultado, dw.UpsertDimFuente(fuente));
    }

    resultado.DuracionMs = sw.ElapsedMilliseconds;
    return resultado;
}

/* DimSentimiento: catalogo fijo alineado con el clasificador de
   sentimiento usado en la fase de transformacion del ETL. */
static ResultadoCargaDimension CargarDimSentimiento(RepositorioDw dw)
{
    var resultado = new ResultadoCargaDimension { Dimension = "DimSentimiento" };
    var sw = Stopwatch.StartNew();

    var catalogo = new (string Sentimiento, string Descripcion, int Polaridad)[]
    {
        ("Positiva", "Opinion favorable del cliente hacia el producto", 1),
        ("Neutra", "Opinion sin inclinacion clara, informativa o mixta", 0),
        ("Negativa", "Opinion desfavorable, queja o reclamo del cliente", -1)
    };

    foreach (var (sentimiento, descripcion, polaridad) in catalogo)
    {
        resultado.Leidos++;
        Acumular(resultado, dw.UpsertDimSentimiento(sentimiento, descripcion, polaridad));
    }

    resultado.DuracionMs = sw.ElapsedMilliseconds;
    return resultado;
}

static void Acumular(ResultadoCargaDimension resultado, string estado)
{
    switch (estado)
    {
        case "INSERTADO": resultado.Insertados++; break;
        case "ACTUALIZADO": resultado.Actualizados++; break;
        default: resultado.SinCambios++; break;
    }
}

static void ImprimirResumen(List<ResultadoCargaDimension> resultados, RepositorioDw dw)
{
    Console.WriteLine();
    Console.WriteLine("=== RESUMEN DE CARGA DE DIMENSIONES ===");
    Console.WriteLine($"{"Dimension",-18}{"Leidos",8}{"Insertados",12}{"Actualizados",14}{"Sin cambios",13}{"Tiempo (ms)",13}");
    Console.WriteLine(new string('-', 78));
    foreach (var r in resultados)
    {
        Console.WriteLine($"{r.Dimension,-18}{r.Leidos,8}{r.Insertados,12}{r.Actualizados,14}{r.SinCambios,13}{r.DuracionMs,13}");
    }
    Console.WriteLine(new string('-', 78));
    Console.WriteLine($"TOTAL -> Leidos: {resultados.Sum(r => r.Leidos)}, Insertados: {resultados.Sum(r => r.Insertados)}, " +
                      $"Actualizados: {resultados.Sum(r => r.Actualizados)}, Sin cambios: {resultados.Sum(r => r.SinCambios)}");

    Console.WriteLine();
    Console.WriteLine("=== TOTALES EN EL DATA WAREHOUSE (vw_ResumenDimensiones) ===");
    foreach (var (dimension, total) in dw.ObtenerResumenDimensiones())
    {
        Console.WriteLine($"  {dimension,-18} {total,6} registros");
    }
}
