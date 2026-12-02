using FridgeDisplay.Repositories;

namespace FridgeDisplay.Services
{
    public static class AdminSeeder
    {
        public static void Seed(IAdminRepo adminRepo, LoginService loginService, IConfiguration configuration, ILogger logger)
        {
            if (adminRepo.GetByUserName("admin") != null)
            {
                logger.LogInformation("Admin findes allerede. Seeding springes over.");
                return;
            }

            string? adminPassword = configuration["AdminPassword"];

            if (string.IsNullOrEmpty(adminPassword))
            {
                logger.LogWarning("Der er ikke oprettet en admin, så login vil ikke virke.");
                return;
            }

            loginService.CreateAdmin("admin", adminPassword);
            logger.LogInformation("Admin-bruger oprettet.");
        }
    }
}