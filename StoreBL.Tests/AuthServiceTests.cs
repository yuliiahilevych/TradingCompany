using Moq;
using NUnit.Framework;
using StoreBL.Exceptions;
using StoreBL.Users;
using StoreDAL.EF.Interfaces;
using StoreDTO;

namespace StoreBL.Tests
{
    [TestFixture]
    public class AuthServiceTests
    {
        private Mock<IUserDAL> _userDal = null!;
        private Mock<IPasswordHasher> _hasher = null!;
        private Mock<IUserSession> _session = null!;
        private AuthService _service = null!;

        private UserDTO _manager = null!;

        [SetUp]
        public void SetUp()
        {
            _userDal = new Mock<IUserDAL>();
            _hasher = new Mock<IPasswordHasher>();
            _session = new Mock<IUserSession>();

            _manager = new UserDTO
            {
                UserId = 1,
                Login = "manager",
                PasswordSalt = Guid.NewGuid(),
                PasswordHash = new byte[32],
                RoleName = Roles.ProductManager,
                IsActive = true
            };
            _userDal.Setup(d => d.GetByLogin("manager")).Returns(_manager);
            _hasher.Setup(h => h.Verify("manager123", _manager.PasswordSalt, _manager.PasswordHash)).Returns(true);

            _service = new AuthService(_userDal.Object, _hasher.Object, _session.Object);
        }

        [Test]
        public void Login_CorrectPassword_SignsInAndReturnsTrue()
        {
            var result = _service.Login("manager", "manager123");

            Assert.That(result, Is.True);
            _session.Verify(s => s.SignIn(_manager), Times.Once);
        }

        [Test]
        public void Login_TrimsLoginBeforeSearch()
        {
            var result = _service.Login("  manager  ", "manager123");

            Assert.That(result, Is.True);
            _userDal.Verify(d => d.GetByLogin("manager"), Times.Once);  
        }

        [Test]
        public void Login_WrongPassword_ReturnsFalseAndDoesNotSignIn()
        {
            var result = _service.Login("manager", "wrong");

            Assert.That(result, Is.False);
            _session.Verify(s => s.SignIn(It.IsAny<UserDTO>()), Times.Never);
        }

        [Test]
        public void Login_UnknownLogin_ReturnsFalseButStillHashes()
        {
            var result = _service.Login("nobody", "manager123");

            Assert.That(result, Is.False);
            _hasher.Verify(h => h.Hash("manager123", Guid.Empty), Times.Once);
            _session.Verify(s => s.SignIn(It.IsAny<UserDTO>()), Times.Never);
        }

        [Test]
        public void Login_InactiveUser_ReturnsFalse()
        {
            _manager.IsActive = false;

            var result = _service.Login("manager", "manager123");

            Assert.That(result, Is.False);
            _session.Verify(s => s.SignIn(It.IsAny<UserDTO>()), Times.Never);
        }

        [TestCase("", "manager123")]
        [TestCase("   ", "manager123")]
        [TestCase("manager", "")]
        public void Login_EmptyLoginOrPassword_ReturnsFalseAndDoesNotCallDal(string login, string password)
        {
            var result = _service.Login(login, password);

            Assert.That(result, Is.False);
            _userDal.Verify(d => d.GetByLogin(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public void Logout_SignsOut()
        {
            _service.Logout();

            _session.Verify(s => s.SignOut(), Times.Once);
        }

        // ----- Методи для вебзастосунку: сервіс створюється без сесії -----

        private AuthService CreateWebService()
        {
            _userDal.Setup(d => d.GetByLoginAsync("manager", It.IsAny<CancellationToken>())).ReturnsAsync(_manager);
            _userDal.Setup(d => d.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(_manager);
            _userDal.Setup(d => d.GetRoleIdByNameAsync(Roles.Seller, It.IsAny<CancellationToken>())).ReturnsAsync(2);
            _userDal.Setup(d => d.CreateAsync(It.IsAny<UserDTO>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserDTO { UserId = 7 });
            _userDal.Setup(d => d.UpdateAsync(It.IsAny<UserDTO>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            return new AuthService(_userDal.Object, _hasher.Object);
        }

        [Test]
        public void Login_WithoutSession_ThrowsInvalidOperation()
        {
            Assert.Throws<InvalidOperationException>(() => CreateWebService().Login("manager", "manager123"));
        }

        [Test]
        public async Task ValidateCredentialsAsync_CorrectPassword_ReturnsUserWithoutSession()
        {
            var user = await CreateWebService().ValidateCredentialsAsync(" manager ", "manager123");

            Assert.That(user, Is.Not.Null);
            Assert.That(user!.UserId, Is.EqualTo(1));
            Assert.That(user.RoleName, Is.EqualTo(Roles.ProductManager));
        }

        [Test]
        public async Task ValidateCredentialsAsync_WrongPassword_ReturnsNull()
        {
            Assert.That(await CreateWebService().ValidateCredentialsAsync("manager", "wrong"), Is.Null);
        }

        [Test]
        public async Task ValidateCredentialsAsync_UnknownLogin_ReturnsNullButStillHashes()
        {
            Assert.That(await CreateWebService().ValidateCredentialsAsync("nobody", "manager123"), Is.Null);
            _hasher.Verify(h => h.Hash("manager123", Guid.Empty), Times.Once);
        }

        [Test]
        public async Task ValidateCredentialsAsync_InactiveUser_ReturnsNull()
        {
            _manager.IsActive = false;

            Assert.That(await CreateWebService().ValidateCredentialsAsync("manager", "manager123"), Is.Null);
        }

        [Test]
        public async Task CreateUserAsync_Valid_SavesUserWithRoleAndHash()
        {
            var hash = new byte[] { 1, 2, 3 };
            _hasher.Setup(h => h.Hash("secret1", It.IsAny<Guid>())).Returns(hash);

            var id = await CreateWebService().CreateUserAsync(" seller ", "secret1", Roles.Seller);

            Assert.That(id, Is.EqualTo(7));
            _userDal.Verify(d => d.CreateAsync(
                It.Is<UserDTO>(u => u.Login == "seller" && u.RoleId == 2 && u.IsActive && u.PasswordHash == hash),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [TestCase("manager", "secret1")]
        [TestCase("seller", "123")]
        public void CreateUserAsync_DuplicateOrShortPassword_ThrowsAndDoesNotCallDal(string login, string password)
        {
            Assert.ThrowsAsync<BusinessRuleException>(
                () => CreateWebService().CreateUserAsync(login, password, Roles.Seller));

            _userDal.Verify(d => d.CreateAsync(It.IsAny<UserDTO>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task ChangePasswordAsync_CorrectCurrentPassword_SavesNewSalt()
        {
            var oldSalt = _manager.PasswordSalt;

            var changed = await CreateWebService().ChangePasswordAsync(1, "manager123", "newSecret");

            Assert.That(changed, Is.True);
            _userDal.Verify(d => d.UpdateAsync(It.Is<UserDTO>(u => u.PasswordSalt != oldSalt), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void ChangePasswordAsync_WrongCurrentPassword_ThrowsAndDoesNotSave()
        {
            Assert.ThrowsAsync<BusinessRuleException>(
                () => CreateWebService().ChangePasswordAsync(1, "wrong", "newSecret"));

            _userDal.Verify(d => d.UpdateAsync(It.IsAny<UserDTO>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
