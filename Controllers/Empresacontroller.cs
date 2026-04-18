using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RegistroServiciosApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EmpresasController : ControllerBase
    {
        private readonly string? _connectionString;
        public EmpresasController(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection") ?? "";
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var lista = new List<object>();
            try
            {
                using var cn = new SqlConnection(_connectionString);
                await cn.OpenAsync();
                using var cmd = new SqlCommand("SELECT Idempr, Ruc, Nombremp FROM Empresas ORDER BY Nombremp", cn);
                using var dr = await cmd.ExecuteReaderAsync();
                while (await dr.ReadAsync())
                    lista.Add(new {
                        idempr   = dr["Idempr"],
                        ruc      = dr["Ruc"]?.ToString() ?? "",
                        nombremp = dr["Nombremp"]?.ToString() ?? ""
                    });
                return Ok(lista);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al listar empresas", details = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] EmpresaDto data)
        {
            try
            {
                using var cn = new SqlConnection(_connectionString);
                await cn.OpenAsync();
                using var cmd = new SqlCommand("INSERT INTO Empresas (Ruc, Nombremp) VALUES (@Ruc, @Nombremp)", cn);
                cmd.Parameters.AddWithValue("@Ruc",     data.Ruc);
                cmd.Parameters.AddWithValue("@Nombremp", data.Nombremp);
                await cmd.ExecuteNonQueryAsync();
                return Ok(new { resultado = 1 });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al crear", details = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] EmpresaDto data)
        {
            try
            {
                using var cn = new SqlConnection(_connectionString);
                await cn.OpenAsync();
                using var cmd = new SqlCommand("UPDATE Empresas SET Ruc=@Ruc, Nombremp=@Nombremp WHERE Idempr=@Id", cn);
                cmd.Parameters.AddWithValue("@Id",      id);
                cmd.Parameters.AddWithValue("@Ruc",     data.Ruc);
                cmd.Parameters.AddWithValue("@Nombremp", data.Nombremp);
                await cmd.ExecuteNonQueryAsync();
                return Ok(new { resultado = 1 });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al editar", details = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                using var cn = new SqlConnection(_connectionString);
                await cn.OpenAsync();
                using var cmd = new SqlCommand("DELETE FROM Empresas WHERE Idempr=@Id", cn);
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

    public class EmpresaDto
    {
        public string Ruc     { get; set; } = string.Empty;
        public string Nombremp { get; set; } = string.Empty;
    }
}