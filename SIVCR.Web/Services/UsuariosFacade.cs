using System.Security.Claims;
using SIVCR.Web.Models;

namespace SIVCR.Web.Services;

public sealed class UsuariosFacade
{
    private readonly AutorizacionUsuarios _autorizacion;
    private readonly UsuariosService _usuarios;

    public UsuariosFacade(
        AutorizacionUsuarios autorizacion,
        UsuariosService usuarios)
    {
        _autorizacion = autorizacion;
        _usuarios = usuarios;
    }

    public async Task<AdministracionUsuariosViewModel?> ConsultarAsync(
        ClaimsPrincipal identidad,
        CancellationToken ct)
    {
        var admin = await _autorizacion.ObtenerAdministradorAsync(identidad, ct);

        if (admin is null)
            return null;

        var cuentas = await _usuarios.ListarAsync(ct);
        return new AdministracionUsuariosViewModel(admin.Id, cuentas);
    }

    public async Task<ResultadoCambioRol> CambiarRolAsync(
        ClaimsPrincipal identidad,
        string? idDestino,
        string? nuevoRol,
        int versionEsperada,
        CancellationToken ct)
    {
        var admin = await _autorizacion.ObtenerAdministradorAsync(identidad, ct);

        if (admin is null)
            return ResultadoCambioRol.AccesoDenegado;

        if (nuevoRol is null || !RolesUsuario.EsValido(nuevoRol) ||
            versionEsperada < 1)
            return ResultadoCambioRol.DatosInvalidos;

        var destino = await _usuarios.BuscarAsync(idDestino, ct);

        if (destino is null)
            return ResultadoCambioRol.CuentaNoEncontrada;

        if (destino.VersionSesion != versionEsperada)
            return ResultadoCambioRol.Conflicto;

        if (destino.Rol == nuevoRol)
            return ResultadoCambioRol.SinCambios;

        var esMiCuenta = destino.Id == admin.Id;

        if (destino.Rol == RolesUsuario.Administrador && !esMiCuenta)
            return ResultadoCambioRol.AccesoDenegado;

        var actualizado = await _usuarios.ActualizarRolAsync(destino, nuevoRol, ct);

        if (!actualizado)
            return ResultadoCambioRol.Conflicto;

        return esMiCuenta
            ? ResultadoCambioRol.DebeIniciarSesion
            : ResultadoCambioRol.Actualizado;
    }
}