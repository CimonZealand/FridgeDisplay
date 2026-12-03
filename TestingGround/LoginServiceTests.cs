using FridgeDisplay.Models;
using FridgeDisplay.Repositories;
using FridgeDisplay.Services;

namespace TestingGround.TestServices
{
    public class LoginServiceTests
    {
        private readonly LoginService _loginService;

        public LoginServiceTests()
        {
            IAdminRepo repo = new AdminRepoList(includesTestData: true); // admin / Test1234!
            _loginService = new LoginService(repo);
        }

        [Fact]
        public void Login_WithCorrectPassword_ReturnsAdmin()
        {
            Admin? result = _loginService.Login("admin", "Test1234!");

            Assert.NotNull(result);
        }

        [Fact]
        public void Login_WithWrongPassword_ReturnsNull()
        {
            Admin? result = _loginService.Login("admin", "ForkertPassword");

            Assert.Null(result);
        }

        [Fact]
        public void Login_WithUnknownUserName_ReturnsNull()
        {
            Admin? result = _loginService.Login("findesikke", "Test1234!");

            Assert.Null(result);
        }

        [Fact]
        public void ChangePassword_OnlyNewPasswordWorksAfterwards()
        {
            bool changed = _loginService.ChangePassword("admin", "Test1234!", "NytPassword123");

            Assert.True(changed);
            Assert.Null(_loginService.Login("admin", "Test1234!"));
            Assert.NotNull(_loginService.Login("admin", "NytPassword123"));
        }

        [Fact]
        public void ChangePassword_WithWrongOldPassword_ReturnsFalse()
        {
            bool changed = _loginService.ChangePassword("admin", "ForkertPassword", "NytPassword123");

            Assert.False(changed);
        }


        [Fact]
        public void CreateAdmin_ThenLoginWithSamePassword_ReturnsAdmin()
        {
            // Arrange
            IAdminRepo emptyRepo = new AdminRepoList();
            LoginService loginService = new LoginService(emptyRepo);

            // Act
            loginService.CreateAdmin("chef", "MitPassword123");
            Admin? result = loginService.Login("chef", "MitPassword123");

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual("MitPassword123", result.PasswordHash); // passwordet er hashet, ikke gemt som tekst
        }
    }
}