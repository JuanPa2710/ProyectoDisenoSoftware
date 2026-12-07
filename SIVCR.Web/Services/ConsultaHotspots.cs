using MongoDB.Bson;
using MongoDB.Driver;
using SIVCR.Web.Models;

namespace SIVCR.Web.Services;

public sealed class ConsultaHotspots {
    private static readonly ProjectionDefinition<BsonDocument> Proyeccion =
        Builders<BsonDocument>.Projection
            .Include("_id")
            .Include("tiempo.anio")
            .Include("tiempo.mes")
            .Include("tiempo.dia_semana")
            .Include("tiempo.intervalo_hora")
            .Include("ubicacion.provincia")
            .Include("ubicacion.canton")
            .Include("ubicacion.distrito")
            .Include("ubicacion.ruta")
            .Include("ubicacion.kilometro")
            .Include("ubicacion.kilometro_original")
            .Include("clase_accidente")
            .Include("tipo_accidente")
            .Include("franja_horaria")
            .Include("condiciones.clima")
            .Include("condiciones.estado_calzada");

    private readonly MongoClient? _mongoClient;
    private readonly IConfiguration _configuracion;

    public ConsultaHotspots( IConfiguration configuracion,
                             MongoClient? mongoClient = null) {
        _configuracion = configuracion;
        _mongoClient = mongoClient;
    }

    public async Task<IReadOnlyList<SiniestroHotspots>> ConsultarFiltradosAsync(
        FiltroHotspots filtros,
        CancellationToken cancellationToken = default
        ) {

        ArgumentNullException.ThrowIfNull(filtros);
        ValidarFiltros(filtros);

        var filtroMongo = CrearFiltro(filtros);
        return await ConsultarAsync(filtroMongo, cancellationToken);
    }

    public IReadOnlyList<SiniestroHotspotsAgrupado> AgruparPorDistritoYPeriodo(
        IEnumerable<SiniestroHotspots> siniestros
        ) {
        ArgumentNullException.ThrowIfNull(siniestros);

        return siniestros
            .GroupBy(siniestro => new
            {
                siniestro.Anio,
                siniestro.Mes,
                siniestro.Provincia,
                siniestro.Canton,
                siniestro.Distrito
            })
            .Select(grupo => new SiniestroHotspotsAgrupado
            {
                Anio = grupo.Key.Anio,
                Mes = grupo.Key.Mes,
                Provincia = grupo.Key.Provincia,
                Canton = grupo.Key.Canton,
                Distrito = grupo.Key.Distrito,
                Cantidad = grupo
                    .Select(siniestro => siniestro.Id)
                    .Distinct(StringComparer.Ordinal)
                    .Count()
            })
            .OrderBy(grupo => grupo.Anio)
            .ThenBy(grupo => grupo.Mes)
            .ThenBy(grupo => grupo.Provincia, StringComparer.Ordinal)
            .ThenBy(grupo => grupo.Canton, StringComparer.Ordinal)
            .ThenBy(grupo => grupo.Distrito, StringComparer.Ordinal)
            .ToArray();
    }

    public async Task<IReadOnlyList<int>> ObtenerAniosAsync(
        CancellationToken cancellationToken = default)
    {
        if (_mongoClient is null)
            throw new InvalidOperationException("MongoDB no está configurado para esta ejecución.");

        var nombreBase = _configuracion["MongoDB:Database"];
        var nombreColeccion = _configuracion["MongoDB:Collection"];
        if (string.IsNullOrWhiteSpace(nombreBase) || string.IsNullOrWhiteSpace(nombreColeccion))
            throw new InvalidOperationException("Falta configurar la base de datos o colección de siniestros.");

        var valores = await _mongoClient
            .GetDatabase(nombreBase)
            .GetCollection<BsonDocument>(nombreColeccion)
            .DistinctAsync<int>("tiempo.anio", Builders<BsonDocument>.Filter.Empty, cancellationToken: cancellationToken);

        return (await valores.ToListAsync(cancellationToken))
            .OrderByDescending(anio => anio)
            .ToArray();
    }

    private async Task<IReadOnlyList<SiniestroHotspots>> ConsultarAsync(
        FilterDefinition<BsonDocument> filtroMongo,
        CancellationToken cancellationToken
        ) {
            
        if (_mongoClient is null) {
            throw new InvalidOperationException(
                "MongoDB no está configurado para esta ejecución.");
        }

        var nombreBase = _configuracion["MongoDB:Database"];
        var nombreColeccion = _configuracion["MongoDB:Collection"];
        if (
            string.IsNullOrWhiteSpace(nombreBase)
            || string.IsNullOrWhiteSpace(nombreColeccion)
            ) {
            throw new InvalidOperationException(
                "Falta configurar la base de datos o colección de siniestros.");
        }

        var coleccion = _mongoClient
            .GetDatabase(nombreBase)
            .GetCollection<BsonDocument>(nombreColeccion);

        var documentos = await coleccion
            .Find(filtroMongo)
            .Project<BsonDocument>(Proyeccion)
            .ToListAsync(cancellationToken);

        var siniestros = documentos.Select(MapearSiniestro).ToArray();
        return siniestros;
    }

    private static FilterDefinition<BsonDocument> CrearFiltro( FiltroHotspots filtros) {
        var constructor = Builders<BsonDocument>.Filter;
        var condiciones = new List<FilterDefinition<BsonDocument>> {
            constructor.Eq("tiempo.anio", filtros.Anio!.Value)
        };

        if (filtros.Mes.HasValue) {
            condiciones.Add(constructor.Eq("tiempo.mes", filtros.Mes.Value));
        }

        AgregarTexto(
            condiciones,
            constructor,
            "ubicacion.provincia",
            filtros.Provincia
        );
        AgregarTexto(
            condiciones,
            constructor,
            "ubicacion.canton",
            filtros.Canton
        );
        AgregarTexto(
            condiciones,
            constructor,
            "ubicacion.distrito",
            filtros.Distrito
        );
        AgregarTexto(
            condiciones,
            constructor,
            "ubicacion.ruta",
            filtros.Ruta
        );

        return constructor.And(condiciones);
    }

    private static void AgregarTexto(
        ICollection<FilterDefinition<BsonDocument>> condiciones,
        FilterDefinitionBuilder<BsonDocument> constructor,
        string campo,
        string? valor
        ) {

        if (!string.IsNullOrWhiteSpace(valor)) {
            condiciones.Add(constructor.Eq(campo, valor.Trim()));
        }
    }

    private static void ValidarFiltros(FiltroHotspots filtros)
    {
        if (filtros.Estrategia is not ("UmbralFijo" or "Percentil")) {
            throw new ArgumentException(
                "La estrategia debe ser UmbralFijo o Percentil.",
                nameof(filtros));
        }

        if (filtros.Estrategia == "Percentil"
            && filtros.Percentil is < 0 or > 100) {
            throw new ArgumentException(
                "El percentil debe estar entre 0 y 100.",
                nameof(filtros));
        }

        if (!filtros.Anio.HasValue
            || filtros.Anio.Value < 1
            || filtros.Anio.Value > DateTime.UtcNow.Year
            ) {
            throw new ArgumentException(
                "El año es obligatorio y debe ser un año válido no futuro.",
                nameof(filtros));
        }

        if (
            filtros.Mes.HasValue 
            && filtros.Mes.Value is < 1 or > 12
            ) {
            throw new ArgumentException(
                "El mes debe estar entre 1 y 12.",
                nameof(filtros));
        }

        if (
            !string.IsNullOrWhiteSpace(filtros.Canton)
            && string.IsNullOrWhiteSpace(filtros.Provincia)
            ) {
            throw new ArgumentException(
                "Para filtrar por cantón debe indicar también la provincia.",
                nameof(filtros));
        }

        if (
            !string.IsNullOrWhiteSpace(filtros.Distrito)
            && (string.IsNullOrWhiteSpace(filtros.Provincia)
                || string.IsNullOrWhiteSpace(filtros.Canton)
                )
            ) {
            throw new ArgumentException(
                "Para filtrar por distrito debe indicar provincia y cantón.",
                nameof(filtros));
        }

        var filtrosGeograficos = new[] {
            ("provincia", filtros.Provincia),
            ("cantón", filtros.Canton),
            ("distrito", filtros.Distrito),
            ("ruta", filtros.Ruta)
        };

        foreach (var (nombre, valor) in filtrosGeograficos) {
            if (valor?.Length > 120) {
                throw new ArgumentException(
                    $"El filtro de {nombre} no puede superar los 120 caracteres.",
                    nameof(filtros));
            }
        }
    }

    private static SiniestroHotspots MapearSiniestro(BsonDocument documento) {
        var ubicacion = ObtenerDocumento(documento, "ubicacion");
        var tiempo = ObtenerDocumento(documento, "tiempo");
        var condiciones = ObtenerDocumento(documento, "condiciones");

        return new SiniestroHotspots {
            Id = ObtenerValor(documento, "_id")?.ToString() ?? "",
            Anio = ObtenerEntero(tiempo, "anio"),
            Mes = ObtenerEntero(tiempo, "mes"),
            DiaSemana = ObtenerEntero(tiempo, "dia_semana"),
            IntervaloHora = ObtenerTexto(tiempo, "intervalo_hora"),
            Provincia = ObtenerTexto(ubicacion, "provincia"),
            Canton = ObtenerTexto(ubicacion, "canton"),
            Distrito = ObtenerTexto(ubicacion, "distrito"),
            Ruta = ObtenerTexto(ubicacion, "ruta"),
            Kilometro = ObtenerDouble(ubicacion, "kilometro"),
            KilometroOriginal = ObtenerTexto(ubicacion, "kilometro_original"),
            ClaseAccidente = ObtenerTexto(documento, "clase_accidente"),
            TipoAccidente = ObtenerTexto(documento, "tipo_accidente"),
            FranjaHoraria = ObtenerTexto(documento, "franja_horaria"),
            Clima = ObtenerTexto(condiciones, "clima"),
            EstadoCalzada = ObtenerTexto(condiciones, "estado_calzada")
        };
    }

    private static BsonDocument? ObtenerDocumento(BsonDocument? documento, string campo ) {
        if (
            documento is not null
            && documento.TryGetValue(campo, out var valor)
            && valor.IsBsonDocument
            ) {
            return valor.AsBsonDocument;
        }

        return null;
    }

    private static BsonValue? ObtenerValor(BsonDocument? documento, string campo ) {

        if (
            documento is not null
            && documento.TryGetValue(campo, out var valor)
            && !valor.IsBsonNull
            ) {
            return valor;
        }

        return null;
    }

    private static string? ObtenerTexto( BsonDocument? documento, string campo) {
        var valor = ObtenerValor(documento, campo);
        return valor?.IsString == true ? valor.AsString : valor?.ToString();
    }

    private static int? ObtenerEntero( BsonDocument? documento, string campo) {

        var valor = ObtenerValor(documento, campo);

        if (valor is null || !valor.IsNumeric) {
            return null;
        }

        try {
            return valor.ToInt32();
        }
        catch (OverflowException) {
            return null;
        }
    }

    private static double? ObtenerDouble( BsonDocument? documento, string campo) {
        var valor = ObtenerValor(documento, campo);
        if (valor is null || !valor.IsNumeric) {
            return null;
        }

        var numero = valor.ToDouble();
        return double.IsFinite(numero) ? numero : null;
    }
}
