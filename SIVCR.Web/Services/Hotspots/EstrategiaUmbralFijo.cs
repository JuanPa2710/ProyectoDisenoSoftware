using SIVCR.Web.Models;

namespace SIVCR.Web.Services.Hotspots;

public sealed class EstrategiaUmbralFijo : IClasificadorHotspot
{
    public EstrategiaUmbralFijo(int umbral)
    {
        if (umbral < 1)
            throw new ArgumentOutOfRangeException(nameof(umbral), "El umbral debe ser mayor que cero.");

        Umbral = umbral;
    }

    public int Umbral { get; }

    public string NombreRegla => $"Umbral fijo (≥ {Umbral})";

    public ResultadoClasificacionHotspot Clasificar(SiniestroHotspotsAgrupado agrupacion)
    {
        ArgumentNullException.ThrowIfNull(agrupacion);
        var esPuntoCaliente = agrupacion.Cantidad >= Umbral;

        return new ResultadoClasificacionHotspot(
            esPuntoCaliente,
            esPuntoCaliente ? "Punto caliente" : "No es punto caliente",
            NombreRegla,
            Umbral);
    }
}
