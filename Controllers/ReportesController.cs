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
    public class ReportesController : ControllerBase
    {
        private readonly string? _connectionString;
        public ReportesController(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection") ?? "";
        }

        // GET api/reportes/certificados
        [HttpGet("certificados")]
        public async Task<IActionResult> GetCertificados()
        {
            var lista = new List<object>();
            try
            {
                using var cn = new SqlConnection(_connectionString);
                await cn.OpenAsync();
                using var cmd = new SqlCommand(@"
                    SELECT 
                        c.Idcert,
                        ISNULL(p.Nombres + ' ' + p.Apellidos, 'Sin nombre') AS Persona,
                        c.Nombre,
                        c.Numero,
                        c.FechaEmision,
                        c.FechaVencimiento,
                        c.Observacion
                    FROM Certificados c
                    LEFT JOIN Personal p ON p.Idperson = c.Idperson
                    ORDER BY c.FechaVencimiento ASC", cn);

                using var dr = await cmd.ExecuteReaderAsync();
                while (await dr.ReadAsync())
                {
                    lista.Add(new {
                        idcert           = dr["Idcert"],
                        persona          = dr["Persona"]?.ToString() ?? "",
                        nombre           = dr["Nombre"]?.ToString() ?? "",
                        numero           = dr["Numero"]?.ToString() ?? "",
                        fechaEmision     = dr["FechaEmision"],
                        fechaVencimiento = dr["FechaVencimiento"],
                        observacion      = dr["Observacion"]?.ToString() ?? ""
                    });
                }
                return Ok(lista);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al obtener reporte", details = ex.Message });
            }
        }

        // GET api/reportes/asistencia?fechaInicio=&fechaFin=
        [HttpGet("asistencia")]
        public async Task<IActionResult> GetAsistencia([FromQuery] DateTime? fechaInicio, [FromQuery] DateTime? fechaFin)
        {
            var lista = new List<object>();
            var fIni  = fechaInicio ?? DateTime.Today.AddDays(-30);
            var fFin  = fechaFin   ?? DateTime.Today;

            try
            {
                using var cn = new SqlConnection(_connectionString);
                await cn.OpenAsync();
                using var cmd = new SqlCommand(@"
                    SELECT 
                        t.id,
                        t.DNI,
                        t.Nombres,
                        t.Apellidos,
                        t.Nombreempr AS Empresa,
                        t.fechaHrreg AS FechaHora
                    FROM Tras_relo t
                    WHERE CAST(t.fechaHrreg AS DATE) BETWEEN @FechaInicio AND @FechaFin
                    ORDER BY t.fechaHrreg DESC", cn);

                cmd.Parameters.AddWithValue("@FechaInicio", fIni.Date);
                cmd.Parameters.AddWithValue("@FechaFin",    fFin.Date);

                using var dr = await cmd.ExecuteReaderAsync();
                while (await dr.ReadAsync())
                {
                    lista.Add(new {
                        id        = dr["id"],
                        dni       = dr["DNI"]?.ToString() ?? "",
                        nombres   = dr["Nombres"]?.ToString() ?? "",
                        apellidos = dr["Apellidos"]?.ToString() ?? "",
                        empresa   = dr["Empresa"]?.ToString() ?? "",
                        fechaHora = dr["FechaHora"]
                    });
                }
                return Ok(lista);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al obtener asistencia", details = ex.Message });
            }
        }
    }
}