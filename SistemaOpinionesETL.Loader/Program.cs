using SistemaOpinionesETL.Loader.Csv;
using SistemaOpinionesETL.Loader.Data;
using SistemaOpinionesETL.Loader.Etl;

const string cadenaConexion = "Server=localhost;Database=SistemaOpinionesETL;Trusted_Connection=True;TrustServerCertificate=True;";

var carpetaDatos = ResolverCarpetaDatos();

Console.WriteLine("=== Proceso ETL - Sistema de Analisis de Opiniones de Clientes ===");
Console.WriteLine($"Carpeta de datos: {carpetaDatos}");
Console.WriteLine();

using var repo = new RepositorioEtl(cadenaConexion);

var resultados = new List<ResultadoCarga>();
var clientesPorEmail = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
var productosPorNombre = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
var opinionesConsolidadas = 0;

resultados.Add(CargarClientes(Path.Combine(carpetaDatos, "Clientes.csv"), repo, clientesPorEmail));
resultados.Add(CargarProductos(Path.Combine(carpetaDatos, "Productos.csv"), repo, productosPorNombre));

var fuentes = repo.ObtenerFuentes();

resultados.Add(CargarEncuestas(Path.Combine(carpetaDatos, "Encuestas.csv"), repo, clientesPorEmail, productosPorNombre, fuentes, ref opinionesConsolidadas));
resultados.Add(CargarResenasWeb(Path.Combine(carpetaDatos, "Resenas_Web.csv"), repo, clientesPorEmail, productosPorNombre, fuentes, ref opinionesConsolidadas));
resultados.Add(CargarComentariosSociales(Path.Combine(carpetaDatos, "Comentarios_Sociales.csv"), repo, clientesPorEmail, productosPorNombre, fuentes, ref opinionesConsolidadas));
resultados.Add(CargarVentas(Path.Combine(carpetaDatos, "Ventas.csv"), repo, clientesPorEmail, productosPorNombre));

ImprimirResumen(resultados, opinionesConsolidadas);

return;

static string ResolverCarpetaDatos()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null && !File.Exists(Path.Combine(dir.FullName, "data", "Clientes.csv")))
    {
        dir = dir.Parent;
    }
    if (dir == null) throw new DirectoryNotFoundException("No se encontro la carpeta 'data' con los CSV de origen subiendo desde el directorio de ejecucion.");
    return Path.Combine(dir.FullName, "data");
}

static ResultadoCarga CargarClientes(string ruta, RepositorioEtl repo, Dictionary<string, int> clientesPorEmail)
{
    var resultado = new ResultadoCarga { Archivo = "Clientes.csv" };
    var registros = CsvParser.LeerComoRegistros(ruta);
    var emailsVistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    int fila = 1;
    foreach (var r in registros)
    {
        fila++;
        resultado.Leidos++;
        try
        {
            var nombre = r.GetValueOrDefault("nombre", "");
            var email = r.GetValueOrDefault("email", "");
            var telefono = r.GetValueOrDefault("telefono", "");
            var fechaTexto = r.GetValueOrDefault("fecha_registro", "");

            if (Validaciones.EsObligatorioVacio(nombre)) { resultado.RegistrarRechazo(fila, "nombre obligatorio vacio"); continue; }
            if (!Validaciones.EsEmailValido(email)) { resultado.RegistrarRechazo(fila, $"email invalido: '{email}'"); continue; }

            var fechaRegistro = DateTime.Today;
            if (!string.IsNullOrWhiteSpace(fechaTexto) && !Validaciones.TryParseFecha(fechaTexto, out fechaRegistro))
            {
                resultado.RegistrarRechazo(fila, $"fecha_registro con formato invalido: '{fechaTexto}'");
                continue;
            }

            if (!emailsVistos.Add(email))
            {
                resultado.Duplicados++;
                continue;
            }

            var (id, estado) = repo.InsertarCliente(nombre, email, string.IsNullOrWhiteSpace(telefono) ? null : telefono, fechaRegistro);
            if (id.HasValue) clientesPorEmail[email] = id.Value;

            switch (estado)
            {
                case "INSERTADO": resultado.Insertados++; break;
                case "DUPLICADO": resultado.Duplicados++; break;
                default: resultado.RegistrarRechazo(fila, $"resultado inesperado: {estado}"); break;
            }
        }
        catch (Exception ex)
        {
            resultado.RegistrarRechazo(fila, $"excepcion: {ex.Message}");
        }
    }
    return resultado;
}

static ResultadoCarga CargarProductos(string ruta, RepositorioEtl repo, Dictionary<string, int> productosPorNombre)
{
    var resultado = new ResultadoCarga { Archivo = "Productos.csv" };
    var registros = CsvParser.LeerComoRegistros(ruta);
    var nombresVistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    int fila = 1;
    foreach (var r in registros)
    {
        fila++;
        resultado.Leidos++;
        try
        {
            var nombre = r.GetValueOrDefault("nombre_producto", "");
            var categoria = r.GetValueOrDefault("categoria", "");
            var precioTexto = r.GetValueOrDefault("precio", "");

            if (Validaciones.EsObligatorioVacio(nombre)) { resultado.RegistrarRechazo(fila, "nombre_producto obligatorio vacio"); continue; }
            if (Validaciones.EsObligatorioVacio(precioTexto)) { resultado.RegistrarRechazo(fila, "precio obligatorio vacio"); continue; }
            if (!Validaciones.TryParseDecimal(precioTexto, out var precio)) { resultado.RegistrarRechazo(fila, $"precio con formato invalido: '{precioTexto}'"); continue; }
            if (precio < 0) { resultado.RegistrarRechazo(fila, $"precio negativo: {precio}"); continue; }

            if (!nombresVistos.Add(nombre))
            {
                resultado.Duplicados++;
                continue;
            }

            var (id, estado) = repo.InsertarProducto(nombre, string.IsNullOrWhiteSpace(categoria) ? null : categoria, precio);
            if (id.HasValue) productosPorNombre[nombre] = id.Value;

            switch (estado)
            {
                case "INSERTADO": resultado.Insertados++; break;
                case "DUPLICADO": resultado.Duplicados++; break;
                default: resultado.RegistrarRechazo(fila, $"resultado inesperado: {estado}"); break;
            }
        }
        catch (Exception ex)
        {
            resultado.RegistrarRechazo(fila, $"excepcion: {ex.Message}");
        }
    }
    return resultado;
}

static ResultadoCarga CargarEncuestas(string ruta, RepositorioEtl repo, Dictionary<string, int> clientesPorEmail,
    Dictionary<string, int> productosPorNombre, Dictionary<string, int> fuentes, ref int opinionesConsolidadas)
{
    var resultado = new ResultadoCarga { Archivo = "Encuestas.csv" };
    var registros = CsvParser.LeerComoRegistros(ruta);
    var idFuente = fuentes["Encuestas Internas"];
    var clavesVistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    var consolidadas = 0;

    int fila = 1;
    foreach (var r in registros)
    {
        fila++;
        resultado.Leidos++;
        try
        {
            var emailCliente = r.GetValueOrDefault("cliente_email", "");
            var nombreProducto = r.GetValueOrDefault("producto", "");
            var pregunta = r.GetValueOrDefault("pregunta", "");
            var respuesta = r.GetValueOrDefault("respuesta", "");
            var fechaTexto = r.GetValueOrDefault("fecha_encuesta", "");

            if (Validaciones.EsObligatorioVacio(pregunta)) { resultado.RegistrarRechazo(fila, "pregunta obligatoria vacia"); continue; }
            if (Validaciones.EsObligatorioVacio(respuesta)) { resultado.RegistrarRechazo(fila, "respuesta obligatoria vacia"); continue; }
            if (!Validaciones.TryParseFecha(fechaTexto, out var fechaEncuesta)) { resultado.RegistrarRechazo(fila, $"fecha_encuesta con formato invalido: '{fechaTexto}'"); continue; }

            if (!clientesPorEmail.TryGetValue(emailCliente, out var idCliente))
            {
                resultado.RegistrarRechazo(fila, $"cliente no encontrado (integridad referencial): '{emailCliente}'");
                continue;
            }
            if (!productosPorNombre.TryGetValue(nombreProducto, out var idProducto))
            {
                resultado.RegistrarRechazo(fila, $"producto no encontrado (integridad referencial): '{nombreProducto}'");
                continue;
            }

            var claveDedupe = $"{idCliente}|{idProducto}|{pregunta}|{fechaTexto}";
            if (!clavesVistas.Add(claveDedupe))
            {
                resultado.Duplicados++;
                continue;
            }

            var (id, estado) = repo.InsertarEncuesta(idCliente, idProducto, pregunta, respuesta, fechaEncuesta);

            switch (estado)
            {
                case "INSERTADO":
                    resultado.Insertados++;
                    var sentimiento = ClasificadorSentimiento.Clasificar(respuesta);
                    repo.MarcarEncuestaClasificada(id!.Value, sentimiento);
                    repo.ConsolidarOpinion(idCliente, idProducto, idFuente, null, respuesta, fechaEncuesta, sentimiento);
                    consolidadas++;
                    break;
                case "DUPLICADO": resultado.Duplicados++; break;
                case "ERROR_FK": resultado.RegistrarRechazo(fila, "integridad referencial rechazada por la base de datos"); break;
                default: resultado.RegistrarRechazo(fila, $"resultado inesperado: {estado}"); break;
            }
        }
        catch (Exception ex)
        {
            resultado.RegistrarRechazo(fila, $"excepcion: {ex.Message}");
        }
    }
    opinionesConsolidadas += consolidadas;
    return resultado;
}

static ResultadoCarga CargarResenasWeb(string ruta, RepositorioEtl repo, Dictionary<string, int> clientesPorEmail,
    Dictionary<string, int> productosPorNombre, Dictionary<string, int> fuentes, ref int opinionesConsolidadas)
{
    var resultado = new ResultadoCarga { Archivo = "Resenas_Web.csv" };
    var registros = CsvParser.LeerComoRegistros(ruta);
    var idFuente = fuentes["Resenas Web"];
    var clavesVistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    var consolidadas = 0;

    int fila = 1;
    foreach (var r in registros)
    {
        fila++;
        resultado.Leidos++;
        try
        {
            var emailCliente = r.GetValueOrDefault("cliente_email", "");
            var nombreProducto = r.GetValueOrDefault("producto", "");
            var sitioWeb = r.GetValueOrDefault("sitio_web", "");
            var calificacionTexto = r.GetValueOrDefault("calificacion", "");
            var comentario = r.GetValueOrDefault("comentario", "");
            var fechaTexto = r.GetValueOrDefault("fecha_resena", "");

            if (!Validaciones.TryParseEntero(calificacionTexto, out var calificacion))
            {
                resultado.RegistrarRechazo(fila, $"calificacion con formato invalido: '{calificacionTexto}'");
                continue;
            }
            if (calificacion is < 1 or > 5)
            {
                resultado.RegistrarRechazo(fila, $"calificacion fuera de rango (1-5): {calificacion}");
                continue;
            }
            if (!Validaciones.TryParseFecha(fechaTexto, out var fechaResena))
            {
                resultado.RegistrarRechazo(fila, $"fecha_resena con formato invalido: '{fechaTexto}'");
                continue;
            }

            if (!clientesPorEmail.TryGetValue(emailCliente, out var idCliente))
            {
                resultado.RegistrarRechazo(fila, $"cliente no encontrado (integridad referencial): '{emailCliente}'");
                continue;
            }
            if (!productosPorNombre.TryGetValue(nombreProducto, out var idProducto))
            {
                resultado.RegistrarRechazo(fila, $"producto no encontrado (integridad referencial): '{nombreProducto}'");
                continue;
            }

            var claveDedupe = $"{idCliente}|{idProducto}|{fechaTexto}";
            if (!clavesVistas.Add(claveDedupe))
            {
                resultado.Duplicados++;
                continue;
            }

            var comentarioNormalizado = string.IsNullOrWhiteSpace(comentario) ? null : comentario;
            var (id, estado) = repo.InsertarResenaWeb(idCliente, idProducto, string.IsNullOrWhiteSpace(sitioWeb) ? null : sitioWeb, calificacion, comentarioNormalizado, fechaResena);

            switch (estado)
            {
                case "INSERTADO":
                    resultado.Insertados++;
                    var sentimiento = ClasificadorSentimiento.Clasificar(comentarioNormalizado);
                    repo.MarcarResenaWebClasificada(id!.Value, sentimiento);
                    repo.ConsolidarOpinion(idCliente, idProducto, idFuente, calificacion, comentarioNormalizado, fechaResena, sentimiento);
                    consolidadas++;
                    break;
                case "DUPLICADO": resultado.Duplicados++; break;
                case "ERROR_FK": resultado.RegistrarRechazo(fila, "integridad referencial rechazada por la base de datos"); break;
                default: resultado.RegistrarRechazo(fila, $"resultado inesperado: {estado}"); break;
            }
        }
        catch (Exception ex)
        {
            resultado.RegistrarRechazo(fila, $"excepcion: {ex.Message}");
        }
    }
    opinionesConsolidadas += consolidadas;
    return resultado;
}

static ResultadoCarga CargarComentariosSociales(string ruta, RepositorioEtl repo, Dictionary<string, int> clientesPorEmail,
    Dictionary<string, int> productosPorNombre, Dictionary<string, int> fuentes, ref int opinionesConsolidadas)
{
    var resultado = new ResultadoCarga { Archivo = "Comentarios_Sociales.csv" };
    var registros = CsvParser.LeerComoRegistros(ruta);
    var idFuente = fuentes["Comentarios Redes Sociales"];
    var clavesVistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    var consolidadas = 0;

    int fila = 1;
    foreach (var r in registros)
    {
        fila++;
        resultado.Leidos++;
        try
        {
            var emailCliente = r.GetValueOrDefault("cliente_email", "");
            var nombreProducto = r.GetValueOrDefault("producto", "");
            var plataforma = r.GetValueOrDefault("plataforma", "");
            var comentario = r.GetValueOrDefault("comentario", "");
            var fechaTexto = r.GetValueOrDefault("fecha_publicacion", "");

            if (Validaciones.EsObligatorioVacio(plataforma)) { resultado.RegistrarRechazo(fila, "plataforma obligatoria vacia"); continue; }
            if (Validaciones.EsObligatorioVacio(comentario)) { resultado.RegistrarRechazo(fila, "comentario obligatorio vacio"); continue; }
            if (!Validaciones.TryParseFecha(fechaTexto, out var fechaPublicacion)) { resultado.RegistrarRechazo(fila, $"fecha_publicacion con formato invalido: '{fechaTexto}'"); continue; }

            int? idCliente = null;
            if (!string.IsNullOrWhiteSpace(emailCliente))
            {
                if (!clientesPorEmail.TryGetValue(emailCliente, out var idClienteEncontrado))
                {
                    resultado.RegistrarRechazo(fila, $"cliente no encontrado (integridad referencial): '{emailCliente}'");
                    continue;
                }
                idCliente = idClienteEncontrado;
            }

            if (!productosPorNombre.TryGetValue(nombreProducto, out var idProducto))
            {
                resultado.RegistrarRechazo(fila, $"producto no encontrado (integridad referencial): '{nombreProducto}'");
                continue;
            }

            var claveDedupe = $"{idProducto}|{plataforma}|{comentario}|{fechaTexto}";
            if (!clavesVistas.Add(claveDedupe))
            {
                resultado.Duplicados++;
                continue;
            }

            var (id, estado) = repo.InsertarComentarioSocial(idCliente, idProducto, plataforma, comentario, fechaPublicacion);

            switch (estado)
            {
                case "INSERTADO":
                    resultado.Insertados++;
                    var sentimiento = ClasificadorSentimiento.Clasificar(comentario);
                    repo.MarcarComentarioSocialClasificado(id!.Value, sentimiento);
                    repo.ConsolidarOpinion(idCliente, idProducto, idFuente, null, comentario, fechaPublicacion, sentimiento);
                    consolidadas++;
                    break;
                case "DUPLICADO": resultado.Duplicados++; break;
                case "ERROR_FK": resultado.RegistrarRechazo(fila, "integridad referencial rechazada por la base de datos"); break;
                default: resultado.RegistrarRechazo(fila, $"resultado inesperado: {estado}"); break;
            }
        }
        catch (Exception ex)
        {
            resultado.RegistrarRechazo(fila, $"excepcion: {ex.Message}");
        }
    }
    opinionesConsolidadas += consolidadas;
    return resultado;
}

static ResultadoCarga CargarVentas(string ruta, RepositorioEtl repo, Dictionary<string, int> clientesPorEmail, Dictionary<string, int> productosPorNombre)
{
    var resultado = new ResultadoCarga { Archivo = "Ventas.csv" };
    var registros = CsvParser.LeerComoRegistros(ruta);
    var clavesVistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    int fila = 1;
    foreach (var r in registros)
    {
        fila++;
        resultado.Leidos++;
        try
        {
            var emailCliente = r.GetValueOrDefault("cliente_email", "");
            var nombreProducto = r.GetValueOrDefault("producto", "");
            var fechaTexto = r.GetValueOrDefault("fecha_venta", "");
            var cantidadTexto = r.GetValueOrDefault("cantidad", "");
            var montoTexto = r.GetValueOrDefault("monto_total", "");

            if (!Validaciones.TryParseFecha(fechaTexto, out var fechaVenta)) { resultado.RegistrarRechazo(fila, $"fecha_venta con formato invalido: '{fechaTexto}'"); continue; }
            if (!Validaciones.TryParseEntero(cantidadTexto, out var cantidad)) { resultado.RegistrarRechazo(fila, $"cantidad con formato invalido: '{cantidadTexto}'"); continue; }
            if (cantidad <= 0) { resultado.RegistrarRechazo(fila, $"cantidad debe ser mayor a 0: {cantidad}"); continue; }
            if (!Validaciones.TryParseDecimal(montoTexto, out var monto)) { resultado.RegistrarRechazo(fila, $"monto_total con formato invalido: '{montoTexto}'"); continue; }
            if (monto < 0) { resultado.RegistrarRechazo(fila, $"monto_total negativo: {monto}"); continue; }

            if (!clientesPorEmail.TryGetValue(emailCliente, out var idCliente))
            {
                resultado.RegistrarRechazo(fila, $"cliente no encontrado (integridad referencial): '{emailCliente}'");
                continue;
            }
            if (!productosPorNombre.TryGetValue(nombreProducto, out var idProducto))
            {
                resultado.RegistrarRechazo(fila, $"producto no encontrado (integridad referencial): '{nombreProducto}'");
                continue;
            }

            var claveDedupe = $"{idCliente}|{idProducto}|{fechaTexto}|{cantidad}|{monto}";
            if (!clavesVistas.Add(claveDedupe))
            {
                resultado.Duplicados++;
                continue;
            }

            var (_, estado) = repo.InsertarVenta(idCliente, idProducto, fechaVenta, cantidad, monto);

            switch (estado)
            {
                case "INSERTADO": resultado.Insertados++; break;
                case "DUPLICADO": resultado.Duplicados++; break;
                case "ERROR_FK": resultado.RegistrarRechazo(fila, "integridad referencial rechazada por la base de datos"); break;
                default: resultado.RegistrarRechazo(fila, $"resultado inesperado: {estado}"); break;
            }
        }
        catch (Exception ex)
        {
            resultado.RegistrarRechazo(fila, $"excepcion: {ex.Message}");
        }
    }
    return resultado;
}

static void ImprimirResumen(List<ResultadoCarga> resultados, int opinionesConsolidadas)
{
    Console.WriteLine();
    Console.WriteLine("=== RESUMEN DEL PROCESO DE CARGA ===");
    Console.WriteLine($"{"Archivo",-28}{"Leidos",8}{"Insertados",12}{"Duplicados",12}{"Rechazados",12}");
    Console.WriteLine(new string('-', 72));
    foreach (var r in resultados)
    {
        Console.WriteLine($"{r.Archivo,-28}{r.Leidos,8}{r.Insertados,12}{r.Duplicados,12}{r.Rechazados,12}");
    }
    Console.WriteLine(new string('-', 72));
    Console.WriteLine($"Opiniones consolidadas en tabla maestra 'Opiniones': {opinionesConsolidadas}");
    Console.WriteLine();

    var totalLeidos = resultados.Sum(r => r.Leidos);
    var totalInsertados = resultados.Sum(r => r.Insertados);
    var totalDuplicados = resultados.Sum(r => r.Duplicados);
    var totalRechazados = resultados.Sum(r => r.Rechazados);
    Console.WriteLine($"TOTAL -> Leidos: {totalLeidos}, Insertados: {totalInsertados}, Duplicados: {totalDuplicados}, Rechazados: {totalRechazados}");

    Console.WriteLine();
    Console.WriteLine("=== DETALLE DE RECHAZOS ===");
    foreach (var r in resultados.Where(x => x.DetalleRechazos.Count > 0))
    {
        Console.WriteLine($"-- {r.Archivo} --");
        foreach (var motivo in r.DetalleRechazos)
        {
            Console.WriteLine($"  {motivo}");
        }
    }
}
