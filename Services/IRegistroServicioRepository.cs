using RegistroServiciosApi.Models;

namespace RegistroServiciosApi.Services;

public interface IRegistroServicioRepository
{
    Task<int> RegistrarAsync(RegistroServicioRequest request, CancellationToken cancellationToken = default);
    Task<int> RegistrarUsuarioAsync(RegistroServicioRequest request, CancellationToken cancellationToken = default);
    Task<UsuarioLoginResult?> LoginAsync(string user, string password, CancellationToken cancellationToken = default);
    Task EjecutarETLAsync(CancellationToken cancellationToken = default);
}