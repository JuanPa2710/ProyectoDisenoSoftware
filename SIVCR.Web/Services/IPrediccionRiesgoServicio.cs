using SIVCR.Web.Models;

namespace SIVCR.Web.Services;

public record CatalogosRiesgo(
    IReadOnlyList<string> Provincias,
    IReadOnlyList<string> Climas,
    IReadOnlyList<string> Franjas,
    IReadOnlyList<string> Calzadas,
    IReadOnlyList<int> Anios);

public interface IPrediccionRiesgoServicio
{
    Task<CatalogosRiesgo> ObtenerCatalogosAsync(CancellationToken ct = default);
    Task<IReadOnlyList<RutaOpcion>> ObtenerRutasAsync(string provincia, CancellationToken ct = default);
    Task<IReadOnlyList<double>> ObtenerKilometrosAsync(string? provincia, string ruta, CancellationToken ct = default);
    Task<PrediccionRiesgoViewModel> EstimarAsync(PrediccionFiltros filtros, CancellationToken ct = default);
}