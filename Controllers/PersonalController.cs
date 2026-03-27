[ApiController]
[Route("api/[controller]")]
public class PersonalController : ControllerBase
{
    [HttpGet("dni/{dni}")]
    public IActionResult GetByDni(string dni)
    {
        return Ok(new
        {
            Idperson = 1,
            Apellidos = "Perez",
            Nombres = "Juan"
        });
    }
}