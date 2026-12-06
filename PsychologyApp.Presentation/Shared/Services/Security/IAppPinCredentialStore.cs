namespace PsychologyApp.Presentation.Shared.Services.Security;

public readonly record struct AppPinVerificationResult(bool IsValid, TimeSpan RetryAfter)
{
    public bool IsLockedOut => RetryAfter > TimeSpan.Zero;
}

public interface IAppPinCredentialStore
{
    /// <summary>
    /// True when a PIN verifier is stored. Throws when the record exists but cannot be read or parsed: callers must treat that as
    /// "storage unavailable" and fail closed (keep the lock / show recovery), never as "no PIN" — returning false there would let
    /// a corrupted record be replaced by a freshly created PIN and bypass the lock.
    /// </summary>
    Task<bool> HasPinAsync();

    Task SetPinAsync(string pin);

    Task ClearPinAsync();

    Task<AppPinVerificationResult> VerifyPinAsync(string pin);
}

public static class AppPinPolicy
{
    public const int Length = 6;

    public static bool IsValid(string? pin) =>
        pin is { Length: Length } && pin.All(char.IsAsciiDigit);
}
