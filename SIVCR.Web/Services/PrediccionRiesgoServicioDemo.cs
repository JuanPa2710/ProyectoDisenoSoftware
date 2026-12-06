using SIVCR.Web.Models;

namespace SIVCR.Web.Services;

/// <summary>
/// IMPLEMENTACIÓN DE DEMOSTRACIÓN para ver los tres estados de CU-04 sin el modelo real.
/// Reemplácela por la implementación que consulte el modelo, IMN y MOPT.
///  - Ruta 245            → Fuera de cobertura
///  - Franja "Madrugada"  → Datos insuficientes (calzada MOPT sin lectura vigente)
///  - Cualquier otro caso → Resultado
/// </summary>
public class PrediccionRiesgoServicioDemo : IPrediccionRiesgoServicio
{
    private static readonly Dictionary<string, RutaOpcion[]> RutasPorProvincia = new()
    {
        ["Limón"] = new[] { new RutaOpcion("32", "Ruta 32 · Braulio Carrillo") },
        ["Puntarenas"] = new[] { new RutaOpcion("245", "Ruta 245 · Península de Osa") },
        ["San José"] = new[] { new RutaOpcion("2", "Ruta 2 · Interamericana Sur"), new RutaOpcion("32", "Ruta 32 · Braulio Carrillo") },
        ["Alajuela"] = new[] { new RutaOpcion("1", "Ruta 1 · Interamericana Norte") },
        ["Cartago"] = new[] { new RutaOpcion("10", "Ruta 10 · Cartago–Turrialba") },
        ["Heredia"] = new[] { new RutaOpcion("32", "Ruta 32 · Braulio Carrillo") },
        ["Guanacaste"] = new[] { new RutaOpcion("1", "Ruta 1 · Interamericana Norte") }
    };

    public IReadOnlyList<string> ObtenerProvincias() => RutasPorProvincia.Keys.Order().ToList();

    public IReadOnlyList<RutaOpcion> ObtenerRutas(string provincia) =>
        RutasPorProvincia.TryGetValue(provincia, out var r) ? r : Array.Empty<RutaOpcion>();

    public IReadOnlyList<int> ObtenerKilometros(string ruta) =>
        Enumerable.Range(0, 14).Select(i => i * 6).ToList(); // 0, 6, 12 … 78

    public Task<PrediccionRiesgoViewModel> EstimarAsync(PrediccionFiltros f, CancellationToken ct = default)
    {
        var nombreRuta = ObtenerRutas(f.Provincia ?? "").FirstOrDefault(r => r.Codigo == f.Ruta)?.Nombre ?? $"Ruta {f.Ruta}";
        var franja = f.Franja ?? "Noche";
        var rango = PrediccionRiesgoViewModel.RangosFranja.GetValueOrDefault(franja, "");

        var vm = new PrediccionRiesgoViewModel
        {
            Filtros = f,
            NombreRuta = nombreRuta,
            ModeloVersion = null,
            ModeloEntrenado = null
        };

        var clima = new CondicionPrediccion("Clima", "Lluvia moderada", "IMN · estación [ESTACIÓN] · hace 20 min");
        var horaria = new CondicionPrediccion("Franja horaria", $"{franja} ({rango})", "Período seleccionado");

        if (f.Ruta == "245")
        {
            vm.Estado = EstadoPrediccion.FueraDeCobertura;
            vm.Mensaje = $"No es posible generar una estimación para la Ruta {f.Ruta}, km {f.KmDesde}–{f.KmHasta}. " +
                         "El modelo solo cubre tramos con datos históricos suficientes. Cambie la ubicación o el período e intente de nuevo.";
            vm.Condiciones = new[] { clima, horaria, new CondicionPrediccion("Estado de calzada", "Húmeda", "MOPT · actualizado hace 1 h") };
            return Task.FromResult(vm);
        }

        if (franja == "Madrugada")
        {
            vm.Estado = EstadoPrediccion.DatosInsuficientes;
            vm.Mensaje = "Falta el estado de la calzada del tramo: la última lectura del MOPT tiene 9 días y no cumple el criterio de vigencia. " +
                         "No se genera una predicción con información incompleta; la falta de datos no equivale a riesgo cero.";
            vm.Condiciones = new[] { clima, horaria, new CondicionPrediccion("Estado de calzada", "Sin dato vigente", "MOPT · última lectura hace 9 días", SinDato: true) };
            return Task.FromResult(vm);
        }

        vm.Estado = EstadoPrediccion.Resultado;
        vm.RiesgoPorFranja = new[]
        {
            new RiesgoFranja("Madrugada", 41), new RiesgoFranja("Mañana", 28),
            new RiesgoFranja("Tarde", 35), new RiesgoFranja("Noche", 62)
        };
        vm.Probabilidad = vm.RiesgoPorFranja.First(x => x.Franja == franja).Probabilidad;
        vm.Condiciones = new[] { clima, horaria, new CondicionPrediccion("Estado de calzada", "Húmeda", "MOPT · actualizado hace 1 h") };
        return Task.FromResult(vm);
    }
}
