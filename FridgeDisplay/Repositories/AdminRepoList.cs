using FridgeDisplay.Models;
using Microsoft.AspNetCore.Identity;

namespace FridgeDisplay.Repositories
{
    public class AdminRepoList : IAdminRepo
    {
        private readonly List<Admin> _admins = new List<Admin>();
        private int _nextId = 1;

        public AdminRepoList(bool includesTestData = false)
        {
            if (includesTestData)
            {
                // Testdata: kun til tests, aldrig et rigtigt password
                Admin admin = new Admin { UserName = "admin" };
                PasswordHasher<Admin> hasher = new PasswordHasher<Admin>();
                admin.PasswordHash = hasher.HashPassword(admin, "Test1234!");
                Add(admin);
            }
        }

        public Admin? GetByUserName(string userName)
        {
            return _admins.FirstOrDefault(a => a.UserName == userName);
        }

        public Admin Add(Admin admin)
        {
            admin.Id = _nextId++;
            _admins.Add(admin);
            return admin;
        }

        public void Update(Admin admin)
        {
            Admin? existing = _admins.FirstOrDefault(a => a.Id == admin.Id);
            if (existing != null)
            {
                existing.UserName = admin.UserName;
                existing.PasswordHash = admin.PasswordHash;
            }
        }
    }
}