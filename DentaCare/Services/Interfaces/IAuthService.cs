using DentaCare.Models;

namespace DentaCare.Services.Interfaces;

public interface IAuthService
{
    bool IsUsernameAvailable(string username);
    ServiceResult<User> Login(string username, string password);
    ServiceResult<User> RegisterPatient(string username, string password, string fullName, string email, string phone);
    ServiceResult<User> UpdateProfile(int userId, string fullName, string email, string phone);
    ServiceResult ChangePassword(int userId, string currentPassword, string newPassword);
    void Logout();
}
