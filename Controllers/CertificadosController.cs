using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

namespace RegistroServiciosApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CertificadosController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly string _connectionString;

        public CertificadosController(IConfiguration config)
        {
            _config = config;
            // Usamos el nombre que tienes en tu appsettings.json
            _connectionString = _config.GetConnectionString("DefaultConnection") ?? "";
        }

        [HttpGet("{idperson}")]
        public async Task<IActionResult> Get(int idperson)
        {
            // Aquí podrías devolver la lista de certificados de una persona
            return Ok(new List<object>());
        }

        [HttpPost("upload")]
        public async Task<IActionResult> Upload()
        {
            if (!Request.HasFormContentType) return BadRequest("Formato no soportado");

            try
            {
                var form = await Request.ReadFormAsync();
                
                // Extraemos los archivos
                var pdfFile = form.Files["Pdf"];
                var imgFile = form.Files["Imagen"];

                // Extraemos los campos de texto (coincidiendo con los 'name' de tu HTML)
                int idperson = int.Parse(form["Idperson"].ToString());
                string codigo = form["Codigo"].ToString();
                string nombre = form["Nombre"].ToString();
                string numero = form["Numero"].ToString();
                string fechaEmision = form["FechaEmision"].ToString();
                string fechaVencimiento = form["FechaVencimiento"].ToString();
                string observacion = form["Observacion"].ToString();

                using var connection = new SqlConnection(_connectionString);
                string query = @"INSERT INTO Certificados 
                                (Idperson, Codigo, Nombre, Numero, FechaEmision, FechaVencimiento, Observacion, Pdf, Imagen) 
                                VALUES 
                                (@Idperson, @Codigo, @Nombre, @Numero, @FechaEmision, @FechaVencimiento, @Observacion, @Pdf, @Imagen)";

                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@Idperson", idperson);
                command.Parameters.AddWithValue("@Codigo", codigo);
                command.Parameters.AddWithValue("@Nombre", nombre);
                command.Parameters.AddWithValue("@Numero", string.IsNullOrEmpty(numero) ? DBNull.Value : numero);
                command.Parameters.AddWithValue("@FechaEmision", string.IsNullOrEmpty(fechaEmision) ? DBNull.Value : DateTime.Parse(fechaEmision));
                command.Parameters.AddWithValue("@FechaVencimiento", string.IsNullOrEmpty(fechaVencimiento) ? DBNull.Value : DateTime.Parse(fechaVencimiento));
                command.Parameters.AddWithValue("@Observacion", string.IsNullOrEmpty(observacion) ? DBNull.Value : observacion);

                // Convertir PDF a byte[] si existe
                if (pdfFile != null && pdfFile.Length > 0) {
                    using var ms = new MemoryStream();
                    await pdfFile.CopyToAsync(ms);
                    command.Parameters.Add("@Pdf", SqlDbType.VarBinary).Value = ms.ToArray();
                } else {
                    command.Parameters.Add("@Pdf", SqlDbType.VarBinary).Value = DBNull.Value;
                }

                // Convertir Imagen a byte[] si existe
                if (imgFile != null && imgFile.Length > 0) {
                    using var ms = new MemoryStream();
                    await imgFile.CopyToAsync(ms);
                    command.Parameters.Add("@Imagen", SqlDbType.VarBinary).Value = ms.ToArray();
                } else {
                    command.Parameters.Add("@Imagen", SqlDbType.VarBinary).Value = DBNull.Value;
                }

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                return Ok(new { success = true, message = "Certificado guardado correctamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Error interno", details = ex.Message });
            }
        }

        [HttpGet("pdf/{id}")]
        public async Task<IActionResult> GetPdf(int id)
        {
            // Lógica para descargar el PDF de la tabla Certificados por ID
            return File(Array.Empty<byte>(), "application/pdf");
        }

        [HttpGet("imagen/{id}")]
        public async Task<IActionResult> GetImagen(int id)
        {
            // Lógica para descargar la imagen de la tabla Certificados por ID
            return File(Array.Empty<byte>(), "image/jpeg");
        }

        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            return Ok(new { message = $"Certificado {id} eliminado" });
        }
    }
}