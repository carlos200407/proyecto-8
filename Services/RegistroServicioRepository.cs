using Microsoft.Data.SqlClient;
using System.Data;
using RegistroServiciosApi.Models;

namespace RegistroServiciosApi.Services;

public class RegistroServicioRepository : IRegistroServicioRepository
{
    private readonly string _connectionString;

    public RegistroServicioRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") ?? "";
    }

    public async Task<int> RegistrarAsync(RegistroServicioRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        using var command = new SqlCommand("Acer_regservi", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.AddWithValue("@Ruc",        request.Ruc);
        command.Parameters.AddWithValue("@Nombreempr", request.Nombreempr);
        command.Parameters.AddWithValue("@Dni",        request.Dni);
        command.Parameters.AddWithValue("@Nombres",    request.Nombres);
        command.Parameters.AddWithValue("@Apellidos",  request.Apellidos);
        command.Parameters.AddWithValue("@fechaHrreg", request.FechaHrreg);
        command.Parameters.AddWithValue("@numreloj",   request.Numreloj);
        command.Parameters.AddWithValue("@estado",     0);
        command.Parameters.AddWithValue("@obser",      (object?)request.Obser ?? DBNull.Value);
        command.Parameters.AddWithValue("@fechin",     request.Fechin);

        using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (await reader.ReadAsync(cancellationToken))
            return Convert.ToInt32(reader["Resultado"]);
        return 0;
    }

    public async Task<int> RegistrarUsuarioAsync(RegistroServicioRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        using var command = new SqlCommand("usp_INS_UsuarioServ", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.AddWithValue("@Nombres",  request.Nombres);
        command.Parameters.AddWithValue("@Usuario",  request.User);
        command.Parameters.AddWithValue("@Password", request.Password);
        command.Parameters.AddWithValue("@Codigo",   request.Codigo ?? (object)DBNull.Value);
        try { return await command.ExecuteNonQueryAsync(cancellationToken) > 0 ? 1 : 0; }
        catch { return -1; }
    }

    public async Task<UsuarioLoginResult?> LoginAsync(string user, string password, CancellationToken cancellationToken = default)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        using var command = new SqlCommand("SELECT iduser, usuario, nombres FROM Usuarioserv WHERE usuario = @user AND password = @pass AND estado = 1", connection);
        command.Parameters.AddWithValue("@user", user);
        command.Parameters.AddWithValue("@pass", password);
        using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (await reader.ReadAsync(cancellationToken))
        {
            return new UsuarioLoginResult {
                Iduser   = Convert.ToInt32(reader["iduser"]),
                User     = reader["usuario"].ToString() ?? "",
                Nombres  = reader["nombres"].ToString() ?? ""
            };
        }
        return null;
    }

    public async Task EjecutarETLAsync(CancellationToken cancellationToken = default)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        using var command = new SqlCommand("usp_ETL_ProcesarTrasRelo", connection);
        command.CommandType = CommandType.StoredProcedure;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}