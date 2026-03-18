using System.Collections.Generic;
using System.Threading.Tasks;

namespace Volley_Hub.DB
{
    public interface INotificationRepository
    {
        Task AddAsync(Notification notification);
        Task DeleteAsync(int id, int userId);
        Task DeleteAsync(int id);
        Task UpdateAsync(Notification notification);
        Task<Notification> GetByIdAsync(int id);
        Task<IEnumerable<Notification>> GetAllAsync();
        Task<IEnumerable<Notification>> GetByUserIdAsync(int userId);
        Task AddRangeAsync(IEnumerable<Notification> notifications);
    }
}