using FridgeDisplay.Models;
using FridgeDisplay.Repositories;
using Microsoft.AspNetCore.Identity;

namespace FridgeDisplay.Services
{
    public class LoginService
    {
        private readonly IAdminRepo _adminRepo;
        private readonly PasswordHasher<Admin> _hasher = new PasswordHasher<Admin>();

        public LoginService(IAdminRepo adminRepo)
        {
            _adminRepo = adminRepo;
        }

        public Admin? Login(string userName, string password)
        {
            Admin? admin = _adminRepo.GetByUserName(userName);

            if (admin == null)
            {
                return null;
            }

            PasswordVerificationResult result =
                _hasher.VerifyHashedPassword(admin, admin.PasswordHash, password);

            if (result == PasswordVerificationResult.Failed)
            {
                return null;
            }

            return admin;
        }

        public bool ChangePassword(string userName, string oldPassword, string newPassword)
        {
            Admin? admin = Login(userName, oldPassword);

            if (admin == null)
            {
                return false;
            }

            admin.PasswordHash = _hasher.HashPassword(admin, newPassword);
            _adminRepo.Update(admin);
            return true;
        }

        public Admin CreateAdmin(string userName, string password)
        {
            Admin admin = new Admin { UserName = userName };
            admin.PasswordHash = _hasher.HashPassword(admin, password);
            return _adminRepo.Add(admin);
        }
    }
}