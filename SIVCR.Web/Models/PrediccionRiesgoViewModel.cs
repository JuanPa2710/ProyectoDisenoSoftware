using System.ComponentModel.DataAnnotations;

namespace SIVCR.Web.Models;

public enum NivelRiesgo
{
    EvidenciaInsuficiente,
    Bajo,
    Medio,
    Alto
}

public enum EstadoPrediccion
{
    Inicial,
    Resultado,
    EvidenciaInsuficiente
}

public class PrediccionFiltros
{
    // Ubicación / tramo (opcionales o requeridos según prefieras)
    public string? Provincia { get; set; }
    public string? Ruta { get; set; }
    public double? KmDesde { get; set; }
    public double? KmHasta { get; set; }

    // Condiciones RF-7
    [Required(ErrorMessage = "Seleccione una condición climática.")]
    public string? Clima { get; set; }

    [Required(ErrorMessage = "Seleccione una franja horaria.")]
    public string? FranjaHoraria { get; set; }

    [Required(ErrorMessage = "Seleccione el estado de la calzada.")]
    public string? EstadoCalzada { get; set; }

    // Período RF-7
    [Required(ErrorMessage = "Seleccione el año de inicio.")]
    public int? AnioDesde { get; set; }

    [Range(1, 12)]
    public int? MesDesde { get; set; } = 1;

    [Required(ErrorMessage = "Seleccione el año de fin.")]
    public int? AnioHasta { get; set; }

    [Range(1, 12)]
    public int? MesHasta { get; set; } = 12;
}

public record CondicionPrediccion(string Etiqueta, string Valor, string Detalle, bool SinDato = false);

public record RiesgoFranja(string Franja, decimal? Porcentaje, int Numerador, int Denominador, NivelRiesgo Nivel);

public record RutaOpcion(string Codigo, string Nombre);

public class PrediccionRiesgoViewModel
{
    public const int MinimoEvidenciaValida = 30;
    public const decimal UmbralMedio = 10m;
    public const decimal UmbralAlto = 25m;

    public PrediccionFiltros Filtros { get; set; } = new();
    public EstadoPrediccion Estado { get; set; } = EstadoPrediccion.Inicial;

    // Catálogos desde MongoDB
    public IReadOnlyList<string> Provincias { get; set; } = Array.Empty<string>();
    public IReadOnlyList<RutaOpcion> RutasDisponibles { get; set; } = Array.Empty<RutaOpcion>();
    public IReadOnlyList<double> KilometrosDisponibles { get; set; } = Array.Empty<double>();
    public IReadOnlyList<string> ClimasDisponibles { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> FranjasDisponibles { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> CalzadasDisponibles { get; set; } = Array.Empty<string>();
    public IReadOnlyList<int> AniosDisponibles { get; set; } = Array.Empty<int>();

    public string? NombreRuta { get; set; }

    // Resultado explicativo RF-7
    public NivelRiesgo Nivel { get; set; } = NivelRiesgo.EvidenciaInsuficiente;
    public int Numerador { get; set; }
    public int Denominador { get; set; }
    public decimal? Porcentaje { get; set; }
    public string PeriodoTexto { get; set; } = string.Empty;
    public string FormulaTexto { get; set; } = string.Empty;
    public string Explicacion { get; set; } = string.Empty;

    public IReadOnlyList<CondicionPrediccion> Condiciones { get; set; } = Array.Empty<CondicionPrediccion>();
    public IReadOnlyList<RiesgoFranja> RiesgoPorFranja { get; set; } = Array.Empty<RiesgoFranja>();

    public string NivelEtiqueta => Nivel switch
    {
        NivelRiesgo.Bajo => "Bajo",
        NivelRiesgo.Medio => "Medio",
        NivelRiesgo.Alto => "Alto",
        _ => "Evidencia insuficiente"
    };

    public static NivelRiesgo Clasificar(int numerador, int denominador)
    {
        if (denominador < MinimoEvidenciaValida)
            return NivelRiesgo.EvidenciaInsuficiente;

        var porcentaje = (decimal)numerador * 100m / denominador;
        return porcentaje >= UmbralAlto
            ? NivelRiesgo.Alto
            : porcentaje >= UmbralMedio
                ? NivelRiesgo.Medio
                : NivelRiesgo.Bajo;
    }
}