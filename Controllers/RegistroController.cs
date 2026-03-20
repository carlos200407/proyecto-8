using Microsoft.AspNetCore.Mvc;
using RegistroServiciosApi.Models;
using RegistroServiciosApi.Services;
using System.Linq; // 👈 IMPORTANTE para .All()

namespace RegistroServiciosApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RegistroController : ControllerBase
{
    private readonly IRegistroServicioRepository _repository;

    public RegistroController(IRegistroServicioRepository repository)
    {
        _repository = repository;
    }

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] RegistroServicioRequest request, CancellationToken cancellationToken)
    {
        // 🔹 VALIDACIÓN BÁSICA
        if (string.IsNullOrWhiteSpace(request.Ruc) ||
            string.IsNullOrWhiteSpace(request.Nombreempr) ||
            string.IsNullOrWhiteSpace(request.Dni) ||
            string.IsNullOrWhiteSpace(request.Nombres) ||
            string.IsNullOrWhiteSpace(request.Apellidos))
        {
            return BadRequest(new { resultado = 0 });
        }

        // 🔍 VALIDACIONES ADICIONALES
        if (request.Dni.Length != 8 || !request.Dni.All(char.IsDigit))
        {
            return BadRequest(new { error = "DNI inválido" });
        }

        if (request.Ruc.Length != 11 || !request.Ruc.All(char.IsDigit))
        {
            return BadRequest(new { error = "RUC inválido" });
        }

        try
        {
            // ✅ FECHAS AUTOMÁTICAS
            request.FechaHrreg = DateTime.Now;
            request.Fechin = DateTime.Now;

            // ✅ NUMERO DE RELOJ AUTOMÁTICO
            request.Numreloj = "R-" + DateTime.Now.Ticks;

            var resultado = await _repository.RegistrarAsync(request, cancellationToken);

            if (resultado == 1)
            {
                return Ok(new { resultado = 1 });
            }

            return StatusCode(StatusCodes.Status500InternalServerError, new { resultado = 0 });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }
}