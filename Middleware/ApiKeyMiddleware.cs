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
            // 🔥 RUTAS PÚBLICAS (SIN API KEY)
            if (context.Request.Path.StartsWithSegments("/api/certificados") ||
                context.Request.Path.StartsWithSegments("/api/personal") ||
                context.Request.Path.StartsWithSegments("/api/config"))
            {
                await _next(context);
                return;
            }

            // Aquí iría el resto de tu lógica de validación
            await _next(context);
        }
    }
}