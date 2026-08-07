namespace SistemaOpinionesETL.Loader.Etl;

public static class ClasificadorSentimiento
{
    private static readonly string[] NegacionesFuertes =
    {
        "no lo recomiendo", "no recomiendo", "no funciona", "no me gusto", "no me gustaron", "nunca mas"
    };

    private static readonly string[] Positivas =
    {
        "excelente", "genial", "encanta", "encantad", "buenisim", "buena calidad", "recomiendo",
        "recomendad", "satisfech", "comodo", "comoda", "perfecto", "perfecta", "increible",
        "feliz", "content", "maravillos", "amo"
    };

    private static readonly string[] Negativas =
    {
        "malo", "mala", "pesim", "terrible", "decepcion", "defectuos", "roto", "rota",
        "devolvi", "horrible", "pobre calidad", "incorrecta", "incomodo", "incomodos",
        "rompio", "rompieron", "despegaron", "desconectan"
    };

    public static string Clasificar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return "Neutra";

        var t = texto.ToLowerInvariant();

        if (NegacionesFuertes.Any(t.Contains)) return "Negativa";

        bool pos = Positivas.Any(t.Contains);
        bool neg = Negativas.Any(t.Contains);

        if (pos && !neg) return "Positiva";
        if (neg && !pos) return "Negativa";
        return "Neutra";
    }
}
