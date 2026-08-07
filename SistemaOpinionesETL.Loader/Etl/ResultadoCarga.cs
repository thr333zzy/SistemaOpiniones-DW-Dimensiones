namespace SistemaOpinionesETL.Loader.Etl;

public class ResultadoCarga
{
    public required string Archivo { get; init; }
    public int Leidos { get; set; }
    public int Insertados { get; set; }
    public int Duplicados { get; set; }
    public int Rechazados { get; set; }
    public List<string> DetalleRechazos { get; } = new();

    public void RegistrarRechazo(int numeroFila, string motivo)
    {
        Rechazados++;
        DetalleRechazos.Add($"Fila {numeroFila}: {motivo}");
    }
}
