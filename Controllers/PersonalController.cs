using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using System.Data;
using System;

namespace RegistroServiciosApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PersonalController : ControllerBase
    {
        // Añadimos el "?" para permitir que sea nulo inicialmente y evitar el warning
        private readonly string? _connectionString;

        public PersonalController(IConfiguration config)
        {
            // Usamos ?? "" para asegurar que siempre tenga un valor aunque falle la lectura
            _connectionString = config.GetConnectionString("DefaultConnection") ?? "";
        }

        [HttpGet("dni/{dni}")]
        public IActionResult GetByDni(string dni)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    
                    // La consulta SQL
                    string query = "SELECT idperson, apellidos, nombres FROM Personal WHERE dni = @dni";
                    
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@dni", dni);

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return Ok(new
                                {
                                    // Aseguramos que los nombres coincidan con los de tu tabla
                                    Idperson = reader["idperson"],
                                    Apellidos = reader["apellidos"]?.ToString() ?? "",
                                    Nombres = reader["nombres"]?.ToString() ?? ""
                                });
                            }
                            else
                            {
                                return NotFound(new { message = "Persona no encontrada" });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error en el servidor", details = ex.Message });
            }
        }
    }
}