using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RegistroServiciosApi.Services;
using RegistroServiciosApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirFrontIis", policy =>
    {
        policy.WithOrigins("http://localhost:8081","http://localhost:5005")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddScoped<IRegistroServicioRepository, RegistroServicioRepository>();

var app = builder.Build();

app.UseCors("PermitirFrontIis");

app.UseHttpsRedirection();

//app.UseMiddleware<ApiKeyMiddleware>();

app.UseDefaultFiles();

app.UseStaticFiles();   // 👈 ESTA LINEA ES LA NUEVA

app.UseAuthorization();

app.MapControllers();

app.Run("http://localhost:5005");