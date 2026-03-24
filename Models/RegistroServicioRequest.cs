namespace RegistroServiciosApi.Models;

public class RegistroServicioRequest
{
    public string Ruc { get; set; } = string.Empty;
    public string Nombreempr { get; set; } = string.Empty;
    public string Dni { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public DateTime FechaHrreg { get; set; }
    public string Numreloj { get; set; } = string.Empty;
    public int Estado { get; set; }
    public string? Obser { get; set; }
    public DateTime Fechin { get; set; }

    // Usuario
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? Codigo { get; set; }
    public string? CorreoElectronico { get; set; }
}