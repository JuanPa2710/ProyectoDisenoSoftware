using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using SIVCR.Web.Models;
using SIVCR.Web.Services;
using SIVCR.Web.Services.Hotspots;
using Microsoft.AspNetCore.Authorization;


namespace SIVCR.Web.Controllers;
[Authorize(Roles = RolesUsuario.RolesAnalitica)]
public sealed class HotSpotsController : Controller {
    private readonly ConsultaHotspots _consulta;
    private readonly ILogger<HotSpotsController> _logger;

    public HotSpotsController( ConsultaHotspots consulta,
                               ILogger<HotSpotsController> logger) {
        _consulta = consulta;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] FiltroHotspots filtros,
        CancellationToken cancellationToken) {
        var anios = Array.Empty<int>();
        try {
            var siniestros = await _consulta.ConsultarFiltradosAsync(
                filtros,
                cancellationToken);
            var agrupaciones = _consulta.AgruparPorDistritoYPeriodo(siniestros);
            anios = (await _consulta.ObtenerAniosAsync(cancellationToken)).ToArray();
            IClasificadorHotspot clasificador = filtros.Estrategia switch
            {
                "UmbralFijo" => new EstrategiaUmbralFijo(filtros.Umbral),
                "Percentil" => new EstrategiaPercentil(
                    agrupaciones,
                    filtros.Percentil),
                _ => throw new ArgumentException(
                    "La estrategia debe ser UmbralFijo o Percentil.")
            };
            var contexto = new ContextoClasificadorHotspot(clasificador);
            var resultados = contexto.Clasificar(agrupaciones)
                .OrderByDescending(resultado => resultado.EsPuntoCaliente)
                .ThenByDescending(resultado => resultado.Cantidad)
                .ThenBy(resultado => resultado.Provincia, StringComparer.Ordinal)
                .ThenBy(resultado => resultado.Canton, StringComparer.Ordinal)
                .ThenBy(resultado => resultado.Distrito, StringComparer.Ordinal)
                .ThenBy(resultado => resultado.Anio)
                .ThenBy(resultado => resultado.Mes)
                .ToArray();
            return View(new HotspotsViewModel
            {
                Filtros = filtros,
                Anios = anios,
                DocumentosRecuperados = siniestros.Count,
                IdentificadoresUnicos = siniestros.Select(siniestro => siniestro.Id)
                    .Distinct(StringComparer.Ordinal).Count(),
                Agrupaciones = resultados,
                TotalPuntosCalientes = resultados.Count(resultado => resultado.EsPuntoCaliente)
            });
        }
        catch (MongoException error) {
            _logger.LogError(error, "Falló la consulta de siniestros en MongoDB.");
            return View(new HotspotsViewModel { Filtros = filtros, Error = "No fue posible consultar MongoDB. Verifique que el túnel esté activo." });
        }
        catch (InvalidOperationException error) {
            _logger.LogError(error, "La consulta de siniestros no está configurada.");
            return View(new HotspotsViewModel { Filtros = filtros, Error = error.Message });
        }
        catch (ArgumentException error) {
            return View(new HotspotsViewModel { Filtros = filtros, Error = error.Message });
        }
    }
}
