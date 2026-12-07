using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace SIVCR.Api.Services;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequiereAdministradorCargaAttribute
    : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext contexto)
    {
        var http = contexto.HttpContext;
        var cabecera = http.Request.Headers.Authorization.ToString();

        if (!AuthenticationHeaderValue.TryParse(cabecera, out var credencial) ||
            !string.Equals(credencial.Scheme, "Bearer",
                StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrEmpty(credencial.Parameter))
        {
            contexto.Result = new UnauthorizedResult();
            return;
        }

        var ticket = credencial.Parameter;

        // La cookie de ASP.NET usa un ticket codificado en Base64URL.
        // Solo ese valor puede ocupar el campo SIVCR.Auth de la consulta interna.
        if (ticket.Length > 4096 ||
            ticket.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-' && c != '_'))
        {
            contexto.Result = new UnauthorizedResult();
            return;
        }

        var clientes = http.RequestServices.GetRequiredService<IHttpClientFactory>();
        using var cliente = clientes.CreateClient("SesionWeb");
        using var consulta = new HttpRequestMessage(
            HttpMethod.Get, "interno/sesion/administrador");

        consulta.Headers.Add("Cookie", $"SIVCR.Auth={ticket}");

        try
        {
            using var respuesta = await cliente.SendAsync(
                consulta, HttpCompletionOption.ResponseHeadersRead,
                http.RequestAborted);

            switch (respuesta.StatusCode)
            {
                case HttpStatusCode.NoContent:
                    return;

                case HttpStatusCode.Forbidden:
                    contexto.Result = new StatusCodeResult(403);
                    return;

                case HttpStatusCode.Unauthorized:
                case HttpStatusCode.Found:
                    contexto.Result = new UnauthorizedResult();
                    return;

                default:
                    contexto.Result = new StatusCodeResult(503);
                    return;
            }
        }
        catch (HttpRequestException)
        {
            contexto.Result = new StatusCodeResult(503);
        }
        catch (OperationCanceledException) when (!http.RequestAborted.IsCancellationRequested)
        {
            contexto.Result = new StatusCodeResult(503);
        }
    }
}