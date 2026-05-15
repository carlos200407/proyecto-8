using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RegistroServiciosApi.Services;
using RegistroServiciosApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

// 1. SERVICIOS
builder.Services.AddControllers();

// CORS: Configuración permisiva para desarrollo
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirTodo", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddScoped<IRegistroServicioRepository, RegistroServicioRepository>();
builder.Services.AddSingleton<AuthSessionStore>();

// 🆕 NUEVO: Registrar ConfigurationManager como servicio
builder.Services.AddSingleton<ConfigurationManager>();

var app = builder.Build();

// 2. PIPELINE DE CONFIGURACIÓN (EL ORDEN ES VITAL)

// Habilitar CORS antes que cualquier otro middleware que maneje rutas
app.UseCors("PermitirTodo");

// Si el API corre en HTTP local, a veces esta línea causa problemas de redirección infinita en navegadores
// app.UseHttpsRedirection(); 

// ARCHIVOS ESTÁTICOS: Para que cargue tu index.html o certificado.html si están en wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

// MIDDLEWARE DE API KEY
// Lo dejamos activo, pero asegúrate de que tus controladores tengan rutas públicas 
// o de enviar el header 'X-Api-Key' en tu JS.
app.UseMiddleware<ApiKeyMiddleware>();

app.UseAuthorization();

app.MapControllers();

// Ejecución limpia
app.Run();