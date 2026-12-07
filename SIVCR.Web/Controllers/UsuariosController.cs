using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIVCR.Web.Models;
using SIVCR.Web.Services;


namespace SIVCR.Web.Controllers;

[Authorize(Roles = RolesUsuario.Administrador)]
public sealed class UsuariosController : Controller
{
    private readonly UsuariosFacade _fachada;

    public UsuariosController(UsuariosFacade fachada)
    {
        _fachada = fachada;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var modelo = await _fachada.ConsultarAsync(User, ct);

        if (modelo is null)
            return Forbid();

        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarRol(
        [FromForm] string? idDestino,
        [FromForm] string? nuevoRol,
        [FromForm] int versionEsperada,
        CancellationToken ct)
    {
        var resultado = await _fachada.CambiarRolAsync(
            User, idDestino, nuevoRol, versionEsperada, ct);

        switch (resultado)
        {
            case ResultadoCambioRol.Actualizado:
                TempData["MensajeUsuarios"] = "Rol actualizado.";
                break;

            case ResultadoCambioRol.SinCambios:
                TempData["MensajeUsuarios"] = "La cuenta ya tenía ese rol.";
                break;

            case ResultadoCambioRol.DebeIniciarSesion:
    await HttpContext.SignOutAsync(
        CookieAuthenticationDefaults.AuthenticationScheme);

    HttpContext.Session.Clear();

    TempData["AvisoLogin"] =
        "Tu rol cambió. Iniciá sesión de nuevo para continuar.";

    return RedirectToAction("Login", "Cuenta");

            case ResultadoCambioRol.AccesoDenegado:
                return Forbid();

            case ResultadoCambioRol.CuentaNoEncontrada:
                return NotFound("La cuenta ya no existe.");

            case ResultadoCambioRol.Conflicto:
                TempData["MensajeUsuarios"] =
                    "La cuenta cambió mientras tenías abierta la pantalla. " +
                    "Revisá su rol actual antes de volver a guardar.";
                break;

            default:
                return BadRequest("Los datos del cambio de rol son inválidos.");
        }

        return RedirectToAction(nameof(Index));
    }
}