using StoreBL.Exceptions;
using StoreDAL.EF.Interfaces;
using StoreDTO;

namespace StoreBL.Users
{
    public class AuthService : IAuthService
    {
        public const int LoginMaxLength = 50;
        public const int PasswordMinLength = 6;

        private readonly IUserDAL _userDal;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IUserSession? _userSession;

        public AuthService(IUserDAL userDal, IPasswordHasher passwordHasher, IUserSession? userSession = null)
        {
            _userDal = userDal;
            _passwordHasher = passwordHasher;
            _userSession = userSession;
        }

        public bool Login(string login, string password)
        {
            var session = GetSession();
            login = login?.Trim() ?? string.Empty;
            if (login.Length == 0 || string.IsNullOrEmpty(password))
            {
                return false;
            }

            var user = CheckPassword(_userDal.GetByLogin(login), password);
            if (user == null)
            {
                return false;
            }

            session.SignIn(user);
            return true;
        }

        public async Task<UserDTO?> ValidateCredentialsAsync(string login, string password, CancellationToken cancellationToken = default)
        {
            login = login?.Trim() ?? string.Empty;
            if (login.Length == 0 || string.IsNullOrEmpty(password))
            {
                return null;
            }

            var user = await _userDal.GetByLoginAsync(login, cancellationToken).ConfigureAwait(false);
            return CheckPassword(user, password);
        }

        public void Logout()
        {
            GetSession().SignOut();
        }

        public int CreateUser(string login, string password, string roleName)
        {
            login = login?.Trim() ?? string.Empty;
            var errors = new List<string>();

            if (login.Length == 0)
                errors.Add("Логін обов'язковий.");
            else if (login.Length > LoginMaxLength)
                errors.Add($"Логін не може бути довшим за {LoginMaxLength} символів.");
            else if (_userDal.GetByLogin(login) != null)
                errors.Add($"Користувач \"{login}\" вже існує.");

            ValidatePassword(password, errors);

            var roleId = _userDal.GetRoleIdByName(roleName);
            if (roleId == null)
                errors.Add($"Ролі \"{roleName}\" немає в базі.");

            if (errors.Count > 0)
                throw new BusinessRuleException(errors);

            var salt = Guid.NewGuid();
            return _userDal.Create(new UserDTO
            {
                Login = login,
                PasswordSalt = salt,
                PasswordHash = _passwordHasher.Hash(password, salt),
                RoleId = roleId!.Value,
                IsActive = true
            }).UserId;
        }

        public async Task<int> CreateUserAsync(string login, string password, string roleName, CancellationToken cancellationToken = default)
        {
            login = login?.Trim() ?? string.Empty;
            var errors = new List<string>();

            if (login.Length == 0)
                errors.Add("Логін обов'язковий.");
            else if (login.Length > LoginMaxLength)
                errors.Add($"Логін не може бути довшим за {LoginMaxLength} символів.");
            else if (await _userDal.GetByLoginAsync(login, cancellationToken).ConfigureAwait(false) != null)
                errors.Add($"Користувач \"{login}\" вже існує.");

            ValidatePassword(password, errors);

            var roleId = await _userDal.GetRoleIdByNameAsync(roleName, cancellationToken).ConfigureAwait(false);
            if (roleId == null)
                errors.Add($"Ролі \"{roleName}\" немає в базі.");

            if (errors.Count > 0)
                throw new BusinessRuleException(errors);

            var salt = Guid.NewGuid();
            var user = await _userDal.CreateAsync(new UserDTO
            {
                Login = login,
                PasswordSalt = salt,
                PasswordHash = _passwordHasher.Hash(password, salt),
                RoleId = roleId!.Value,
                IsActive = true
            }, cancellationToken).ConfigureAwait(false);
            return user.UserId;
        }

        public bool ChangePassword(int userId, string newPassword)
        {
            var user = _userDal.GetById(userId);
            if (user == null) return false;

            var errors = new List<string>();
            ValidatePassword(newPassword, errors);
            if (errors.Count > 0)
                throw new BusinessRuleException(errors);

            user.PasswordSalt = Guid.NewGuid();
            user.PasswordHash = _passwordHasher.Hash(newPassword, user.PasswordSalt);
            return _userDal.Update(user);
        }

        public async Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword,
                                                    CancellationToken cancellationToken = default)
        {
            var user = await _userDal.GetByIdAsync(userId, cancellationToken).ConfigureAwait(false);
            if (user == null) return false;

            // Хто сів за чужий комп'ютер з відкритою сесією, не змінить пароль без старого
            if (!_passwordHasher.Verify(currentPassword, user.PasswordSalt, user.PasswordHash))
            {
                throw new BusinessRuleException("Поточний пароль неправильний.");
            }

            var errors = new List<string>();
            ValidatePassword(newPassword, errors);
            if (errors.Count > 0)
                throw new BusinessRuleException(errors);

            user.PasswordSalt = Guid.NewGuid();
            user.PasswordHash = _passwordHasher.Hash(newPassword, user.PasswordSalt);
            return await _userDal.UpdateAsync(user, cancellationToken).ConfigureAwait(false);
        }

        private IUserSession GetSession()
        {
            return _userSession ?? throw new InvalidOperationException(
                "AuthService створено без сесії (IUserSession). У вебзастосунку користуйтеся ValidateCredentialsAsync.");
        }

        private UserDTO? CheckPassword(UserDTO? user, string password)
        {
            if (user == null)
            {
                // Рахуємо хеш і для неіснуючого логіна, щоб час відповіді не підказував, чи існує користувач
                _passwordHasher.Hash(password, Guid.Empty);
                return null;
            }

            if (!_passwordHasher.Verify(password, user.PasswordSalt, user.PasswordHash))
            {
                return null;
            }

            return user.IsActive ? user : null;
        }

        private static void ValidatePassword(string password, List<string> errors)
        {
            if (string.IsNullOrEmpty(password) || password.Length < PasswordMinLength)
                errors.Add($"Пароль має містити щонайменше {PasswordMinLength} символів.");
        }
    }
}