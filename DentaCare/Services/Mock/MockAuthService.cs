using DentaCare.Helpers;
using DentaCare.Models;
using DentaCare.Services.Interfaces;

namespace DentaCare.Services.Mock;

public class MockAuthService(MockDataStore store) : IAuthService
{
    public ServiceResult<User> Login(string username, string password)
    {
        var user = store.Users.FirstOrDefault(u =>
            u.IsActive && string.Equals(u.Username, username.Trim(), StringComparison.OrdinalIgnoreCase));

        if (user is null || user.PasswordHash != $"mock:{password}")
            return ServiceResult<User>.Fail("Invalid username or password.");

        SessionManager.SetCurrentUser(user);
        return ServiceResult<User>.Ok(user, "Login successful.");
    }

    public ServiceResult<User> RegisterPatient(string username, string password, string fullName, string email, string phone)
    {
        username = username.Trim();
        if (store.Users.Any(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase)))
            return ServiceResult<User>.Fail("An account with this name already exists.");

        var user = new User
        {
            Id = store.NextUserId(),
            Username = username,
            PasswordHash = $"mock:{password}",
            FullName = fullName.Trim(),
            Email = email.Trim(),
            Phone = phone.Trim(),
            Role = UserRole.Patient,
            IsActive = true
        };

        store.Users.Add(user);
        return ServiceResult<User>.Ok(user, "Account created successfully. You can now sign in.");
    }

    public ServiceResult<User> UpdateProfile(int userId, string fullName, string email, string phone)
    {
        var user = store.Users.FirstOrDefault(u => u.Id == userId);
        if (user is null)
            return ServiceResult<User>.Fail("User not found.");

        user.FullName = fullName.Trim();
        user.Email = email.Trim();
        user.Phone = phone.Trim();

        if (SessionManager.CurrentUser?.Id == user.Id)
            SessionManager.SetCurrentUser(user);

        return ServiceResult<User>.Ok(user, "Profile updated successfully.");
    }

    public ServiceResult ChangePassword(int userId, string currentPassword, string newPassword)
    {
        var user = store.Users.FirstOrDefault(u => u.Id == userId);
        if (user is null)
            return ServiceResult.Fail("User not found.");

        if (user.PasswordHash != $"mock:{currentPassword}")
            return ServiceResult.Fail("Current password is incorrect.");

        user.PasswordHash = $"mock:{newPassword}";
        return ServiceResult.Ok("Password updated successfully.");
    }

    public void Logout() => SessionManager.Clear();
}
