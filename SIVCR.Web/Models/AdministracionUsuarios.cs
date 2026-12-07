namespace SIVCR.Web.Models;

public static class RolesUsuario
{
    public const string Administrador = "Administrador";
    public const string AnalistaTransito = "AnalistaTransito";
    public const string ConsultorPublico = "ConsultorPublico";

    public const string RolesConsulta =
    ConsultorPublico + "," + AnalistaTransito + "," + Administrador;

public const string RolesAnalitica =
    AnalistaTransito + "," + Administrador;

    public static bool EsValido(string? rol) =>
        rol is Administrador or AnalistaTransito or ConsultorPublico;

    public static string NombreVisible(string rol) => rol switch
    {
        Administrador => "Administrador",
        AnalistaTransito => "Analista de tránsito",
        ConsultorPublico => "Consultor público",
        _ => rol
    };
}

public sealed record CuentaResumen(
    string Id,
    string NombreUsuario,
    string Rol,
    int VersionSesion
);

public sealed record AdministracionUsuariosViewModel(
    string MiId,
    IReadOnlyList<CuentaResumen> Cuentas
);

public enum ResultadoCambioRol
{
    Actualizado,
    SinCambios,
    DebeIniciarSesion,
    AccesoDenegado,
    DatosInvalidos,
    CuentaNoEncontrada,
    Conflicto
}