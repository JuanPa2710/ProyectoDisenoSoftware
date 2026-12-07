using System.Security.Claims;
using SIVCR.Web.Models;

namespace SIVCR.Web.Services;

public sealed class AutorizacionUsuarios
{
    public const string ClaimVersion = "versionSesion";

    private readonly UsuariosService _usuarios;

    public AutorizacionUsuarios(UsuariosService usuarios)
    {
        _usuarios = usuarios;
    }

    public async Task<CuentaResumen?> ObtenerCuentaVigenteAsync(
        ClaimsPrincipal identidad,
        CancellationToken ct)
    {
        if (identidad.Identity?.IsAuthenticated != true)
            return null;

        var id = identidad.FindFirstValue(ClaimTypes.NameIdentifier);
        var textoVersion = identidad.FindFirstValue(ClaimVersion);

        if (!int.TryParse(textoVersion, out var versionCookie))
            return null;

        var cuenta = await _usuarios.BuscarAsync(id, ct);

        if (cuenta is null || cuenta.VersionSesion != versionCookie)
            return null;

        return cuenta;
    }

    public async Task<CuentaResumen?> ObtenerAdministradorAsync(
        ClaimsPrincipal identidad,
        CancellationToken ct)
    {
        var cuenta = await ObtenerCuentaVigenteAsync(identidad, ct);

        return cuenta?.Rol == RolesUsuario.Administrador ? cuenta : null;
    }
}