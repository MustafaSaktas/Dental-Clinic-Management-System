using System.Text.RegularExpressions;

namespace DentaCare.Helpers;

public static partial class ValidationHelper
{
    public static bool IsValidEmail(string email) =>
        !string.IsNullOrWhiteSpace(email) && EmailRegex().IsMatch(email.Trim());

    public static bool IsValidUsername(string username) =>
        !string.IsNullOrWhiteSpace(username) && username.Trim().Length >= 3 && !username.Contains(' ');

    public static bool IsValidPassword(string password) =>
        !string.IsNullOrEmpty(password) && password.Length >= 4;

    public static bool IsValidPhone(string phone) =>
        string.IsNullOrWhiteSpace(phone) || phone.Count(char.IsDigit) >= 7;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();
}
