using FridgeDisplay.Models;

namespace FridgeDisplay.Repositories
{
    public interface IAdminRepo
    {
        public Admin? GetByUserName(string userName);
        public Admin Add(Admin admin);
        public void Update(Admin admin);
    }
}