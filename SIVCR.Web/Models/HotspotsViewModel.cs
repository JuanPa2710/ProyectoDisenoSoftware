namespace SIVCR.Web.Models;

public sealed class HotspotsViewModel
{
    public FiltroHotspots Filtros { get; set; } = new();
    public IReadOnlyList<int> Anios { get; set; } = [];
    public IReadOnlyList<SiniestroHotspotsAgrupado> Agrupaciones { get; set; } = [];
    public int DocumentosRecuperados { get; set; }
    public int IdentificadoresUnicos { get; set; }
    public int TotalPuntosCalientes { get; set; }
    public string? Error { get; set; }
}
