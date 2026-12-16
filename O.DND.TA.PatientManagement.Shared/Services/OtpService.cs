using System.Collections.Concurrent;

namespace O.DND.TA.PatientManagement.Shared.Services;

public class OtpService
{
    private readonly ConcurrentDictionary<string, (string otp, DateTime expires)> _store = new();
    private readonly Random _rng = new();

    public string GenerateOtp(string key, int validMinutes = 5)
    {
        var otp = _rng.Next(100000, 999999).ToString();
        var expires = DateTime.UtcNow.AddMinutes(validMinutes);
        _store[key] = (otp, expires);
        return otp;
    }

    public bool VerifyOtp(string key, string otp)
    {
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(otp)) return false;
        if (!_store.TryGetValue(key, out var entry)) return false;
        if (DateTime.UtcNow > entry.expires) { _store.TryRemove(key, out _); return false; }
        var matched = entry.otp == otp;
        if (matched) _store.TryRemove(key, out _);
        return matched;
    }
}