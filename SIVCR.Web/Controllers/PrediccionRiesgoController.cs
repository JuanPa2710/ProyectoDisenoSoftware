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

    // GET /PrediccionRiesgo?Provincia=..&Ruta=..&KmDesde=..&KmHasta=..&Fecha=..&Franja=..
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] PrediccionFiltros filtros, CancellationToken ct)
    {
        var enviado = Request.Query.ContainsKey(nameof(PrediccionFiltros.Provincia));
        filtros.Fecha ??= DateTime.Today;

        PrediccionRiesgoViewModel vm;
        if (!enviado)
        {
            vm = new PrediccionRiesgoViewModel { Filtros = filtros };
        }
        else
        {
            if (filtros.KmDesde is { } d && filtros.KmHasta is { } h && h <= d)
                ModelState.AddModelError(nameof(filtros.KmHasta), "El km final debe ser mayor que el km inicial.");

            if (!ModelState.IsValid)
            {
                vm = new PrediccionRiesgoViewModel { Filtros = filtros };
            }
            else
            {
                vm = await _servicio.EstimarAsync(filtros, ct);
            }
        }

        vm.Provincias = _servicio.ObtenerProvincias();
        return View(vm);
    }

    // JSON para los combos en cascada: ?provincia=Limón[&ruta=32]
    [HttpGet]
    public IActionResult OpcionesTramo(string? provincia, string? ruta)
    {
        var rutas = string.IsNullOrWhiteSpace(provincia)
            ? Array.Empty<RutaOpcion>()
            : _servicio.ObtenerRutas(provincia);
        var kms = string.IsNullOrWhiteSpace(ruta) ? Array.Empty<int>() : _servicio.ObtenerKilometros(ruta);
        return Json(new { rutas = rutas.Select(r => new { codigo = r.Codigo, nombre = r.Nombre }), kilometros = kms });
    }
}
