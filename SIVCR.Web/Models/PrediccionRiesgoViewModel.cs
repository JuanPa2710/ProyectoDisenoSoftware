using System.ComponentModel.DataAnnotations;

namespace SIVCR.Web.Models;

public enum NivelRiesgo { Bajo, Medio, Alto }

public enum EstadoPrediccion
{
    /// <summary>Aún no se ha solicitado ninguna estimación.</summary>
    Inicial,
    /// <summary>Flujo principal: estimación generada.</summary>
    Resultado,
    /// <summary>Flujo alternativo 2: tramo sin datos históricos suficientes.</summary>
    FueraDeCobertura,
    /// <summary>Excepción 1: falta una fuente vigente (p. ej. estado de calzada).</summary>
    DatosInsuficientes
}

public class PrediccionFiltros
{
    [Required(ErrorMessage = "Seleccione una provincia.")]
    public string? Provincia { get; set; }

    [Required(ErrorMessage = "Seleccione una ruta nacional.")]
    public string? Ruta { get; set; }

    [Required(ErrorMessage = "Seleccione el km inicial.")]
    public int? KmDesde { get; set; }

    [Required(ErrorMessage = "Seleccione el km final.")]
    public int? KmHasta { get; set; }

    [Required(ErrorMessage = "Seleccione una fecha.")]
    [DataType(DataType.Date)]
    public DateTime? Fecha { get; set; }

    [Required(ErrorMessage = "Seleccione una franja horaria.")]
    public string? Franja { get; set; } = "Noche";
}

/// <summary>Tarjeta de "Condiciones utilizadas" (clima, franja, calzada).</summary>
public record CondicionPrediccion(string Etiqueta, string Valor, string Detalle, bool SinDato = false);

/// <summary>Barra del gráfico "Riesgo por franja horaria en este tramo".</summary>
public record RiesgoFranja(string Franja, decimal Probabilidad);

public class PrediccionRiesgoViewModel
{
    public static readonly string[] Franjas = { "Madrugada", "Mañana", "Tarde", "Noche" };

    public static readonly Dictionary<string, string> RangosFranja = new()
    {
        ["Madrugada"] = "00:00–05:59",
        ["Mañana"] = "06:00–11:59",
        ["Tarde"] = "12:00–17:59",
        ["Noche"] = "18:00–23:59"
    };

    // Umbrales propuestos (por validar con el modelo): Bajo 0–30, Medio 30–60, Alto 60–100.
    public const decimal UmbralMedio = 30m;
    public const decimal UmbralAlto = 60m;

    public PrediccionFiltros Filtros { get; set; } = new();
    public IReadOnlyList<string> Provincias { get; set; } = Array.Empty<string>();
    public EstadoPrediccion Estado { get; set; } = EstadoPrediccion.Inicial;

    // Resultado
    public decimal Probabilidad { get; set; }
    public IReadOnlyList<CondicionPrediccion> Condiciones { get; set; } = Array.Empty<CondicionPrediccion>();
    public IReadOnlyList<RiesgoFranja> RiesgoPorFranja { get; set; } = Array.Empty<RiesgoFranja>();

    // Mensajes de los estados alternativos
    public string? Mensaje { get; set; }

    // Metadatos del modelo
    public string? ModeloVersion { get; set; }
    public string? ModeloEntrenado { get; set; }

    public string? NombreRuta { get; set; }

    public NivelRiesgo Nivel => NivelDe(Probabilidad);

    public static NivelRiesgo NivelDe(decimal p) =>
        p >= UmbralAlto ? NivelRiesgo.Alto : p >= UmbralMedio ? NivelRiesgo.Medio : NivelRiesgo.Bajo;
}
