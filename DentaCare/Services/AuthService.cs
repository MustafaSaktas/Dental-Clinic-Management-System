using DentaCare.Helpers;
using DentaCare.Models;
using DentaCare.Repositories;
using DentaCare.Services.Interfaces;
using Microsoft.Data.Sqlite;

namespace DentaCare.Services;

public class AuthService(UserRepository users) : IAuthService
{
    private const string DatabaseError = "Unable to access account data. Please try again.";
    private const string InvalidLogin = "Invalid username or password.";
    private const string InvalidPassword = "Password must contain at least 4 characters and cannot be blank.";

    public bool IsUsernameAvailable(string username)
    {
        try
        {
            return ValidationHelper.IsValidUsername(username) && users.IsUsernameAvailable(username);
        }
        catch (SqliteException)
        {
            return false;
        }
    }

    public ServiceResult<User> Login(string username, string password)
    {
        SessionManager.Clear();
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return ServiceResult<User>.Fail(InvalidLogin);

        try
        {
            var user = users.GetByUsername(username);
            if (user is null || !user.IsActive || !PasswordHelper.VerifyPassword(password, user.PasswordHash))
                return ServiceResult<User>.Fail(InvalidLogin);

            return StartSession(user, "Login successful.");
        }
        catch (SqliteException)
        {
            return ServiceResult<User>.Fail(DatabaseError);
        }
    }

    public ServiceResult<User> RegisterPatient(string username, string password, string fullName, string email, string phone)
    {
        if (!ValidationHelper.IsValidUsername(username))
            return ServiceResult<User>.Fail("Use 3-20 letters, numbers, dots, underscores or hyphens.");
        if (string.IsNullOrWhiteSpace(password) || !ValidationHelper.IsValidPassword(password))
            return ServiceResult<User>.Fail(InvalidPassword);
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length < 3)
            return ServiceResult<User>.Fail("Full name must be at least 3 characters.");
        if (!ValidationHelper.IsValidEmail(email) || !ValidationHelper.IsValidPhone(phone))
            return ServiceResult<User>.Fail("Please check your email address and phone number.");

        var patient = new User
        {
            Username = username.Trim(),
            FullName = fullName.Trim(),
            Email = email.Trim(),
            Phone = phone?.Trim() ?? "",
            Role = UserRole.Patient,
            IsActive = true
        };

        try
        {
            patient.Id = users.Add(patient, password);
            return ServiceResult<User>.Ok(patient, "Account created successfully. You can now sign in.");
        }
        catch (SqliteException ex) when (ex.SqliteExtendedErrorCode == 2067)
        {
            // The unique constraint also covers simultaneous registrations.
            return ServiceResult<User>.Fail("This username is already taken. Please choose another one.");
        }
        catch (SqliteException)
        {
            return ServiceResult<User>.Fail(DatabaseError);
        }
    }

    public ServiceResult<User> UpdateProfile(int userId, string fullName, string email, string phone)
    {
        if (SessionManager.CurrentUser?.Id != userId)
            return ServiceResult<User>.Fail("Please sign in to your own account.");
        if (string.IsNullOrWhiteSpace(fullName) || !ValidationHelper.IsValidEmail(email) ||
            !ValidationHelper.IsValidPhone(phone))
            return ServiceResult<User>.Fail("Please check your profile details.");

        try
        {
            if (!users.UpdateProfile(userId, fullName, email, phone ?? ""))
                return ServiceResult<User>.Fail("Unable to update this account.");

            var user = users.GetById(userId);
            if (user is null || !user.IsActive)
                return ServiceResult<User>.Fail("Account unavailable.");

            return StartSession(user, "Profile updated successfully.");
        }
        catch (SqliteException)
        {
            return ServiceResult<User>.Fail(DatabaseError);
        }
    }

    public ServiceResult ChangePassword(int userId, string currentPassword, string newPassword)
    {
        if (SessionManager.CurrentUser?.Id != userId)
            return ServiceResult.Fail("Please sign in to your own account.");
        if (string.IsNullOrWhiteSpace(newPassword) || !ValidationHelper.IsValidPassword(newPassword))
            return ServiceResult.Fail(InvalidPassword);

        try
        {
            var user = users.GetById(userId);
            if (user is null || !user.IsActive || !PasswordHelper.VerifyPassword(currentPassword, user.PasswordHash))
                return ServiceResult.Fail("Current password is incorrect.");

            return users.UpdatePassword(userId, user.PasswordHash, newPassword)
                ? ServiceResult.Ok("Password updated successfully.")
                : ServiceResult.Fail("Unable to change password. Please try again.");
        }
        catch (SqliteException)
        {
            return ServiceResult.Fail(DatabaseError);
        }
    }

    private static ServiceResult<User> StartSession(User user, string message)
    {
        // Keep the stored hash out of the session and form results.
        user.PasswordHash = string.Empty;
        SessionManager.SetCurrentUser(user);
        return ServiceResult<User>.Ok(user, message);
    }

    public void Logout() => SessionManager.Clear();
}
