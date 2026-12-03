using StoreDTO;

namespace StoreBL.Users
{
    public interface IAuthService
    {
        bool Login(string login, string password);
        void Logout();
        int CreateUser(string login, string password, string roleName); // Керування користувачами ( консоль)
        bool ChangePassword(int userId, string newPassword);

        Task<UserDTO?> ValidateCredentialsAsync(string login, string password, CancellationToken cancellationToken = default);
        Task<int> CreateUserAsync(string login, string password, string roleName, CancellationToken cancellationToken = default);
        Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword, CancellationToken cancellationToken = default);
    }
}