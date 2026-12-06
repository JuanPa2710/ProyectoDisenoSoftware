using SIVCR.Web.Models;

namespace SIVCR.Web.Services;

public record RutaOpcion(string Codigo, string Nombre);

public interface IPrediccionRiesgoServicio
{
    IReadOnlyList<string> ObtenerProvincias();
    IReadOnlyList<RutaOpcion> ObtenerRutas(string provincia);
    IReadOnlyList<int> ObtenerKilometros(string ruta);

    /// <summary>
    /// Genera la estimación. Debe devolver el ViewModel con Estado = Resultado,
    /// FueraDeCobertura o DatosInsuficientes. No debe modificar datos históricos ni el modelo.
    /// </summary>
    Task<PrediccionRiesgoViewModel> EstimarAsync(PrediccionFiltros filtros, CancellationToken ct = default);
}
