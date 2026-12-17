using System.Security.Cryptography;
using System.Text;

namespace O.DND.TA.PatientManagement.Shared.Services;

public class OtpService
{
    private sealed class OtpEntry(string value, DateTime expires)
    {
        public string Value { get; } = value;
        public DateTime Expires { get; } = expires;
        public int FailedAttempts { get; set; }
    }

    private readonly object _sync = new();
    private readonly Dictionary<string, OtpEntry> _store = new(StringComparer.Ordinal);

    public string GenerateOtp(string key, int validMinutes = 5)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("An OTP key is required.", nameof(key));
        }

        var otp = RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString();
        var expires = DateTime.UtcNow.AddMinutes(validMinutes);
        lock (_sync)
        {
            _store[key] = new OtpEntry(otp, expires);
        }

        return otp;
    }

    public bool VerifyOtp(string key, string otp)
    {
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(otp))
        {
            return false;
        }

        lock (_sync)
        {
            if (!_store.TryGetValue(key, out var entry))
            {
                return false;
            }

            if (DateTime.UtcNow > entry.Expires)
            {
                _store.Remove(key);
                return false;
            }

            var matched = CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(entry.Value),
                Encoding.ASCII.GetBytes(otp));
            if (matched)
            {
                _store.Remove(key);
                return true;
            }

            entry.FailedAttempts++;
            if (entry.FailedAttempts >= 5)
            {
                _store.Remove(key);
            }

            return false;
        }
    }

    public void Revoke(string key)
    {
        lock (_sync)
        {
            _store.Remove(key);
        }
    }
}