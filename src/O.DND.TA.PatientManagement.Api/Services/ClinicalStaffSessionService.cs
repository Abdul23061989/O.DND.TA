using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace O.DND.TA.PatientManagement.Api.Services;

public sealed record ClinicalStaffSession(string StaffId, string StaffName, string Role, DateTimeOffset ExpiresAt);

public sealed class ClinicalStaffSessionService
{
    private readonly ConcurrentDictionary<string, ClinicalStaffSession> _sessions = new();

    public string Create(string staffId, string staffName, string role)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        _sessions[token] = new ClinicalStaffSession(
            staffId,
            staffName,
            role,
            DateTimeOffset.UtcNow.AddMinutes(30));
        return token;
    }

    public ClinicalStaffSession? Find(string? token)
    {
        if (string.IsNullOrWhiteSpace(token) || !_sessions.TryGetValue(token, out var session))
        {
            return null;
        }

        if (session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            _sessions.TryRemove(token, out _);
            return null;
        }

        return session;
    }

    public void Revoke(string? token)
    {
        if (!string.IsNullOrWhiteSpace(token))
        {
            _sessions.TryRemove(token, out _);
        }
    }

    public void RevokeStaffSessions(string staffId)
    {
        foreach (var (token, session) in _sessions)
        {
            if (string.Equals(session.StaffId, staffId, StringComparison.Ordinal))
            {
                _sessions.TryRemove(token, out _);
            }
        }
    }
}
