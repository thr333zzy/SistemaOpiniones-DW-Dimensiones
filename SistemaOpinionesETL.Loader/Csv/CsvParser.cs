using System.Text;

namespace SistemaOpinionesETL.Loader.Csv;

public static class CsvParser
{
    public static List<Dictionary<string, string>> LeerComoRegistros(string rutaArchivo)
    {
        var filas = LeerFilas(rutaArchivo);
        var registros = new List<Dictionary<string, string>>();
        if (filas.Count == 0) return registros;

        var encabezados = filas[0];
        for (int i = 1; i < filas.Count; i++)
        {
            var fila = filas[i];
            var registro = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int j = 0; j < encabezados.Length; j++)
            {
                registro[encabezados[j].Trim()] = j < fila.Length ? fila[j].Trim() : string.Empty;
            }
            registros.Add(registro);
        }
        return registros;
    }

    private static List<string[]> LeerFilas(string rutaArchivo)
    {
        var lineas = File.ReadAllLines(rutaArchivo, Encoding.UTF8);
        var filas = new List<string[]>();
        foreach (var linea in lineas)
        {
            if (string.IsNullOrWhiteSpace(linea)) continue;
            filas.Add(ParsearLinea(linea));
        }
        return filas;
    }

    private static string[] ParsearLinea(string linea)
    {
        var campos = new List<string>();
        var actual = new StringBuilder();
        bool dentroComillas = false;

        for (int i = 0; i < linea.Length; i++)
        {
            char c = linea[i];
            if (dentroComillas)
            {
                if (c == '"')
                {
                    if (i + 1 < linea.Length && linea[i + 1] == '"')
                    {
                        actual.Append('"');
                        i++;
                    }
                    else
                    {
                        dentroComillas = false;
                    }
                }
                else
                {
                    actual.Append(c);
                }
            }
            else
            {
                if (c == '"') dentroComillas = true;
                else if (c == ',') { campos.Add(actual.ToString()); actual.Clear(); }
                else actual.Append(c);
            }
        }
        campos.Add(actual.ToString());
        return campos.ToArray();
    }
}
