using RegistroServiciosApi.Models;

namespace RegistroServiciosApi.Services;

public interface IRegistroServicioRepository
{
    Task<int> RegistrarAsync(RegistroServicioRequest request, CancellationToken cancellationToken = default);
}

