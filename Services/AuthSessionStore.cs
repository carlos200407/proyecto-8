using System.Collections.Concurrent;

namespace RegistroServiciosApi.Services;

public class AuthSessionStore
{
    private readonly ConcurrentDictionary<string, SessionInfo> _sessions = new();

    public void Save(string token, int userId, string user, int nivel)
    {
        _sessions[token] = new SessionInfo
        {
            UserId = userId,
            User = user,
            Nivel = nivel,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public bool TryGet(string token, out SessionInfo? session)
    {
        var ok = _sessions.TryGetValue(token, out var value);
        session = value;
        return ok;
    }
}

public class SessionInfo
{
    public int UserId { get; set; }
    public string User { get; set; } = string.Empty;
    public int Nivel { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

