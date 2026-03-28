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
            _connectionString = _config.GetConnectionString("DefaultConnection") ?? "";
        }

        // ─── 1. LISTAR certificados de una persona ───────────────────────────
        [HttpGet("{idperson}")]
        public async Task<IActionResult> Get(int idperson)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                string query = @"SELECT Idcert, Codigo, Nombre, Numero,
                                        FechaEmision, FechaVencimiento,
                                        Observacion, FechaRegistro,
                                        CASE WHEN Pdf    IS NOT NULL THEN 1 ELSE 0 END AS TienePdf,
                                        CASE WHEN Imagen IS NOT NULL THEN 1 ELSE 0 END AS TieneImagen
                                 FROM Certificados
                                 WHERE Idperson = @Idperson
                                 ORDER BY FechaRegistro DESC";

                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@Idperson", idperson);

                await connection.OpenAsync();
                using var reader = await command.ExecuteReaderAsync();

                var lista = new List<object>();
                while (await reader.ReadAsync())
                {
                    lista.Add(new
                    {
                        Idcert          = reader["Idcert"],
                        Codigo          = reader["Codigo"]?.ToString(),
                        Nombre          = reader["Nombre"]?.ToString(),
                        Numero          = reader["Numero"]?.ToString(),
                        FechaEmision    = reader["FechaEmision"] == DBNull.Value ? null : ((DateTime)reader["FechaEmision"]).ToString("yyyy-MM-dd"),
                        FechaVencimiento= reader["FechaVencimiento"] == DBNull.Value ? null : ((DateTime)reader["FechaVencimiento"]).ToString("yyyy-MM-dd"),
                        Observacion     = reader["Observacion"]?.ToString(),
                        FechaRegistro   = reader["FechaRegistro"] == DBNull.Value ? null : ((DateTime)reader["FechaRegistro"]).ToString("yyyy-MM-dd HH:mm"),
                        TienePdf        = (int)reader["TienePdf"] == 1,
                        TieneImagen     = (int)reader["TieneImagen"] == 1
                    });
                }

                return Ok(lista);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al obtener certificados", details = ex.Message });
            }
        }

        // ─── 2. SUBIR certificado ─────────────────────────────────────────────
        [HttpPost("upload")]
        public async Task<IActionResult> Upload()
        {
            if (!Request.HasFormContentType) return BadRequest("Formato no soportado");

            try
            {
                var form = await Request.ReadFormAsync();

                var pdfFile = form.Files["Pdf"];
                var imgFile = form.Files["Imagen"];

                int idperson        = int.Parse(form["Idperson"].ToString());
                string codigo       = form["Codigo"].ToString();
                string nombre       = form["Nombre"].ToString();
                string numero       = form["Numero"].ToString();
                string fechaEmision = form["FechaEmision"].ToString();
                string fechaVenc    = form["FechaVencimiento"].ToString();
                string observacion  = form["Observacion"].ToString();

                // Validar extensiones
                if (pdfFile != null && pdfFile.Length > 0)
                {
                    var ext = Path.GetExtension(pdfFile.FileName).ToLower();
                    if (ext != ".pdf") return BadRequest(new { message = "Solo se permiten archivos PDF" });
                }
                if (imgFile != null && imgFile.Length > 0)
                {
                    var ext = Path.GetExtension(imgFile.FileName).ToLower();
                    if (ext != ".jpg" && ext != ".jpeg" && ext != ".png")
                        return BadRequest(new { message = "Solo se permiten imágenes JPG o PNG" });
                }

                using var connection = new SqlConnection(_connectionString);
                string query = @"INSERT INTO Certificados
                                 (Idperson, Codigo, Nombre, Numero, FechaEmision, FechaVencimiento,
                                  Observacion, Pdf, Imagen, FechaRegistro)
                                 VALUES
                                 (@Idperson, @Codigo, @Nombre, @Numero, @FechaEmision, @FechaVencimiento,
                                  @Observacion, @Pdf, @Imagen, GETDATE())";

                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@Idperson",  idperson);
                command.Parameters.AddWithValue("@Codigo",    codigo);
                command.Parameters.AddWithValue("@Nombre",    nombre);
                command.Parameters.AddWithValue("@Numero",    string.IsNullOrEmpty(numero) ? DBNull.Value : numero);
                command.Parameters.AddWithValue("@FechaEmision",    string.IsNullOrEmpty(fechaEmision) ? DBNull.Value : DateTime.Parse(fechaEmision));
                command.Parameters.AddWithValue("@FechaVencimiento", string.IsNullOrEmpty(fechaVenc) ? DBNull.Value : DateTime.Parse(fechaVenc));
                command.Parameters.AddWithValue("@Observacion", string.IsNullOrEmpty(observacion) ? DBNull.Value : observacion);

                if (pdfFile != null && pdfFile.Length > 0)
                {
                    using var ms = new MemoryStream();
                    await pdfFile.CopyToAsync(ms);
                    command.Parameters.Add("@Pdf", SqlDbType.VarBinary).Value = ms.ToArray();
                }
                else command.Parameters.Add("@Pdf", SqlDbType.VarBinary).Value = DBNull.Value;

                if (imgFile != null && imgFile.Length > 0)
                {
                    using var ms = new MemoryStream();
                    await imgFile.CopyToAsync(ms);
                    command.Parameters.Add("@Imagen", SqlDbType.VarBinary).Value = ms.ToArray();
                }
                else command.Parameters.Add("@Imagen", SqlDbType.VarBinary).Value = DBNull.Value;

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                return Ok(new { success = true, message = "Certificado guardado correctamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Error interno", details = ex.Message });
            }
        }

        // ─── 3. DESCARGAR PDF ─────────────────────────────────────────────────
        [HttpGet("pdf/{id}")]
        public async Task<IActionResult> GetPdf(int id)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                string query = "SELECT Pdf, Nombre FROM Certificados WHERE Idcert = @Id";
                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@Id", id);

                await connection.OpenAsync();
                using var reader = await command.ExecuteReaderAsync();

                if (!await reader.ReadAsync() || reader["Pdf"] == DBNull.Value)
                    return NotFound(new { message = "PDF no encontrado" });

                byte[] pdfBytes = (byte[])reader["Pdf"];
                string nombre   = reader["Nombre"]?.ToString() ?? "certificado";

                return File(pdfBytes, "application/pdf", $"{nombre}.pdf");
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al descargar PDF", details = ex.Message });
            }
        }

        // ─── 4. VER IMAGEN ────────────────────────────────────────────────────
        [HttpGet("imagen/{id}")]
        public async Task<IActionResult> GetImagen(int id)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                string query = "SELECT Imagen FROM Certificados WHERE Idcert = @Id";
                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@Id", id);

                await connection.OpenAsync();
                using var reader = await command.ExecuteReaderAsync();

                if (!await reader.ReadAsync() || reader["Imagen"] == DBNull.Value)
                    return NotFound(new { message = "Imagen no encontrada" });

                byte[] imgBytes = (byte[])reader["Imagen"];
                return File(imgBytes, "image/jpeg");
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al obtener imagen", details = ex.Message });
            }
        }

        // ─── 5. ELIMINAR certificado ──────────────────────────────────────────
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                string query = "DELETE FROM Certificados WHERE Idcert = @Id";
                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@Id", id);

                await connection.OpenAsync();
                int filas = await command.ExecuteNonQueryAsync();

                if (filas == 0)
                    return NotFound(new { message = "Certificado no encontrado" });

                return Ok(new { success = true, message = $"Certificado {id} eliminado" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al eliminar", details = ex.Message });
            }
        }
    }
}