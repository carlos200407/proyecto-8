[ApiController]
[Route("api/[controller]")]
public class CertificadosController : ControllerBase
{
    private readonly IConfiguration _config;

    public CertificadosController(IConfiguration config)
    {
        _config = config;
    }

    // 🔹 LISTAR
    [HttpGet("{idperson}")]
    public IActionResult Get(int idperson)
    {
        return Ok(new List<object>());
    }

    // 🔹 SUBIR
    [HttpPost("upload")]
    public async Task<IActionResult> Upload()
    {
        var form = await Request.ReadFormAsync();

        var pdf = form.Files["Pdf"];
        var imagen = form.Files["Imagen"];

        return Ok(new { success = true });
    }

    // 🔹 PDF
    [HttpGet("pdf/{id}")]
    public IActionResult GetPdf(int id)
    {
        return File(new byte[0], "application/pdf");
    }

    // 🔹 IMAGEN
    [HttpGet("imagen/{id}")]
    public IActionResult GetImagen(int id)
    {
        return File(new byte[0], "image/jpeg");
    }

    // 🔹 ELIMINAR
    [HttpDelete("{id}")]
    public IActionResult Delete(int id)
    {
        return Ok();
    }
}
