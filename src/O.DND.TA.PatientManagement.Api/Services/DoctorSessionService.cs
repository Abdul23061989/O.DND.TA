using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace O.DND.TA.PatientManagement.Api.Services;

public sealed class DoctorSessionService
{
    private readonly ConcurrentDictionary<string, (string DoctorId, DateTimeOffset ExpiresAt)> _sessions = new();

    public string Create(string doctorId)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        _sessions[token] = (doctorId, DateTimeOffset.UtcNow.AddMinutes(30));
        return token;
    }

    public bool IsValid(string? token, string doctorId)
    {
        if (string.IsNullOrWhiteSpace(token) ||
            !_sessions.TryGetValue(token, out var session))
        {
            return false;
        }

        if (session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            _sessions.TryRemove(token, out _);
            return false;
        }

        return string.Equals(session.DoctorId, doctorId, StringComparison.Ordinal);
    }

    public void Revoke(string? token)
    {
        if (!string.IsNullOrWhiteSpace(token))
        {
            _sessions.TryRemove(token, out _);
        }
    }
}
