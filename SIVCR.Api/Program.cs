using SIVCR.Api.Services;
var builder = WebApplication.CreateBuilder(args);
builder.Services.Configure<CargaDatosOptions>(
    builder.Configuration.GetSection("CargaDatos")
);
// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddScoped<CargaDatosService>();

builder.Services.AddOpenApi();
builder.Services.AddHttpClient("SesionWeb", client =>
{
    var direccion = builder.Configuration["SesionWeb:BaseUrl"]
        ?? "http://127.0.0.1:5002/";

    client.BaseAddress = new Uri(direccion);
    client.Timeout = TimeSpan.FromSeconds(5);
})
.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    UseCookies = false,
    AllowAutoRedirect = false
});
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment()) {
    app.MapOpenApi();
}

//app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
