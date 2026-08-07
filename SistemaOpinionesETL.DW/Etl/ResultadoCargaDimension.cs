namespace SistemaOpinionesETL.DW.Etl;

public sealed class ResultadoCargaDimension
{
    public required string Dimension { get; init; }
    public int Leidos { get; set; }
    public int Insertados { get; set; }
    public int Actualizados { get; set; }
    public int SinCambios { get; set; }
    public long DuracionMs { get; set; }
}
