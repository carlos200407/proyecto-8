namespace RegistroServiciosApi.Models;

public class CertificadoUploadRequest
{
    public int Idperson { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Numero { get; set; }
    public DateTime? FechaEmision { get; set; }
    public DateTime? FechaVencimiento { get; set; }
    public string? Observacion { get; set; }
    
    // Estos reciben los archivos del formulario
    public IFormFile? Pdf { get; set; }
    public IFormFile? Imagen { get; set; }
}