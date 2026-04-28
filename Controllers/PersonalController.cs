using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using System.Data;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RegistroServiciosApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PersonalController : ControllerBase
    {
        private readonly string? _connectionString;

        public PersonalController(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection") ?? "";
        }

        // GET api/personal — listar todo
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var lista = new List<object>();
            try
            {
                using var cn = new SqlConnection(_connectionString);
                await cn.OpenAsync();
                using var cmd = new SqlCommand(
                    @"SELECT p.Idperson, p.Dni, p.Apellidos, p.Nombres, p.Telefono, p.Correo, p.TelegramChatId,
                             e.Nombremp AS Empresa, p.Idempr
                      FROM Personal p
                      LEFT JOIN Empresas e ON e.Idempr = p.Idempr
                      ORDER BY p.Idperson", cn);
                using var dr = await cmd.ExecuteReaderAsync();
                while (await dr.ReadAsync())
                {
                    lista.Add(new {
                        idperson  = dr["Idperson"],
                        dni       = dr["Dni"]?.ToString() ?? "",
                        apellidos = dr["Apellidos"]?.ToString() ?? "",
                        nombres   = dr["Nombres"]?.ToString() ?? "",
                        telefono  = dr["Telefono"]?.ToString() ?? "",
                        correo    = dr["Correo"]?.ToString() ?? "",
                        telegramChatId = dr["TelegramChatId"]?.ToString() ?? "",
                        empresa   = dr["Empresa"]?.ToString() ?? "",
                        idempr    = dr["Idempr"]
                    });
                }
                return Ok(lista);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al listar", details = ex.Message });
            }
        }

        // GET api/personal/dni/{dni}
        [HttpGet("dni/{dni}")]
        public async Task<IActionResult> GetByDni(string dni)
        {
            try
            {
                using var cn = new SqlConnection(_connectionString);
                await cn.OpenAsync();
                using var cmd = new SqlCommand(
                    "SELECT Idperson, Apellidos, Nombres FROM Personal WHERE Dni = @dni", cn);
                cmd.Parameters.AddWithValue("@dni", dni);
                using var dr = await cmd.ExecuteReaderAsync();
                if (await dr.ReadAsync())
                    return Ok(new {
                        Idperson  = dr["Idperson"],
                        Apellidos = dr["Apellidos"]?.ToString() ?? "",
                        Nombres   = dr["Nombres"]?.ToString() ?? ""
                    });
                return NotFound(new { message = "Persona no encontrada" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error en el servidor", details = ex.Message });
            }
        }

        // POST api/personal — crear
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] PersonalDto data)
        {
            try
            {
                using var cn = new SqlConnection(_connectionString);
                await cn.OpenAsync();
                using var cmd = new SqlCommand(
                    @"INSERT INTO Personal (Idempr, Dni, Apellidos, Nombres, Telefono, Correo, TelegramChatId)
                      VALUES (@Idempr, @Dni, @Apellidos, @Nombres, @Telefono, @Correo, @TelegramChatId)", cn);
                cmd.Parameters.AddWithValue("@Idempr",    data.Idempr > 0 ? (object)data.Idempr : DBNull.Value);
                cmd.Parameters.AddWithValue("@Dni",       data.Dni);
                cmd.Parameters.AddWithValue("@Apellidos", data.Apellidos);
                cmd.Parameters.AddWithValue("@Nombres",   data.Nombres);
                cmd.Parameters.AddWithValue("@Telefono",  string.IsNullOrEmpty(data.Telefono) ? (object)DBNull.Value : data.Telefono);
                cmd.Parameters.AddWithValue("@Correo",    string.IsNullOrEmpty(data.Correo)   ? (object)DBNull.Value : data.Correo);
                cmd.Parameters.AddWithValue("@TelegramChatId", string.IsNullOrEmpty(data.TelegramChatId) ? (object)DBNull.Value : data.TelegramChatId);
                await cmd.ExecuteNonQueryAsync();
                return Ok(new { resultado = 1 });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al crear", details = ex.Message });
            }
        }

        // PUT api/personal/{id} — editar
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] PersonalDto data)
        {
            try
            {
                using var cn = new SqlConnection(_connectionString);
                await cn.OpenAsync();
                using var cmd = new SqlCommand(
                    @"UPDATE Personal SET Dni=@Dni, Apellidos=@Apellidos, Nombres=@Nombres,
                      Telefono=@Telefono, Correo=@Correo, TelegramChatId=@TelegramChatId, Idempr=@Idempr
                      WHERE Idperson=@Id", cn);
                cmd.Parameters.AddWithValue("@Id",        id);
                cmd.Parameters.AddWithValue("@Idempr",    data.Idempr > 0 ? (object)data.Idempr : DBNull.Value);
                cmd.Parameters.AddWithValue("@Dni",       data.Dni);
                cmd.Parameters.AddWithValue("@Apellidos", data.Apellidos);
                cmd.Parameters.AddWithValue("@Nombres",   data.Nombres);
                cmd.Parameters.AddWithValue("@Telefono",  string.IsNullOrEmpty(data.Telefono) ? (object)DBNull.Value : data.Telefono);
                cmd.Parameters.AddWithValue("@Correo",    string.IsNullOrEmpty(data.Correo)   ? (object)DBNull.Value : data.Correo);
                cmd.Parameters.AddWithValue("@TelegramChatId", string.IsNullOrEmpty(data.TelegramChatId) ? (object)DBNull.Value : data.TelegramChatId);
                await cmd.ExecuteNonQueryAsync();
                return Ok(new { resultado = 1 });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al editar", details = ex.Message });
            }
        }

        // DELETE api/personal/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                using var cn = new SqlConnection(_connectionString);
                await cn.OpenAsync();
                using var cmd = new SqlCommand("DELETE FROM Personal WHERE Idperson=@Id", cn);
                cmd.Parameters.AddWithValue("@Id", id);
                await cmd.ExecuteNonQueryAsync();
                return Ok(new { resultado = 1 });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al eliminar", details = ex.Message });
            }
        }
    }

    public class PersonalDto
    {
        public string Dni       { get; set; } = string.Empty;
        public string Apellidos { get; set; } = string.Empty;
        public string Nombres   { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Correo   { get; set; }
        public string? TelegramChatId { get; set; }
        public int    Idempr    { get; set; }
    }
}