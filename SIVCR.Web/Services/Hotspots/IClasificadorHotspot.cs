using SIVCR.Web.Models;

namespace SIVCR.Web.Services.Hotspots;

public interface IClasificadorHotspot
{
    string NombreRegla { get; }

    ResultadoClasificacionHotspot Clasificar(SiniestroHotspotsAgrupado agrupacion);
}

public sealed record ResultadoClasificacionHotspot(
    bool EsPuntoCaliente,
    string Clasificacion,
    string Regla,
    int Umbral);
