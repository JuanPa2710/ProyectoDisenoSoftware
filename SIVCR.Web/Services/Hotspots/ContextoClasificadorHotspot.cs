using SIVCR.Web.Models;

namespace SIVCR.Web.Services.Hotspots;

public sealed class ContextoClasificadorHotspot {
    public ContextoClasificadorHotspot(IClasificadorHotspot estrategia) {
        Estrategia = estrategia ?? throw new ArgumentNullException(nameof(estrategia));
    }

    public IClasificadorHotspot Estrategia { get; private set; }

    public void CambiarEstrategia(IClasificadorHotspot estrategia) {
        Estrategia = estrategia ?? throw new ArgumentNullException(nameof(estrategia));
    }

    public IReadOnlyList<SiniestroHotspotsAgrupado> Clasificar(
        IEnumerable<SiniestroHotspotsAgrupado> agrupaciones) {
        ArgumentNullException.ThrowIfNull(agrupaciones);

        return agrupaciones
            .Select(agrupacion => {
                ArgumentNullException.ThrowIfNull(agrupacion);

                var resultado = Estrategia.Clasificar(agrupacion);
                return new SiniestroHotspotsAgrupado {
                    Anio = agrupacion.Anio,
                    Mes = agrupacion.Mes,
                    Provincia = agrupacion.Provincia,
                    Canton = agrupacion.Canton,
                    Distrito = agrupacion.Distrito,
                    Cantidad = agrupacion.Cantidad,
                    EsPuntoCaliente = resultado.EsPuntoCaliente,
                    Clasificacion = resultado.Clasificacion,
                    Regla = resultado.Regla,
                    Umbral = resultado.Umbral
                };
            })
            .ToArray();
    }
}
