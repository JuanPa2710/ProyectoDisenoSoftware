using Microsoft.AspNetCore.Mvc;
using SIVCR.Web.Models;
using SIVCR.Web.Services;
using Microsoft.AspNetCore.Authorization;


namespace SIVCR.Web.Controllers;

[Authorize(Roles = RolesUsuario.RolesAnalitica)]
public class PrediccionRiesgoController : Controller
{
    private readonly IPrediccionRiesgoServicio _servicio;

    public PrediccionRiesgoController(IPrediccionRiesgoServicio servicio) => _servicio = servicio;

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] PrediccionFiltros filtros, CancellationToken ct)
    {
        var catalogos = await _servicio.ObtenerCatalogosAsync(ct);

        var enviado = Request.Query.ContainsKey(nameof(PrediccionFiltros.Clima))
            || Request.Query.ContainsKey(nameof(PrediccionFiltros.FranjaHoraria))
            || Request.Query.ContainsKey(nameof(PrediccionFiltros.EstadoCalzada))
            || Request.Query.ContainsKey(nameof(PrediccionFiltros.Provincia));

        if (!enviado && catalogos.Anios.Count > 0)
        {
            filtros.AnioDesde ??= catalogos.Anios.First();
            filtros.AnioHasta ??= catalogos.Anios.Last();
        }

        PrediccionRiesgoViewModel vm;
        if (!enviado)
        {
            vm = new PrediccionRiesgoViewModel { Filtros = filtros };
        }
        else
        {
            if (filtros.KmDesde.HasValue && filtros.KmHasta.HasValue && filtros.KmHasta.Value < filtros.KmDesde.Value)
            {
                ModelState.AddModelError(
                    nameof(filtros.KmHasta),
                    "El km final debe ser mayor o igual al km inicial.");
            }

            var inicioOrden = (filtros.AnioDesde ?? 0) * 100 + (filtros.MesDesde ?? 1);
            var finOrden = (filtros.AnioHasta ?? 0) * 100 + (filtros.MesHasta ?? 12);

            if (filtros.AnioDesde.HasValue && filtros.AnioHasta.HasValue && finOrden < inicioOrden)
            {
                ModelState.AddModelError(
                    nameof(filtros.AnioHasta),
                    "El período final debe ser mayor o igual al período inicial.");
            }

            vm = !ModelState.IsValid
                ? new PrediccionRiesgoViewModel { Filtros = filtros }
                : await _servicio.EstimarAsync(filtros, ct);
        }

        vm.Provincias = catalogos.Provincias;
        vm.ClimasDisponibles = catalogos.Climas;
        vm.FranjasDisponibles = catalogos.Franjas;
        vm.CalzadasDisponibles = catalogos.Calzadas;
        vm.AniosDisponibles = catalogos.Anios;

        if (!string.IsNullOrWhiteSpace(filtros.Provincia))
            vm.RutasDisponibles = await _servicio.ObtenerRutasAsync(filtros.Provincia, ct);

        if (!string.IsNullOrWhiteSpace(filtros.Ruta))
            vm.KilometrosDisponibles = await _servicio.ObtenerKilometrosAsync(filtros.Provincia, filtros.Ruta, ct);

        return View(vm);
    }

    // JSON para los combos en cascada de Provincia -> Ruta -> Kilómetros
    [HttpGet]
    public async Task<IActionResult> OpcionesTramo(string? provincia, string? ruta, CancellationToken ct)
    {
        var rutas = string.IsNullOrWhiteSpace(provincia)
            ? Array.Empty<RutaOpcion>()
            : await _servicio.ObtenerRutasAsync(provincia, ct);

        var kms = string.IsNullOrWhiteSpace(ruta)
            ? Array.Empty<double>()
            : await _servicio.ObtenerKilometrosAsync(provincia, ruta, ct);

        return Json(new
        {
            rutas = rutas.Select(r => new { codigo = r.Codigo, nombre = r.Nombre }),
            kilometros = kms
        });
    }
}