using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System.Threading.Tasks;

namespace RegistroServiciosApi.Middleware
{
    public class ApiKeyMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly string _apiKey;

        public ApiKeyMiddleware(RequestDelegate next, IConfiguration config)
        {
            _next = next;
            _apiKey = config["ApiKey"];
        }

        public async Task Invoke(HttpContext context)
        {
            // 🔓 EXCEPCIÓN: Permitir el registro de usuarios sin API Key
            // Esto permite que el formulario de registro_login.html funcione
            if (context.Request.Path.StartsWithSegments("/api/usuario") && context.Request.Method == "POST")
            {
                await _next(context);
                return;
            }

            // 🔒 PROTEGER EL RESTO DE ENDPOINTS DE LA API
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                if (!context.Request.Headers.TryGetValue("X-API-KEY", out var extractedApiKey))
                {
                    context.Response.StatusCode = 401;
                    await context.Response.WriteAsync("API Key missing");
                    return;
                }

                if (!_apiKey.Equals(extractedApiKey))
                {
                    context.Response.StatusCode = 403;
                    await context.Response.WriteAsync("Invalid API Key");
                    return;
                }
            }

            await _next(context);
        }
    }
}