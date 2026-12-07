using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIVCR.Web.Models;

namespace SIVCR.Web.Controllers;

public sealed class UsuariosPreviewController : Controller
{
    [AllowAnonymous]
    [HttpGet("/Usuarios/Preview")]
    public IActionResult Index()
    {
        var modelo = new AdministracionUsuariosViewModel(
            MiId: "demo-1",
            Cuentas: new[]
            {
                new CuentaResumen("demo-1", "steven.demo",   RolesUsuario.Administrador,   1),
                new CuentaResumen("demo-2", "admin2.demo",   RolesUsuario.Administrador,   1),
                new CuentaResumen("demo-3", "analista.demo", RolesUsuario.AnalistaTransito, 1),
                new CuentaResumen("demo-4", "consulta.demo", RolesUsuario.ConsultorPublico, 1)
            }
        );

        ViewData["EsPreview"] = true;
        return View("~/Views/Usuarios/Index.cshtml", modelo);
    }
}