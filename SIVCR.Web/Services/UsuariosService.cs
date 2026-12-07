using MongoDB.Bson;
using MongoDB.Driver;
using SIVCR.Web.Models;
using Microsoft.AspNetCore.Identity;

namespace SIVCR.Web.Services;

public sealed class UsuariosService
{
    private readonly IMongoCollection<BsonDocument> _usuarios;
    private static readonly PasswordHasher<string> Hasher = new();

private static readonly string HashDeComparacion =
    Hasher.HashPassword("", Guid.NewGuid().ToString());

    private static readonly ProjectionDefinition<BsonDocument> CamposResumen =
        Builders<BsonDocument>.Projection
            .Include("_id")
            .Include("nombreUsuario")
            .Include("rol")
            .Include("versionSesion");

    public UsuariosService(MongoClient cliente, IConfiguration configuracion)
    {
        var baseDatos = configuracion["MongoDB:Database"]
            ?? throw new InvalidOperationException("Falta MongoDB:Database.");

        _usuarios = cliente.GetDatabase(baseDatos)
            .GetCollection<BsonDocument>("Usuarios");
    }

    public async Task<List<CuentaResumen>> ListarAsync(CancellationToken ct)
    {
        var documentos = await _usuarios
            .Find(Builders<BsonDocument>.Filter.Empty)
            .Sort(Builders<BsonDocument>.Sort.Ascending("nombreUsuarioNormalizado"))
            .Project(CamposResumen)
            .ToListAsync(ct);

        return documentos.Select(LeerResumen).ToList();
    }

    public async Task<CuentaResumen?> BuscarAsync(string? id, CancellationToken ct)
    {
        if (!ObjectId.TryParse(id, out var objectId))
            return null;

        var documento = await _usuarios
            .Find(Builders<BsonDocument>.Filter.Eq("_id", objectId))
            .Project(CamposResumen)
            .FirstOrDefaultAsync(ct);

        return documento is null ? null : LeerResumen(documento);
    }

    public async Task<bool> ActualizarRolAsync(
        CuentaResumen cuenta,
        string nuevoRol,
        CancellationToken ct)
    {
        var filtros = Builders<BsonDocument>.Filter;

        var filtro = filtros.Eq("_id", ObjectId.Parse(cuenta.Id))
                   & filtros.Eq("rol", cuenta.Rol)
                   & filtros.Eq("versionSesion", cuenta.VersionSesion);

        var cambio = Builders<BsonDocument>.Update
            .Set("rol", nuevoRol)
            .Inc("versionSesion", 1);

        var resultado = await _usuarios.UpdateOneAsync(
            filtro, cambio, cancellationToken: ct);

        return resultado.ModifiedCount == 1;
    }

public async Task<bool> RegistrarConsultorAsync(
    string nombreUsuario,
    string clave,
    CancellationToken ct)
{
    var nombre = nombreUsuario.Trim();
    var normalizado = nombre.ToUpperInvariant();

    var documento = new BsonDocument
    {
        { "nombreUsuario", nombre },
        { "nombreUsuarioNormalizado", normalizado },
        { "passwordHash", Hasher.HashPassword(nombre, clave) },
        { "rol", RolesUsuario.ConsultorPublico },
        { "versionSesion", 1 }
    };

    try
    {
        await _usuarios.InsertOneAsync(documento, cancellationToken: ct);
        return true;
    }
    catch (MongoWriteException error)
        when (error.WriteError?.Category == ServerErrorCategory.DuplicateKey)
    {
        return false;
    }
}

public async Task<CuentaResumen?> AutenticarAsync(
    string nombreUsuario,
    string clave,
    CancellationToken ct)
{
    var normalizado = nombreUsuario.Trim().ToUpperInvariant();

    var documento = await _usuarios
        .Find(Builders<BsonDocument>.Filter.Eq(
            "nombreUsuarioNormalizado", normalizado))
        .Project(CamposResumen.Include("passwordHash"))
        .FirstOrDefaultAsync(ct);

    var nombreGuardado = documento is null
        ? ""
        : documento["nombreUsuario"].AsString;

    var hash = documento is null
        ? HashDeComparacion
        : documento["passwordHash"].AsString;

    var resultado = Hasher.VerifyHashedPassword(nombreGuardado, hash, clave);

    if (documento is null || resultado == PasswordVerificationResult.Failed)
        return null;

    var cuenta = LeerResumen(documento);

    return RolesUsuario.EsValido(cuenta.Rol) ? cuenta : null;
}

    private static CuentaResumen LeerResumen(BsonDocument documento) => new(
        documento["_id"].AsObjectId.ToString(),
        documento["nombreUsuario"].AsString,
        documento["rol"].AsString,
        documento["versionSesion"].AsInt32
    );
}