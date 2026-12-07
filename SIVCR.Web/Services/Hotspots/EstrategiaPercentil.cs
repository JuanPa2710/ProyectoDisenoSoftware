using SIVCR.Web.Models;

namespace SIVCR.Web.Services.Hotspots;

public sealed class EstrategiaPercentil : IClasificadorHotspot {
    private readonly int? _cantidadCorte;

    public EstrategiaPercentil(
        IEnumerable<SiniestroHotspotsAgrupado> agrupaciones,
        int percentil = 80) {
        ArgumentNullException.ThrowIfNull(agrupaciones);

        if (percentil is < 0 or > 100) {
            throw new ArgumentOutOfRangeException(
                nameof(percentil),
                "El percentil debe estar entre 0 y 100.");
        }

        Percentil = percentil;
        var cantidades = agrupaciones
            .Select(agrupacion => agrupacion?.Cantidad
                ?? throw new ArgumentException(
                    "La lista no puede contener agrupaciones nulas.",
                    nameof(agrupaciones)))
            .Order()
            .ToArray();

        if (cantidades.Length > 0) {
            var indice = percentil == 0
                ? 0
                : (int)Math.Ceiling(percentil / 100m * cantidades.Length) - 1;
            _cantidadCorte = cantidades[indice];
        }
    }

    public int Percentil { get; }

    public string NombreRegla => _cantidadCorte.HasValue
        ? $"Percentil {Percentil} (cantidad ≥ {_cantidadCorte.Value})"
        : $"Percentil {Percentil} (sin grupos)";

    public ResultadoClasificacionHotspot Clasificar(
        SiniestroHotspotsAgrupado agrupacion) {
        ArgumentNullException.ThrowIfNull(agrupacion);

        if (!_cantidadCorte.HasValue) {
            throw new InvalidOperationException(
                "No se puede clasificar con percentil porque no hay grupos.");
        }

        var esPuntoCaliente = agrupacion.Cantidad >= _cantidadCorte.Value;
        return new ResultadoClasificacionHotspot(
            esPuntoCaliente,
            esPuntoCaliente ? "Punto caliente" : "No es punto caliente",
            NombreRegla,
            _cantidadCorte.Value);
    }
}