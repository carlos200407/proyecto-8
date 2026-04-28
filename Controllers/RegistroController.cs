using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using RegistroServiciosApi.Models;
using RegistroServiciosApi.Services;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace RegistroServiciosApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RegistroController : ControllerBase
{
    private readonly IRegistroServicioRepository _repository;
    private readonly AuthSessionStore _authStore;

    public RegistroController(IRegistroServicioRepository repository, AuthSessionStore authStore)
    {
        _repository = repository;
        _authStore = authStore;
    }

    // POST api/registro — Registrar EMPRESA en Tras_relo
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] RegistroServicioRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Ruc) ||
            string.IsNullOrWhiteSpace(request.Nombreempr) ||
            string.IsNullOrWhiteSpace(request.Dni) ||
            string.IsNullOrWhiteSpace(request.Nombres) ||
            string.IsNullOrWhiteSpace(request.Apellidos))
        {
            return BadRequest(new { error = "Todos los campos de empresa son obligatorios" });
        }

        try
        {
            request.FechaHrreg = DateTime.Now;
            request.Fechin = DateTime.Now;
            request.Estado = 1;

            if (string.IsNullOrEmpty(request.Numreloj))
                request.Numreloj = "R-" + DateTime.Now.ToString("yyyyMMddHHmmss");

            var resultado = await _repository.RegistrarAsync(request, cancellationToken);

            if (resultado == 1)
            {
                // ✅ ETL automático inmediato
                await _repository.EjecutarETLAsync(cancellationToken);
                return Ok(new { resultado = 1 });
            }

            return StatusCode(StatusCodes.Status500InternalServerError, new { resultado = 0 });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    // POST api/registro/usuario — Registrar USUARIO en Usuarioserv
    [HttpPost("usuario")]
    [AllowAnonymous]
    public async Task<IActionResult> PostUsuario([FromBody] RegistroServicioRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Nombres) ||
            string.IsNullOrWhiteSpace(request.User) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { error = "Nombre, Usuario y Password son obligatorios" });
        }

        try
        {
            request.Estado = 1;
            request.Codigo = string.IsNullOrEmpty(request.Codigo) ? "USR-NEW" : request.Codigo;

            var resultado = await _repository.RegistrarUsuarioAsync(request, cancellationToken);

            return resultado switch
            {
                1 => Ok(new { resultado = 1, mensaje = "Usuario registrado correctamente" }),
                -1 => Conflict(new { error = "El usuario ya existe" }),
                _ => StatusCode(500, new { resultado = 0 })
            };
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    // POST api/registro/login — Login contra Usuarioserv
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.User) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { error = "Usuario y Password son obligatorios" });

        try
        {
            var usuario = await _repository.LoginAsync(request.User, request.Password, cancellationToken);

            if (usuario == null)
                return Unauthorized(new { error = "Credenciales incorrectas" });

            var token = $"TOKEN-{usuario.Iduser}-{Guid.NewGuid():N}";
            _authStore.Save(token, usuario.Iduser, usuario.User, usuario.Nivel);

            return Ok(new
            {
                token,
                iduser = usuario.Iduser,
                user = usuario.User,
                nombres = usuario.Nombres,
                nivel = usuario.Nivel
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }
}

// Modelo para el body del login con soporte para nulabilidad
public class LoginRequest
{
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}