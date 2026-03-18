using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Volley_Hub.DB;

namespace Volley_Hub.Services
{
    public class ParticipantsCounterService
    {
        private static readonly Dictionary<int, int> _countCache = new Dictionary<int, int>();
        private static readonly object _cacheLock = new object();

        public static async Task<int> GetParticipantsCountAsync(int advertId)
        {
            // Проверяем кэш
            lock (_cacheLock)
            {
                if (_countCache.ContainsKey(advertId))
                {
                    return _countCache[advertId];
                }
            }

            // Загружаем из БД
            using (var context = new AppDbContext())
            using (var repo = new AdvertParticipantRepository(context))
            {
                try
                {
                    var count = await repo.GetParticipantsCountByAdvertIdAsync(advertId);

                    // Обновляем кэш
                    lock (_cacheLock)
                    {
                        _countCache[advertId] = count;
                    }

                    return count;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Ошибка получения счетчика для advert {advertId}: {ex.Message}");
                    return 0;
                }
            }
        }

        public static void UpdateCache(int advertId, int count)
        {
            lock (_cacheLock)
            {
                _countCache[advertId] = count;
            }
        }

        public static void ClearCache(int advertId)
        {
            lock (_cacheLock)
            {
                if (_countCache.ContainsKey(advertId))
                {
                    _countCache.Remove(advertId);
                }
            }
        }

        public static void ClearAllCache()
        {
            lock (_cacheLock)
            {
                _countCache.Clear();
            }
        }
    }
}