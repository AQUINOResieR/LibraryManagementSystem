using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace LibraryMS.Services
{
    public sealed class OtpService
    {
        public const string SessionPendingUserIdKey = "Otp.PendingUserId";
        public const string SessionPendingRememberMeKey = "Otp.PendingRememberMe";
        public const string SessionPendingReturnUrlKey = "Otp.PendingReturnUrl";
        public const string SessionCodeKey = "Otp.Code";
        public const string SessionExpiryUnixKey = "Otp.ExpiryUnix";
        public const string SessionVerifiedKey = "Otp.Verified";

        private const int DefaultOtpLength = 6;
        private const int DefaultOtpLifetimeSeconds = 60;

        public OtpChallenge GenerateChallenge(int lifetimeSeconds = DefaultOtpLifetimeSeconds)
        {
            var buffer = new byte[4];
            RandomNumberGenerator.Fill(buffer);

            // Use modulo on an unsigned value and left-pad so the OTP is always exactly 6 digits.
            var rawValue = BitConverter.ToUInt32(buffer, 0) % 1_000_000;
            var code = rawValue.ToString($"D{DefaultOtpLength}", CultureInfo.InvariantCulture);
            var expiresAtUnix = DateTimeOffset.UtcNow.AddSeconds(lifetimeSeconds).ToUnixTimeSeconds();

            return new OtpChallenge(code, expiresAtUnix, lifetimeSeconds);
        }

        public bool IsExpired(long expiresAtUnix)
        {
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= expiresAtUnix;
        }

        public bool IsCodeValid(string? submittedCode, string? expectedCode)
        {
            var submitted = NormalizeCode(submittedCode);
            var expected = NormalizeCode(expectedCode);

            if (submitted.Length != DefaultOtpLength || expected.Length != DefaultOtpLength)
            {
                return false;
            }

            // Compare in constant time to reduce timing side-channel leakage.
            var submittedBytes = Encoding.UTF8.GetBytes(submitted);
            var expectedBytes = Encoding.UTF8.GetBytes(expected);
            return CryptographicOperations.FixedTimeEquals(submittedBytes, expectedBytes);
        }

        private static string NormalizeCode(string? code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return string.Empty;
            }

            return new string(code.Where(char.IsDigit).ToArray());
        }
    }

    public sealed record OtpChallenge(string Code, long ExpiresAtUnix, int ExpiresInSeconds);
}
