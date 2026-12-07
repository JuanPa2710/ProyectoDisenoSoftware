using MongoDB.Bson;
using MongoDB.Driver;
using SIVCR.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

var cargarDatos = builder.Configuration.GetValue<bool>(
    "Explorador:CargarDatos"
);


// coneccion a Mongo
// crea el cliente
if (cargarDatos) {
    var mongoConfiguration = builder.Configuration.GetSection("MongoDB");
    var mongoPassword = Environment.GetEnvironmentVariable(
        "SIVCR_MONGO_PASSWORD"
    );

    var modoConexion = Environment.GetEnvironmentVariable(
        "SIVCR_MONGO_MODE"
    ) ?? mongoConfiguration["ModoConexion"] ?? "TUNNEL";
    modoConexion = modoConexion.Trim().ToUpperInvariant();

    var hostMongoDB = modoConexion switch {
        "VM" => mongoConfiguration["HostVM"],
        "TUNNEL" => mongoConfiguration["HostTunnel"],
        _ => throw new InvalidOperationException(
            "SIVCR_MONGO_MODE debe ser VM o TUNNEL."
        )
    };
    var puertoMongoDB = modoConexion switch {
        "VM" => mongoConfiguration.GetValue<int>("PortVM"),
        "TUNNEL" => mongoConfiguration.GetValue<int>("PortTunnel"),
        _ => throw new InvalidOperationException(
            "SIVCR_MONGO_MODE debe ser VM o TUNNEL."
        )
    };

    if (string.IsNullOrWhiteSpace(mongoPassword)) {
        throw new InvalidOperationException(
            "Falta configurar SIVCR_MONGO_PASSWORD."
        );
    }

    var mongoCredentials = MongoCredential.CreateCredential(
        mongoConfiguration["AuthSource"]!,
        mongoConfiguration["Username"]!,
        mongoPassword
    );

    var mongoSettings = new MongoClientSettings {
        Server = new MongoServerAddress(
            hostMongoDB!,
            puertoMongoDB
        ),
        Credential = mongoCredentials,
        ServerSelectionTimeout = TimeSpan.FromSeconds(5)
    };

    builder.Services.AddSingleton(
        new MongoClient(mongoSettings)
    );
}

builder.Services.AddHttpContextAccessor();

builder.Services.AddHttpClient("CargaDatosApi", (servicios, client) =>
{
    var direccion = builder.Configuration["CargaDatosApi:BaseUrl"]
        ?? throw new InvalidOperationException(
            "Falta configurar la dirección de la API de cargas.");

    client.BaseAddress = new Uri(direccion);
    client.Timeout = TimeSpan.FromMinutes(11);

    var contexto = servicios.GetRequiredService<IHttpContextAccessor>().HttpContext;

    if (contexto is not null &&
        contexto.Request.Cookies.TryGetValue("SIVCR.Auth", out var ticket))
    {
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ticket);
    }
})
.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    UseCookies = false,
    AllowAutoRedirect = false
});

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<UsuariosService>();
builder.Services.AddScoped<AutorizacionUsuarios>();
builder.Services.AddScoped<UsuariosFacade>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opciones =>
    {
        opciones.Cookie.Name = "SIVCR.Auth";
        opciones.Cookie.HttpOnly = true;

        opciones.LoginPath = "/Cuenta/Login";
        opciones.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;

        opciones.Events.OnRedirectToAccessDenied = contexto =>
        {
            contexto.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };

        opciones.Events.OnValidatePrincipal = async contexto =>
        {
            var autorizacion = contexto.HttpContext.RequestServices
                .GetRequiredService<AutorizacionUsuarios>();

            var cuenta = contexto.Principal is null
                ? null
                : await autorizacion.ObtenerCuentaVigenteAsync(
                    contexto.Principal,
                    contexto.HttpContext.RequestAborted);

            if (cuenta is null)
            {
                contexto.RejectPrincipal();
                await contexto.HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });
builder.Services.AddAuthorization(opciones =>
{
    opciones.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddScoped<SIVCR.Web.Services.ConsultaHotspots>();

// Conserva los filtros del dashboard al cambiar de pantalla.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(opciones =>
{
    opciones.IdleTimeout = TimeSpan.FromHours(2);
    opciones.Cookie.HttpOnly = true;
    opciones.Cookie.IsEssential = true;
});

builder.Services.AddScoped<IPrediccionRiesgoServicio>(sp =>
{
    var mongoClient = sp.GetRequiredService<MongoClient>();
    var config = sp.GetRequiredService<IConfiguration>();
    var dbName = config["MongoDB:DatabaseName"] ?? config["MongoDB:Database"] ?? "sivcr";
    var database = mongoClient.GetDatabase(dbName);
    return new PrediccionRiesgoServicio(database, config);
});

var app = builder.Build();

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders =
        Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto
});

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment()) {
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

//app.UseHttpsRedirection();
app.UseRouting();
app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();