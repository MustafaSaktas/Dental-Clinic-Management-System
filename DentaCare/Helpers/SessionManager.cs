using DentaCare.Models;

namespace DentaCare.Helpers;

public static class SessionManager
{
    public static User? CurrentUser { get; private set; }
    public static bool IsLoggedIn => CurrentUser is not null;

    public static void SetCurrentUser(User user) => CurrentUser = user;
    public static void Clear() => CurrentUser = null;
}
