using FridgeAid.Api.Data;
using FridgeDisplay.Models;

namespace FridgeDisplay.Repositories
{
    public class AdminRepoDB : IAdminRepo
    {
        private readonly FridgeAidDbContext _context;

        public AdminRepoDB(FridgeAidDbContext context)
        {
            _context = context;
        }

        public Admin? GetByUserName(string userName)
        {
            return _context.Admins.FirstOrDefault(a => a.UserName == userName);
        }

        public Admin Add(Admin admin)
        {
            _context.Admins.Add(admin);
            _context.SaveChanges();
            return admin;
        }

        public void Update(Admin admin)
        {
            _context.Admins.Update(admin);
            _context.SaveChanges();
        }
    }
}