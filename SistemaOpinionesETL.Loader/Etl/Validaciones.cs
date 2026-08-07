using System.Globalization;
using System.Text.RegularExpressions;

namespace SistemaOpinionesETL.Loader.Etl;

public static partial class Validaciones
{
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex RegexEmail();

    public static bool EsEmailValido(string email) =>
        !string.IsNullOrWhiteSpace(email) && RegexEmail().IsMatch(email);

    public static bool EsObligatorioVacio(string valor) => string.IsNullOrWhiteSpace(valor);

    public static bool TryParseFecha(string valor, out DateTime fecha) =>
        DateTime.TryParseExact(valor, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha);

    public static bool TryParseDecimal(string valor, out decimal resultado) =>
        decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out resultado);

    public static bool TryParseEntero(string valor, out int resultado) =>
        int.TryParse(valor, NumberStyles.Integer, CultureInfo.InvariantCulture, out resultado);
}
