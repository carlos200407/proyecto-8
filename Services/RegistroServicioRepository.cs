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

        // Verificar si el usuario ya existe
        using var cmdCheck = new SqlCommand("SELECT COUNT(1) FROM Usuarioserv WHERE [User] = @Usuario", connection);
        cmdCheck.Parameters.AddWithValue("@Usuario", request.User);
        var existe = (int)await cmdCheck.ExecuteScalarAsync(cancellationToken);
        if (existe > 0) return -1;

        // Insertar nuevo usuario
        using var cmdIns = new SqlCommand(
            "INSERT INTO Usuarioserv (Codigo, [User], Password, Nombres, Estado, correo_electronico) " +
            "VALUES (@Codigo, @Usuario, @Password, @Nombres, @Estado, @Correo)", connection);
        cmdIns.Parameters.AddWithValue("@Codigo",   request.Codigo ?? "USR-NEW");
        cmdIns.Parameters.AddWithValue("@Usuario",  request.User);
        cmdIns.Parameters.AddWithValue("@Password", request.Password);
        cmdIns.Parameters.AddWithValue("@Nombres",  request.Nombres);
        cmdIns.Parameters.AddWithValue("@Estado",   1);
        cmdIns.Parameters.AddWithValue("@Correo",   (object?)request.CorreoElectronico ?? DBNull.Value);

        var rows = await cmdIns.ExecuteNonQueryAsync(cancellationToken);
        return rows > 0 ? 1 : 0;
    }

    public async Task<UsuarioLoginResult?> LoginAsync(string user, string password, CancellationToken cancellationToken = default)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var nivelColumn = await ObtenerColumnaNivelAsync(connection, cancellationToken);
        var nivelSelect = nivelColumn == null ? "11 AS Nivel" : $"ISNULL([{nivelColumn}], 11) AS Nivel";
        var sql = $"SELECT Iduser, [User], Nombres, {nivelSelect} FROM Usuarioserv WHERE [User] = @user AND Password = @pass AND Estado = 1";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user", user);
        command.Parameters.AddWithValue("@pass", password);
        using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (await reader.ReadAsync(cancellationToken))
        {
            return new UsuarioLoginResult {
                Iduser   = Convert.ToInt32(reader["Iduser"]),
                Nivel    = Convert.ToInt32(reader["Nivel"]),
                User     = reader["User"].ToString() ?? "",
                Nombres  = reader["Nombres"].ToString() ?? ""
            };
        }
        return null;
    }

    private static async Task<string?> ObtenerColumnaNivelAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        var candidates = new[] { "Nivel", "Idnivel", "NivelAcceso" };
        foreach (var col in candidates)
        {
            using var cmd = new SqlCommand(
                "SELECT COUNT(1) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Usuarioserv' AND COLUMN_NAME = @col",
                connection);
            cmd.Parameters.AddWithValue("@col", col);
            var exists = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken)) > 0;
            if (exists) return col;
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