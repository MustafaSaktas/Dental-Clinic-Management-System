using System.Text.RegularExpressions;

namespace DentaCare.Helpers;

public static partial class ValidationHelper
{
    public const int MinimumPasswordLength = 8;
    public static readonly string PasswordError = $"Password must be at least {MinimumPasswordLength} characters long.";
    public const string PhoneError = "Enter a valid phone (e.g. 0555 123 4567) or leave it blank.";
    public const string NameError = "Use at least 3 characters, with letters and no digits.";

    public static bool IsValidFullName(string name) =>
        !string.IsNullOrWhiteSpace(name) && name.Trim().Length >= 3 && NameRegex().IsMatch(name.Trim());

    public static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        email = email.Trim();
        if (email.Any(char.IsWhiteSpace) ||
            !System.Net.Mail.MailAddress.TryCreate(email, out var address) || address.Address != email)
            return false;
        return !email.Contains("..") && !address.User.StartsWith('.') && !address.User.EndsWith('.') &&
            address.Host.Contains('.') && !address.Host.EndsWith('.') &&
            Uri.CheckHostName(address.Host) == UriHostNameType.Dns;
    }

    public static bool IsValidUsername(string username) =>
        !string.IsNullOrWhiteSpace(username) && UsernameRegex().IsMatch(username.Trim());

    public static bool IsValidPassword(string password) =>
        !string.IsNullOrWhiteSpace(password) && password.Length >= MinimumPasswordLength;

    public static bool IsValidPhone(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return true;
        phone = phone.Trim();
        if (!PhoneRegex().IsMatch(phone)) return false;

        // Check digits without changing the text stored in the profile.
        string digits = new(phone.Where(char.IsAsciiDigit).ToArray());
        bool doubleZero = !phone.StartsWith('+') && digits.StartsWith("00");
        if (doubleZero) digits = digits[2..];
        if (digits.Length is < 7 or > 15) return false;
        if (phone.StartsWith('+') || doubleZero)
        {
            if (digits.StartsWith("90")) return digits.Length == 12 && digits[2] != '0';
            return digits[0] != '0';
        }
        return digits[0] != '0' || digits.Length == 11;
    }

    [GeneratedRegex(@"^\p{L}[\p{L}\p{M} .'\u2019\p{Pd}·]*\z")]
    private static partial Regex NameRegex();

    [GeneratedRegex(@"^\+?(?:[0-9]+|\([0-9]+\))(?:[ -]?(?:[0-9]+|\([0-9]+\)))*\z", RegexOptions.NonBacktracking)]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"^[A-Za-z0-9._-]{3,20}$")]
    private static partial Regex UsernameRegex();
}
