namespace SIVCR.Web.Models;

public sealed class SiniestroHotspots {
    public string Id { get; init; } = "";
    public int? Anio { get; init; }
    public int? Mes { get; init; }
    public int? DiaSemana { get; init; }
    public string? IntervaloHora { get; init; }
    public string? Provincia { get; init; }
    public string? Canton { get; init; }
    public string? Distrito { get; init; }
    public string? Ruta { get; init; }
    public double? Kilometro { get; init; }
    public string? KilometroOriginal { get; init; }
    public string? ClaseAccidente { get; init; }
    public string? TipoAccidente { get; init; }
    public string? FranjaHoraria { get; init; }
    public string? Clima { get; init; }
    public string? EstadoCalzada { get; init; }
}
