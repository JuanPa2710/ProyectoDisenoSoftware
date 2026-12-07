namespace SIVCR.Web.Models;

public sealed class FiltroHotspots {
    public int? Anio { get; set; } = 2024;
    public int? Mes { get; set; }
    public string? Provincia { get; set; }
    public string? Canton { get; set; }
    public string? Distrito { get; set; }
    public string? Ruta { get; set; }
    public string Estrategia { get; set; } = "UmbralFijo";
    public int Umbral { get; set; } = 50;
    public int Percentil { get; set; } = 80;
}
