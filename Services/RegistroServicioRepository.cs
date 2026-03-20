using System.Data;
using System.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using RegistroServiciosApi.Models;

namespace RegistroServiciosApi.Services;

public class RegistroServicioRepository : IRegistroServicioRepository
{
    private readonly string _connectionString;

    public RegistroServicioRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("SqlServer")
                           ?? throw new InvalidOperationException("Connection string 'SqlServer' not found.");
    }

    public async Task<int> RegistrarAsync(RegistroServicioRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("Acer_regservi", connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        command.Parameters.Add(new SqlParameter("@Ruc", SqlDbType.VarChar, 15) { Value = request.Ruc });
        command.Parameters.Add(new SqlParameter("@Nombreempr", SqlDbType.VarChar, 100) { Value = request.Nombreempr });
        command.Parameters.Add(new SqlParameter("@DNI", SqlDbType.VarChar, 20) { Value = request.Dni });
        command.Parameters.Add(new SqlParameter("@Nombres", SqlDbType.VarChar, 100) { Value = request.Nombres });
        command.Parameters.Add(new SqlParameter("@Apellidos", SqlDbType.VarChar, 100) { Value = request.Apellidos });
        command.Parameters.Add(new SqlParameter("@fechaHrreg", SqlDbType.DateTime) { Value = request.FechaHrreg });
        command.Parameters.Add(new SqlParameter("@numreloj", SqlDbType.VarChar, 25) { Value = request.Numreloj });
        command.Parameters.Add(new SqlParameter("@estado", SqlDbType.Int) { Value = request.Estado });
        command.Parameters.Add(new SqlParameter("@obser", SqlDbType.VarChar) { Value = (object?)request.Obser ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@fechin", SqlDbType.DateTime) { Value = request.Fechin });

        await connection.OpenAsync(cancellationToken);

        var result = await command.ExecuteScalarAsync(cancellationToken);

        if (result is int intResult)
        {
            return intResult;
        }

        if (result is null || result == DBNull.Value)
        {
            return 0;
        }

        return Convert.ToInt32(result);
    }
}

