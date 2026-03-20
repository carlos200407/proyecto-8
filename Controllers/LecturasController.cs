using Microsoft.AspNetCore.Mvc;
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

    [HttpGet("lecturas")]
    public async Task<IActionResult> GetLecturas(DateTime fecha)
    {
        var lista = new List<object>();

        using (SqlConnection cn = new SqlConnection(_config.GetConnectionString("cn")))
        {
            await cn.OpenAsync();

            // 🔴 SEMI AUTOMÁTICO (aquí está la clave)
            SqlCommand cmdProc = new SqlCommand("usp_ETL_ProcesarTrasRelo", cn);
            cmdProc.CommandType = CommandType.StoredProcedure;
            await cmdProc.ExecuteNonQueryAsync();

            // 🟢 CONSULTA
            SqlCommand cmd = new SqlCommand("usp_GET_LecturasPorFecha", cn);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Fecha", fecha);

            SqlDataReader dr = await cmd.ExecuteReaderAsync();

            while (await dr.ReadAsync())
            {
                lista.Add(new
                {
                    fechahrreg = dr["Fechahrreg"],
                    dni = dr["Dni"],
                    apellidos = dr["Apellidos"],
                    nombres = dr["Nombres"],
                    empresa = dr["Empresa"],
                    adicion = dr["Adicion"],
                    idlect = dr["Idlect"]
                });
            }
        }

        return Ok(lista);
    }

    [HttpPost("adicion")]
    public async Task<IActionResult> UpdateAdicion([FromBody] dynamic data)
    {
        using (SqlConnection cn = new SqlConnection(_config.GetConnectionString("cn")))
        {
            await cn.OpenAsync();

            SqlCommand cmd = new SqlCommand("usp_UPD_AdicionLectura", cn);
            cmd.CommandType = CommandType.StoredProcedure;

            cmd.Parameters.AddWithValue("@Idlect", (int)data.idlect);
            cmd.Parameters.AddWithValue("@Adicion", (int)data.adicion);

            await cmd.ExecuteNonQueryAsync();
        }

        return Ok();
    }
}