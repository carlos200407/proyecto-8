namespace RegistroServiciosApi.Models;

public class UsuarioLoginResult
{
    public int Iduser { get; set; }
    public int Nivel { get; set; } = 11;
    public string Codigo { get; set; } = string.Empty;
    public string User { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string? CorreoElectronico { get; set; }
}