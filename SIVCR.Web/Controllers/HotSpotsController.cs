using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using SIVCR.Web.Models;
using SIVCR.Web.Services;

namespace SIVCR.Web.Controllers;

public sealed class HotSpotsController : Controller {
    private readonly ConsultaHotspots _consulta;
    private readonly IWebHostEnvironment _entorno;
    private readonly ILogger<HotSpotsController> _logger;

    public HotSpotsController( ConsultaHotspots consulta, IWebHostEnvironment entorno, 
                               ILogger<HotSpotsController> logger) {
        _consulta = consulta;
        _entorno = entorno;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] FiltroHotspots filtros,
        CancellationToken cancellationToken) {
        if (!_entorno.IsDevelopment()) {
            return NotFound();
        }

        try {
            var siniestros = await _consulta.ConsultarFiltradosAsync(
                filtros,
                cancellationToken);
            var agrupaciones = _consulta.AgruparPorDistritoYPeriodo(siniestros);
            return Json(new
            {
                coleccion = "Incidencias",
                unidadAgrupacion = "distrito",
                periodoAgrupacion = "año-mes",
                filtros,
                documentosRecuperados = siniestros.Count,
                identificadoresUnicos = siniestros
                    .Select(siniestro => siniestro.Id)
                    .Distinct(StringComparer.Ordinal)
                    .Count(),
                cantidadAgrupaciones = agrupaciones.Count,
                siniestrosUnicosAgrupados = agrupaciones.Sum(
                    agrupacion => agrupacion.SiniestrosUnicos),
                agrupaciones,
                muestra = siniestros.Take(5)
            });
        }
        catch (MongoException error) {
            _logger.LogError(error, "Falló la consulta de siniestros en MongoDB.");
            return Problem(
                title: "No se pudo consultar los siniestros en MongoDB.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        catch (InvalidOperationException error) {
            _logger.LogError(error, "La consulta de siniestros no está configurada.");
            return Problem(
                title: error.Message,
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        catch (ArgumentException error) {
            return BadRequest(new { mensaje = error.Message });
        }
    }
}
