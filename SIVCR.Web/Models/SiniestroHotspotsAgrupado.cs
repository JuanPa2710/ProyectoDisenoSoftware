namespace SIVCR.Web.Models;

public sealed class SiniestroHotspotsAgrupado {
    public int? Anio { get; init; }
    public int? Mes { get; init; }
    public string? Provincia { get; init; }
    public string? Canton { get; init; }
    public string? Distrito { get; init; }
    public int Cantidad { get; init; }
    public bool EsPuntoCaliente { get; init; }
    public string Clasificacion { get; init; } = "";
    public string Regla { get; init; } = "";
    public int Umbral { get; init; }
}
