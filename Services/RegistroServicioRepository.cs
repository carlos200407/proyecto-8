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

    // ─── REGISTRAR EMPRESA en Tras_relo ───────────────────────────────────────
    public async Task<int> RegistrarAsync(RegistroServicioRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("Acer_regservi", connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        command.Parameters.Add(new SqlParameter("@Ruc",        SqlDbType.VarChar, 15)  { Value = request.Ruc });
        command.Parameters.Add(new SqlParameter("@Nombreempr", SqlDbType.VarChar, 100) { Value = request.Nombreempr });
        command.Parameters.Add(new SqlParameter("@DNI",        SqlDbType.VarChar, 20)  { Value = request.Dni });
        command.Parameters.Add(new SqlParameter("@Nombres",    SqlDbType.VarChar, 100) { Value = request.Nombres });
        command.Parameters.Add(new SqlParameter("@Apellidos",  SqlDbType.VarChar, 100) { Value = request.Apellidos });
        command.Parameters.Add(new SqlParameter("@fechaHrreg", SqlDbType.DateTime)     { Value = request.FechaHrreg });
        command.Parameters.Add(new SqlParameter("@numreloj",   SqlDbType.VarChar, 25)  { Value = request.Numreloj });
        command.Parameters.Add(new SqlParameter("@estado",     SqlDbType.Int)          { Value = request.Estado });
        command.Parameters.Add(new SqlParameter("@obser",      SqlDbType.VarChar)      { Value = (object?)request.Obser ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@fechin",     SqlDbType.DateTime)     { Value = request.Fechin });

        await connection.OpenAsync(cancellationToken);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return ToInt(result);
    }

    // ─── REGISTRAR USUARIO en Usuarioserv ─────────────────────────────────────
    public async Task<int> RegistrarUsuarioAsync(RegistroServicioRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("Acer_UsuarioServ", connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        command.Parameters.Add(new SqlParameter("@Codigo",             SqlDbType.VarChar, 50)  { Value = request.Codigo ?? "USR-NEW" });
        command.Parameters.Add(new SqlParameter("@User",               SqlDbType.VarChar, 50)  { Value = request.User });
        command.Parameters.Add(new SqlParameter("@Password",           SqlDbType.VarChar, 255) { Value = request.Password });
        command.Parameters.Add(new SqlParameter("@Nombres",            SqlDbType.VarChar, 100) { Value = request.Nombres });
        command.Parameters.Add(new SqlParameter("@Estado",             SqlDbType.Int)          { Value = request.Estado });
        command.Parameters.Add(new SqlParameter("@correo_electronico", SqlDbType.VarChar, 155) { Value = (object?)request.CorreoElectronico ?? DBNull.Value });

        await connection.OpenAsync(cancellationToken);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return ToInt(result);
    }

    // ─── LOGIN ────────────────────────────────────────────────────────────────
    public async Task<UsuarioLoginResult?> LoginAsync(string user, string password, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("Acer_LoginUsuario", connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        command.Parameters.Add(new SqlParameter("@User",     SqlDbType.VarChar, 50)  { Value = user });
        command.Parameters.Add(new SqlParameter("@Password", SqlDbType.VarChar, 255) { Value = password });

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        if (await reader.ReadAsync(cancellationToken))
        {
            if (reader["Iduser"] == DBNull.Value) return null; // credenciales incorrectas

            return new UsuarioLoginResult
            {
                Iduser             = Convert.ToInt32(reader["Iduser"]),
                Codigo             = reader["Codigo"]?.ToString() ?? "",
                User               = reader["User"]?.ToString() ?? "",
                Nombres            = reader["Nombres"]?.ToString() ?? "",
                CorreoElectronico  = reader["correo_electronico"]?.ToString()
            };
        }

        return null;
    }

    // ─── ETL ──────────────────────────────────────────────────────────────────────
    public async Task EjecutarETLAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("usp_ETL_ProcesarTrasRelo", connection)
        {
            CommandType = CommandType.StoredProcedure
        };
        await connection.OpenAsync(cancellationToken);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ─── Helper ───────────────────────────────────────────────────────────────
    private static int ToInt(object? result)
    {
        if (result is int i) return i;
        if (result is null || result == DBNull.Value) return 0;
        return Convert.ToInt32(result);
    }
}