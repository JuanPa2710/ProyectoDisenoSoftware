using System.Globalization;
using MongoDB.Bson;
using MongoDB.Driver;
using SIVCR.Web.Models;

namespace SIVCR.Web.Services;

public sealed class PrediccionRiesgoServicio : IPrediccionRiesgoServicio
{
    private readonly IMongoCollection<BsonDocument> _coleccion;

    // Rutas en MongoDB (colección Incidencias)
    private const string CampoProvincia = "ubicacion.provincia";
    private const string CampoRuta = "ubicacion.ruta";
    private const string CampoKilometro = "ubicacion.kilometro";
    private const string CampoClima = "condiciones.clima";
    private const string CampoFranja = "franja_horaria";
    private const string CampoCalzada = "condiciones.estado_calzada";
    private const string CampoAnio = "tiempo.anio";
    private const string CampoMes = "tiempo.mes";
    private const string CampoSeveridad = "clase_accidente";

    private static readonly HashSet<string> ValoresInvalidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "", "desconocido", "ignorado", "sin dato", "sin informacion",
        "sin información", "no especificado", "n/a", "null", "todos", "todas"
    };

    public PrediccionRiesgoServicio(IMongoDatabase database, IConfiguration configuration)
    {
        var nombreColeccion = configuration["MongoDB:ColeccionIncidencias"]
            ?? configuration["MongoDB:ColeccionSiniestros"]
            ?? "Incidencias";

        _coleccion = database.GetCollection<BsonDocument>(nombreColeccion);
    }

    public async Task<CatalogosRiesgo> ObtenerCatalogosAsync(CancellationToken ct = default)
    {
        var provincias = await ObtenerDistintosTextoAsync(CampoProvincia, FilterDefinition<BsonDocument>.Empty, ct);
        var climas = await ObtenerDistintosTextoAsync(CampoClima, FilterDefinition<BsonDocument>.Empty, ct);
        var franjas = await ObtenerDistintosTextoAsync(CampoFranja, FilterDefinition<BsonDocument>.Empty, ct);
        var calzadas = await ObtenerDistintosTextoAsync(CampoCalzada, FilterDefinition<BsonDocument>.Empty, ct);

        var aniosCursor = await _coleccion.DistinctAsync<BsonValue>(
            CampoAnio, FilterDefinition<BsonDocument>.Empty, cancellationToken: ct);

        var anioActual = DateTime.Now.Year;
        var anios = (await aniosCursor.ToListAsync(ct))
            .Select(ExtraerEntero)
            .Where(a => a.HasValue)
            .Select(a => a!.Value)
            .Append(anioActual)
            .Distinct()
            .OrderBy(a => a)
            .ToList();

        return new CatalogosRiesgo(provincias, climas, franjas, calzadas, anios);
    }

    public async Task<IReadOnlyList<RutaOpcion>> ObtenerRutasAsync(string provincia, CancellationToken ct = default)
    {
        var filtro = string.IsNullOrWhiteSpace(provincia)
            ? FilterDefinition<BsonDocument>.Empty
            : Builders<BsonDocument>.Filter.Eq(CampoProvincia, provincia);

        var rutas = await ObtenerDistintosTextoAsync(CampoRuta, filtro, ct);
        return rutas
            .Select(r => new RutaOpcion(r, r.StartsWith("Ruta", StringComparison.OrdinalIgnoreCase) ? r : $"Ruta {r}"))
            .ToList();
    }

    public async Task<IReadOnlyList<double>> ObtenerKilometrosAsync(
        string? provincia,
        string ruta,
        CancellationToken ct = default)
    {
        var b = Builders<BsonDocument>.Filter;
        var partes = new List<FilterDefinition<BsonDocument>>
        {
            b.Eq(CampoRuta, ruta.Trim())
        };

        if (!string.IsNullOrWhiteSpace(provincia))
            partes.Add(b.Eq(CampoProvincia, provincia.Trim()));

        var cursor = await _coleccion.DistinctAsync<BsonValue>(
            CampoKilometro, b.And(partes), cancellationToken: ct);

        return (await cursor.ToListAsync(ct))
            .Select(ExtraerDouble)
            .Where(k => k.HasValue && k.Value >= 0 && k.Value <= 500) // ajusta el tope si tienes rutas más largas
            .Select(k => Math.Floor(k!.Value))
            .Distinct()
            .OrderBy(k => k)
            .ToList();
    }

    public async Task<PrediccionRiesgoViewModel> EstimarAsync(PrediccionFiltros filtros, CancellationToken ct = default)
    {
        var mesDesde = filtros.MesDesde ?? 1;
        var mesHasta = filtros.MesHasta ?? 12;

        var filtroPrincipal = ConstruirFiltro(
            filtros.Provincia,
            filtros.Ruta,
            filtros.KmDesde,
            filtros.KmHasta,
            filtros.Clima,
            filtros.FranjaHoraria,
            filtros.EstadoCalzada,
            filtros.AnioDesde,
            mesDesde,
            filtros.AnioHasta,
            mesHasta);

        var (numerador, denominador) = await ContarSeveridadesAsync(filtroPrincipal, ct);
        var nivel = PrediccionRiesgoViewModel.Clasificar(numerador, denominador);
        var periodoTexto = FormatearPeriodo(filtros);

        decimal? porcentaje = denominador > 0
            ? Math.Round((decimal)numerador * 100m / denominador, 2, MidpointRounding.AwayFromZero)
            : null;

        var porcentajeTexto = porcentaje.HasValue
            ? porcentaje.Value.ToString("0.##", CultureInfo.InvariantCulture) + "%"
            : "N/A";

        var formulaTexto = denominador > 0
            ? $"{numerador} ÷ {denominador} = {porcentajeTexto}"
            : "0 ÷ 0 (sin registros con severidad válida)";

        var explicacion = nivel == NivelRiesgo.EvidenciaInsuficiente
            ? $"Evidencia insuficiente: se encontraron {denominador} siniestros con severidad válida " +
              $"(mínimo requerido: {PrediccionRiesgoViewModel.MinimoEvidenciaValida}; {numerador} de alta severidad) " +
              $"para los filtros seleccionados en el período {periodoTexto}."
            : $"Nivel {EtiquetaNivel(nivel)}: {numerador} de {denominador} siniestros ({porcentajeTexto}) " +
              $"fueron registrados de alta severidad.";

        // Comparativa por franja horaria manteniendo ubicación, clima, calzada y período
        var franjas = await ObtenerDistintosTextoAsync(CampoFranja, FilterDefinition<BsonDocument>.Empty, ct);
        var comparativa = new List<RiesgoFranja>();

        foreach (var franja in franjas)
        {
            var filtroFranja = ConstruirFiltro(
                filtros.Provincia,
                filtros.Ruta,
                filtros.KmDesde,
                filtros.KmHasta,
                filtros.Clima,
                franja,
                filtros.EstadoCalzada,
                filtros.AnioDesde,
                mesDesde,
                filtros.AnioHasta,
                mesHasta);

            var (numF, denF) = await ContarSeveridadesAsync(filtroFranja, ct);
            var nivelF = PrediccionRiesgoViewModel.Clasificar(numF, denF);
            decimal? pctF = denF >= PrediccionRiesgoViewModel.MinimoEvidenciaValida
                ? Math.Round((decimal)numF * 100m / denF, 2, MidpointRounding.AwayFromZero)
                : null;

            comparativa.Add(new RiesgoFranja(franja, pctF, numF, denF, nivelF));
        }

        var tramoTexto = FormatearTramo(filtros);

        return new PrediccionRiesgoViewModel
        {
            Filtros = filtros,
            Estado = nivel == NivelRiesgo.EvidenciaInsuficiente
                ? EstadoPrediccion.EvidenciaInsuficiente
                : EstadoPrediccion.Resultado,
            Nivel = nivel,
            Numerador = numerador,
            Denominador = denominador,
            Porcentaje = nivel == NivelRiesgo.EvidenciaInsuficiente ? null : porcentaje,
            PeriodoTexto = periodoTexto,
            FormulaTexto = formulaTexto,
            Explicacion = explicacion,
            Condiciones = new[]
            {
                new CondicionPrediccion("Ubicación / Tramo", tramoTexto, "Provincia, ruta y kilómetros"),
                new CondicionPrediccion("Clima", filtros.Clima ?? "Todos", "Condición atmosférica"),
                new CondicionPrediccion("Franja horaria", filtros.FranjaHoraria ?? "Todas", "Horario del siniestro"),
                new CondicionPrediccion("Estado de la calzada", filtros.EstadoCalzada ?? "Todos", "Superficie vial"),
                new CondicionPrediccion("Período", periodoTexto, "Rango histórico consultado")
            },
            RiesgoPorFranja = comparativa
        };
    }

    private async Task<(int Numerador, int Denominador)> ContarSeveridadesAsync(
        FilterDefinition<BsonDocument> filtro,
        CancellationToken ct)
    {
        var proyeccion = Builders<BsonDocument>.Projection.Include(CampoSeveridad);
        var docs = await _coleccion.Find(filtro).Project(proyeccion).ToListAsync(ct);

        int denominador = 0;
        int numerador = 0;

        foreach (var doc in docs)
        {
            if (!doc.TryGetValue(CampoSeveridad, out var val) || val.IsBsonNull)
                continue;

            var texto = val.ToString()?.Trim() ?? string.Empty;
            if (ValoresInvalidos.Contains(texto))
                continue;

            denominador++;
            if (EsAltaSeveridad(texto))
                numerador++;
        }

        return (numerador, denominador);
    }

    private static bool EsAltaSeveridad(string severidad) =>
        severidad.Contains("muert", StringComparison.OrdinalIgnoreCase)
        || severidad.Contains("fallec", StringComparison.OrdinalIgnoreCase)
        || severidad.Contains("grave", StringComparison.OrdinalIgnoreCase)
        || severidad.Contains("fatal", StringComparison.OrdinalIgnoreCase)
        || severidad.Equals("alta", StringComparison.OrdinalIgnoreCase);

    private static FilterDefinition<BsonDocument> ConstruirFiltro(
        string? provincia,
        string? ruta,
        double? kmDesde,
        double? kmHasta,
        string? clima,
        string? franja,
        string? calzada,
        int? anioDesde,
        int mesDesde,
        int? anioHasta,
        int mesHasta)
    {
        var b = Builders<BsonDocument>.Filter;
        var partes = new List<FilterDefinition<BsonDocument>>();

        if (!string.IsNullOrWhiteSpace(provincia))
            partes.Add(b.Eq(CampoProvincia, provincia));

        if (!string.IsNullOrWhiteSpace(ruta))
            partes.Add(b.Eq(CampoRuta, ruta));

        if (kmDesde.HasValue)
            partes.Add(b.Gte(CampoKilometro, kmDesde.Value));

        if (kmHasta.HasValue)
            partes.Add(b.Lte(CampoKilometro, kmHasta.Value));

        if (!string.IsNullOrWhiteSpace(clima))
            partes.Add(b.Eq(CampoClima, clima));

        if (!string.IsNullOrWhiteSpace(franja))
            partes.Add(b.Eq(CampoFranja, franja));

        if (!string.IsNullOrWhiteSpace(calzada))
            partes.Add(b.Eq(CampoCalzada, calzada));

        if (anioDesde.HasValue && anioHasta.HasValue)
        {
            if (anioDesde.Value == anioHasta.Value)
            {
                partes.Add(b.And(
                    b.Eq(CampoAnio, anioDesde.Value),
                    b.Gte(CampoMes, mesDesde),
                    b.Lte(CampoMes, mesHasta)));
            }
            else
            {
                partes.Add(b.Or(
                    b.And(b.Eq(CampoAnio, anioDesde.Value), b.Gte(CampoMes, mesDesde)),
                    b.And(b.Gt(CampoAnio, anioDesde.Value), b.Lt(CampoAnio, anioHasta.Value)),
                    b.And(b.Eq(CampoAnio, anioHasta.Value), b.Lte(CampoMes, mesHasta))));
            }
        }
        else if (anioDesde.HasValue)
        {
            partes.Add(b.Or(
                b.Gt(CampoAnio, anioDesde.Value),
                b.And(b.Eq(CampoAnio, anioDesde.Value), b.Gte(CampoMes, mesDesde))));
        }
        else if (anioHasta.HasValue)
        {
            partes.Add(b.Or(
                b.Lt(CampoAnio, anioHasta.Value),
                b.And(b.Eq(CampoAnio, anioHasta.Value), b.Lte(CampoMes, mesHasta))));
        }

        return partes.Count > 0 ? b.And(partes) : b.Empty;
    }

    private async Task<IReadOnlyList<string>> ObtenerDistintosTextoAsync(
        string campo,
        FilterDefinition<BsonDocument> filtro,
        CancellationToken ct)
    {
        var cursor = await _coleccion.DistinctAsync<BsonValue>(campo, filtro, cancellationToken: ct);

        return (await cursor.ToListAsync(ct))
            .Where(v => !v.IsBsonNull)
            .Select(v => v.ToString()?.Trim() ?? string.Empty)
            .Where(s => !ValoresInvalidos.Contains(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static int? ExtraerEntero(BsonValue val)
    {
        if (val.IsInt32) return val.AsInt32;
        if (val.IsInt64) return (int)val.AsInt64;
        if (val.IsString && int.TryParse(val.AsString, out var parsed)) return parsed;
        return null;
    }

    private static double? ExtraerDouble(BsonValue val)
    {
        if (val.IsDouble) return val.AsDouble;
        if (val.IsInt32) return val.AsInt32;
        if (val.IsInt64) return val.AsInt64;
        if (val.IsDecimal128) return (double)val.AsDecimal128;
        if (val.IsString && double.TryParse(val.AsString, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
            return parsed;
        return null;
    }

    private static string FormatearPeriodo(PrediccionFiltros f)
    {
        var mIni = (f.MesDesde ?? 1).ToString("00");
        var mFin = (f.MesHasta ?? 12).ToString("00");
        return $"{mIni}/{f.AnioDesde} – {mFin}/{f.AnioHasta}";
    }

    private static string FormatearTramo(PrediccionFiltros f)
    {
        var partes = new List<string>();
        if (!string.IsNullOrWhiteSpace(f.Provincia)) partes.Add(f.Provincia);
        if (!string.IsNullOrWhiteSpace(f.Ruta)) partes.Add($"Ruta {f.Ruta}");
        if (f.KmDesde.HasValue || f.KmHasta.HasValue)
            partes.Add($"km {f.KmDesde?.ToString("0.##") ?? "0"}–{f.KmHasta?.ToString("0.##") ?? "fin"}");

        return partes.Count > 0 ? string.Join(" · ", partes) : "Todo el país";
    }

    private static string EtiquetaNivel(NivelRiesgo nivel) => nivel switch
    {
        NivelRiesgo.Bajo => "Bajo",
        NivelRiesgo.Medio => "Medio",
        NivelRiesgo.Alto => "Alto",
        _ => "Evidencia insuficiente"
    };
}