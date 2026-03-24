using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Data;
using System.Data.SqlClient;

[Route("api/[controller]")]
[ApiController]
public class LecturasController : ControllerBase
{
    private readonly IConfiguration _config;

    public LecturasController(IConfiguration config)
    {
        _config = config;
    }

    // GET api/lecturas?fecha=2026-03-21
    [HttpGet]
    public async Task<IActionResult> GetLecturas([FromQuery] DateTime fecha)
    {
        var lista = new List<object>();

        using (SqlConnection cn = new SqlConnection(_config.GetConnectionString("SqlServer")))
        {
            await cn.OpenAsync();

            // Procesar registros pendientes antes de consultar
            SqlCommand cmdProc = new SqlCommand("usp_ETL_ProcesarTrasRelo", cn);
            cmdProc.CommandType = CommandType.StoredProcedure;
            await cmdProc.ExecuteNonQueryAsync();

            // Consultar lecturas por fecha
            SqlCommand cmd = new SqlCommand("usp_GET_LecturasPorFecha", cn);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Fecha", fecha.Date);

            SqlDataReader dr = await cmd.ExecuteReaderAsync();
            while (await dr.ReadAsync())
            {
                lista.Add(new
                {
                    idlect     = dr["Idlect"],
                    fechahrreg = dr["Fechahrreg"],
                    dni        = dr["Dni"],
                    apellidos  = dr["Apellidos"],
                    nombres    = dr["Nombres"],
                    empresa    = dr["Empresa"],
                    adicion    = dr["Adicion"]
                });
            }
        }

        return Ok(lista);
    }

    // PUT api/lecturas/adicion
    [HttpPut("adicion")]
    public async Task<IActionResult> UpdateAdicion([FromBody] AdicionDto data)
    {
        using (SqlConnection cn = new SqlConnection(_config.GetConnectionString("SqlServer")))
        {
            await cn.OpenAsync();
            SqlCommand cmd = new SqlCommand("usp_UPD_AdicionLectura", cn);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Idlect",  data.Idlect);
            cmd.Parameters.AddWithValue("@Adicion", data.Adicion);
            await cmd.ExecuteNonQueryAsync();
        }

        return Ok(new { resultado = 1 });
    }
}

public class AdicionDto
{
    public int Idlect  { get; set; }
    public int Adicion { get; set; }
}