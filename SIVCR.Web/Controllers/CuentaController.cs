using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIVCR.Web.Models;
using SIVCR.Web.Services;

namespace SIVCR.Web.Controllers;


[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class CuentaController : Controller
{
    private readonly UsuariosService _usuarios;

    public CuentaController(UsuariosService usuarios)
    {
        _usuarios = usuarios;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        LoginViewModel modelo,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(modelo);

        var cuenta = await _usuarios.AutenticarAsync(
            modelo.NombreUsuario, modelo.Clave, ct);

        if (cuenta is null)
        {
            ModelState.AddModelError(
                "", "El usuario o la contraseña son incorrectos.");

            return View(modelo);
        }

        const string esquema = CookieAuthenticationDefaults.AuthenticationScheme;

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, cuenta.Id),
            new Claim(ClaimTypes.Name, cuenta.NombreUsuario),
            new Claim(ClaimTypes.Role, cuenta.Rol),
            new Claim(
                AutorizacionUsuarios.ClaimVersion,
                cuenta.VersionSesion.ToString(CultureInfo.InvariantCulture))
        };

        var identidad = new ClaimsIdentity(claims, esquema);

        await HttpContext.SignInAsync(
            esquema, new ClaimsPrincipal(identidad));

        if (modelo.ReturnUrl is not null && Url.IsLocalUrl(modelo.ReturnUrl))
            return LocalRedirect(modelo.ReturnUrl);

        var controladorInicio = cuenta.Rol switch
        {
            RolesUsuario.Administrador => "Usuarios",
            RolesUsuario.AnalistaTransito => "HotSpots",
            _ => "Home"
        };

        return RedirectToAction("Index", controladorInicio);
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Registro()
    {
        return View(new RegistroViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registro(
        RegistroViewModel modelo,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(modelo);

        var creada = await _usuarios.RegistrarConsultorAsync(
            modelo.NombreUsuario, modelo.Clave, ct);

        if (!creada)
        {
            ModelState.AddModelError(
                nameof(modelo.NombreUsuario),
                "Ese nombre de usuario ya está en uso.");

            return View(modelo);
        }

        TempData["AvisoLogin"] =
            "Cuenta creada como consultor público. Ya podés iniciar sesión.";

        return RedirectToAction(nameof(Login));
    }
[HttpGet("/interno/sesion/administrador")]
[Authorize(Roles = RolesUsuario.Administrador)]
public IActionResult ValidarAdministrador()
{
    return NoContent();
}
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        HttpContext.Session.Clear();

        return RedirectToAction(nameof(Login));
    }
}