using FridgeDisplay.Repositories;

namespace FridgeDisplay.Services
{
    public static class AdminSeeder
    {
        public static void Seed(IAdminRepo adminRepo, LoginService loginService, IConfiguration configuration)
        {
            if (adminRepo.GetByUserName("admin") != null)
            {
                return;
            }

            string? adminPassword = configuration["AdminPassword"];

            if (string.IsNullOrEmpty(adminPassword))
            {
                return;
            }

            loginService.CreateAdmin("admin", adminPassword);
        }
    }
}