using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient; // <-- Cambio clave
using System.Data;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RegistroServiciosApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LecturasController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly string? _connectionString;

        public LecturasController(IConfiguration config)
        {
            _config = config;
            // Asegúrate de que el nombre "DefaultConnection" coincida con tu appsettings.json
            _connectionString = _config.GetConnectionString("DefaultConnection") ?? "";
        }

        [HttpGet]
        public async Task<IActionResult> GetLecturas([FromQuery] DateTime fecha)
        {
            var lista = new List<object>();

            try 
            {
                using (SqlConnection cn = new SqlConnection(_connectionString))
                {
                    await cn.OpenAsync();

                    // Procesar registros pendientes
                    using (SqlCommand cmdProc = new SqlCommand("usp_ETL_ProcesarTrasRelo", cn))
                    {
                        cmdProc.CommandType = CommandType.StoredProcedure;
                        await cmdProc.ExecuteNonQueryAsync();
                    }

                    // Consultar lecturas
                    using (SqlCommand cmd = new SqlCommand("usp_GET_LecturasPorFecha", cn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@Fecha", fecha.Date);

                        using (SqlDataReader dr = await cmd.ExecuteReaderAsync())
                        {
                            while (await dr.ReadAsync())
                            {
                                lista.Add(new
                                {
                                    idlect = dr["Idlect"],
                                    fechahrreg = dr["Fechahrreg"],
                                    dni = dr["Dni"],
                                    apellidos = dr["Apellidos"]?.ToString(),
                                    nombres = dr["Nombres"]?.ToString(),
                                    empresa = dr["Empresa"]?.ToString(),
                                    adicion = dr["Adicion"]
                                });
                            }
                        }
                    }
                }
                return Ok(lista);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error en lecturas", details = ex.Message });
            }
        }

        [HttpPut("adicion")]
        public async Task<IActionResult> UpdateAdicion([FromBody] AdicionDto data)
        {
            try 
            {
                using (SqlConnection cn = new SqlConnection(_connectionString))
                {
                    await cn.OpenAsync();
                    using (SqlCommand cmd = new SqlCommand("usp_UPD_AdicionLectura", cn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@Idlect", data.Idlect);
                        cmd.Parameters.AddWithValue("@Adicion", data.Adicion);
                        await cmd.ExecuteNonQueryAsync();
                    }
                }
                return Ok(new { resultado = 1 });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al actualizar", details = ex.Message });
            }
        }
    }

    public class AdicionDto
    {
        public int Idlect { get; set; }
        public int Adicion { get; set; }
    }
}