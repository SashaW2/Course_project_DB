using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using Volley_Hub.Services;

namespace Volley_Hub.DB
{
    public class AdvertRepository : IDisposable
    {
        private readonly AppDbContext _context;

        public AdvertRepository(AppDbContext context)
        {
            _context = context;
        }

        public AppDbContext GetContext()
        {
            return _context;
        }

        public async Task AddAsync(Advert advert)
        {
            using (var command = _context.Database.Connection.CreateCommand())
            {
                command.CommandText = @"
                    BEGIN 
                        AdvertOperations.CreateAdvert(
                            :address, :eventDate, :startTime, :endTime, 
                            :gameLevel, :cost, :peopleCount, :description, 
                            :userId, :advertId
                        ); 
                    END;";

                command.Parameters.Add(new OracleParameter("address", advert.Address));
                command.Parameters.Add(new OracleParameter("eventDate", advert.EventDate));
                command.Parameters.Add(new OracleParameter("startTime", advert.StartTime));
                command.Parameters.Add(new OracleParameter("endTime", advert.EndTime));
                command.Parameters.Add(new OracleParameter("gameLevel", (int)advert.GameLevel));
                command.Parameters.Add(new OracleParameter("cost", advert.Cost));
                command.Parameters.Add(new OracleParameter("peopleCount", advert.PeopleCount));
                command.Parameters.Add(new OracleParameter("description",
                    string.IsNullOrEmpty(advert.Description) ? DBNull.Value : (object)advert.Description));
                command.Parameters.Add(new OracleParameter("userId", advert.UserId));

                var advertIdParam = new OracleParameter("advertId", OracleDbType.Decimal)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(advertIdParam);

                await command.Connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                advert.Id = Convert.ToInt32(advertIdParam.Value.ToString());
            }
        }

        // В классе AdvertRepository добавьте:
        public async Task DeleteAsync(int id)
        {
            // Для обратной совместимости вызываем метод с userId = 0
            await DeleteAsync(id, 0);
        }

        public async Task DeleteAsync(int id, int userId)
        {
            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "BEGIN AdvertOperations.DeleteAdvert(:advertId, :userId); END;";

                command.Parameters.Add(new OracleParameter("advertId", OracleDbType.Int32)
                {
                    Value = id
                });

                command.Parameters.Add(new OracleParameter("userId", OracleDbType.Int32)
                {
                    Value = userId
                });

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();
            }
        }

        public async Task UpdateAsync(Advert advert)
        {
            using (var command = _context.Database.Connection.CreateCommand())
            {
                command.CommandText = @"
                    BEGIN 
                        AdvertOperations.UpdateAdvert(
                            :advertId, :address, :eventDate, :startTime, :endTime, 
                            :gameLevel, :cost, :peopleCount, :description, :userId
                        ); 
                    END;";

                command.Parameters.Add(new OracleParameter("advertId", advert.Id));
                command.Parameters.Add(new OracleParameter("address", advert.Address));
                command.Parameters.Add(new OracleParameter("eventDate", advert.EventDate));
                command.Parameters.Add(new OracleParameter("startTime", advert.StartTime));
                command.Parameters.Add(new OracleParameter("endTime", advert.EndTime));
                command.Parameters.Add(new OracleParameter("gameLevel", (int)advert.GameLevel));
                command.Parameters.Add(new OracleParameter("cost", advert.Cost));
                command.Parameters.Add(new OracleParameter("peopleCount", advert.PeopleCount));
                command.Parameters.Add(new OracleParameter("description",
                    string.IsNullOrEmpty(advert.Description) ? DBNull.Value : (object)advert.Description));
                command.Parameters.Add(new OracleParameter("userId", advert.UserId));

                if (command.Connection.State != ConnectionState.Open)
                    await command.Connection.OpenAsync();

                await command.ExecuteNonQueryAsync();
            }
        }

        public async Task<Advert> GetByIdAsync(int id)
        {
            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
            DECLARE
                v_advert AdvertOperations.AdvertRecord;
            BEGIN
                AdvertOperations.GetAdvertById(:advertId, v_advert);
                
                OPEN :cursor FOR 
                SELECT 
                    v_advert.Id, v_advert.Address, v_advert.EventDate, 
                    v_advert.StartTime, v_advert.EndTime, v_advert.GameLevel,
                    v_advert.Cost, v_advert.PeopleCount, v_advert.Description,
                    v_advert.UserId, v_advert.CreatedDate,
                    v_advert.TwoHourNotificationSent, v_advert.Status
                FROM DUAL;
            END;";

                command.Parameters.Add(new OracleParameter("advertId", id));
                var cursorParam = new OracleParameter("cursor", OracleDbType.RefCursor)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(cursorParam);

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                var reader = ((OracleRefCursor)cursorParam.Value).GetDataReader();
                if (await reader.ReadAsync())
                {
                    return new Advert
                    {
                        Id = reader.GetInt32(0),
                        Address = reader.GetString(1),
                        EventDate = reader.GetDateTime(2),
                        StartTime = reader.GetDateTime(3),
                        EndTime = reader.GetDateTime(4),
                        GameLevel = (GameLevel)reader.GetInt32(5),
                        Cost = reader.GetDecimal(6),
                        PeopleCount = reader.GetInt32(7),
                        Description = reader.IsDBNull(8) ? null : reader.GetString(8),
                        UserId = reader.GetInt32(9),
                        CreatedDate = reader.GetDateTime(10),
                        TwoHourNotificationSent = reader.GetInt32(11) == 1,
                        Status = reader.GetInt32(12)
                    };
                }
                return null;
            }
        }

        public async Task<IEnumerable<Advert>> GetAllAsync()
        {
            var adverts = new List<Advert>();

            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                // Правильный вызов PIPELINED функции
                command.CommandText = @"
            SELECT * FROM TABLE(AdvertOperations.GetAdvertsByUser(NULL))";

                await connection.OpenAsync();

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        adverts.Add(new Advert
                        {
                            Id = reader.GetInt32(0),
                            Address = reader.GetString(1),
                            EventDate = reader.GetDateTime(2),
                            StartTime = reader.GetDateTime(3),
                            EndTime = reader.GetDateTime(4),
                            GameLevel = (GameLevel)reader.GetInt32(5),
                            Cost = reader.GetDecimal(6),
                            PeopleCount = reader.GetInt32(7),
                            Description = reader.IsDBNull(8) ? null : reader.GetString(8),
                            UserId = reader.GetInt32(9),
                            CreatedDate = reader.GetDateTime(10),
                            TwoHourNotificationSent = reader.GetInt32(11) == 1,
                            Status = reader.GetInt32(12)
                        });
                    }
                }
            }
            return adverts;
        }

        public async Task<IEnumerable<Advert>> GetByUserIdAsync(int userId)
        {
            var adverts = new List<Advert>();

            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
            SELECT * FROM TABLE(AdvertOperations.GetAdvertsByUser(:userId))
            ORDER BY EventDate, StartTime";

                command.Parameters.Add(new OracleParameter("userId", userId));

                await connection.OpenAsync();

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        adverts.Add(new Advert
                        {
                            Id = reader.GetInt32(0),
                            Address = reader.GetString(1),
                            EventDate = reader.GetDateTime(2),
                            StartTime = reader.GetDateTime(3),
                            EndTime = reader.GetDateTime(4),
                            GameLevel = (GameLevel)reader.GetInt32(5),
                            Cost = reader.GetDecimal(6),
                            PeopleCount = reader.GetInt32(7),
                            Description = reader.IsDBNull(8) ? null : reader.GetString(8),
                            UserId = reader.GetInt32(9),
                            CreatedDate = reader.GetDateTime(10),
                            TwoHourNotificationSent = reader.GetInt32(11) == 1,
                            Status = reader.GetInt32(12)
                        });
                    }
                }
            }
            return adverts;
        }

        public async Task<IEnumerable<Advert>> SearchAdvertsAsync(string street = null,
            DateTime? date = null, DateTime? startTime = null, DateTime? endTime = null,
            List<GameLevel> gameLevels = null, decimal? minPrice = null, decimal? maxPrice = null)
        {
            var adverts = new List<Advert>();

            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                var gameLevelsStr = gameLevels != null && gameLevels.Any()
                    ? string.Join(",", gameLevels.Select(g => (int)g))
                    : null;

                // ВРЕМЕННО: Не передаем время вообще, только дату и другие параметры
                command.CommandText = @"
            SELECT * FROM TABLE(AdvertOperations.SearchAdverts(
                :p_street, :p_search_date, NULL, NULL, 
                :p_game_levels, :p_min_price, :p_max_price
            ))";

                command.Parameters.Add(new OracleParameter("p_street",
                    string.IsNullOrEmpty(street) ? DBNull.Value : (object)street));

                if (date.HasValue)
                {
                    command.Parameters.Add(new OracleParameter("p_search_date",
                        OracleDbType.Date)).Value = date.Value.Date;
                }
                else
                {
                    command.Parameters.Add(new OracleParameter("p_search_date", DBNull.Value));
                }

                command.Parameters.Add(new OracleParameter("p_game_levels",
                    string.IsNullOrEmpty(gameLevelsStr) ? DBNull.Value : (object)gameLevelsStr));

                command.Parameters.Add(new OracleParameter("p_min_price",
                    minPrice.HasValue ? (object)minPrice.Value : DBNull.Value));

                command.Parameters.Add(new OracleParameter("p_max_price",
                    maxPrice.HasValue ? (object)maxPrice.Value : DBNull.Value));

                await connection.OpenAsync();

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        adverts.Add(new Advert
                        {
                            Id = reader.GetInt32(0),
                            Address = reader.GetString(1),
                            EventDate = reader.GetDateTime(2),
                            StartTime = reader.GetDateTime(3),
                            EndTime = reader.GetDateTime(4),
                            GameLevel = (GameLevel)reader.GetInt32(5),
                            Cost = reader.GetDecimal(6),
                            PeopleCount = reader.GetInt32(7),
                            Description = reader.IsDBNull(8) ? null : reader.GetString(8),
                            UserId = reader.GetInt32(9),
                            CreatedDate = reader.GetDateTime(10),
                            TwoHourNotificationSent = reader.GetInt32(11) == 1,
                            Status = reader.GetInt32(12)
                        });
                    }
                }
            }

            // ПОСЛЕ получения можно отфильтровать по времени в C#
            if (startTime.HasValue)
            {
                adverts = adverts.Where(a => a.StartTime.TimeOfDay >= startTime.Value.TimeOfDay).ToList();
            }

            if (endTime.HasValue)
            {
                adverts = adverts.Where(a => a.EndTime.TimeOfDay <= endTime.Value.TimeOfDay).ToList();
            }

            return adverts;
        }

        public async Task<IEnumerable<Advert>> GetFilteredAdvertsAsync(FilterParameters filters, User currentUser, string userAddress)
        {
            DateTime? startTimeParam = filters.StartTime.HasValue
                ? new DateTime(1900, 1, 1).Add(filters.StartTime.Value)
                : (DateTime?)null;

            DateTime? endTimeParam = filters.EndTime.HasValue
                ? new DateTime(1900, 1, 1).Add(filters.EndTime.Value)
                : (DateTime?)null;

            // Сначала получаем отфильтрованные объявления
            var adverts = await SearchAdvertsAsync(
                filters.Street,
                filters.SelectedDate,
                filters.StartTime.HasValue ? DateTime.Today.Add(filters.StartTime.Value) : (DateTime?)null,
                filters.EndTime.HasValue ? DateTime.Today.Add(filters.EndTime.Value) : (DateTime?)null,
                filters.SelectedLevels?.ToList(),
                filters.MinPrice,
                filters.MaxPrice
            );

            // Если нужно искать ближайшие локации
            if (filters.UseNearestLocations && currentUser != null && !string.IsNullOrEmpty(userAddress))
            {
                var locationService = new YandexLocationService();
                var nearestAdverts = await locationService.GetTopNearestLocationsAsync(
                    adverts.ToList(), currentUser, userAddress, 1);
                return nearestAdverts.ToList();
            }

            return adverts.ToList();
        }

        public async Task<IEnumerable<Advert>> FilterByLevelAsync(GameLevel level)
        {
            return (await GetAllAsync()).Where(a => a.GameLevel == level);
        }

        public async Task<IEnumerable<Advert>> SearchByAddressAsync(string term)
        {
            return (await GetAllAsync()).Where(a => a.Address.Contains(term));
        }

        public async Task<IEnumerable<Advert>> SortByDateAsync()
        {
            return (await GetAllAsync()).OrderBy(a => a.EventDate).ThenBy(a => a.StartTime);
        }

        public async Task UpdateParticipantsAsync(int advertId, int delta)
        {
            // Устаревший метод, оставляем для совместимости
            await Task.CompletedTask;
        }

        public async Task UpdateSubscribersAsync(int advertId, int delta)
        {
            // Устаревший метод, оставляем для совместимости
            await Task.CompletedTask;
        }

        public async Task<IEnumerable<Advert>> GetAdvertsAsync(Expression<Func<Advert, bool>> predicate)
        {
            var allAdverts = await GetAllAsync();
            return allAdverts.Where(predicate.Compile());
        }

        public async Task<bool> IsUserParticipantAsync(int advertId, int userId)
        {
            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
            DECLARE
                v_is_participant BOOLEAN;
            BEGIN
                v_is_participant := ParticipationOperations.IsUserParticipant(:advertId, :userId);
                :result := CASE WHEN v_is_participant THEN 1 ELSE 0 END;
            END;";

                command.Parameters.Add(new OracleParameter("advertId", OracleDbType.Int32));
                command.Parameters["advertId"].Value = advertId;

                command.Parameters.Add(new OracleParameter("userId", OracleDbType.Int32));
                command.Parameters["userId"].Value = userId;

                var resultParam = new OracleParameter("result", OracleDbType.Decimal)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(resultParam);

                if (command.Connection.State != ConnectionState.Open)
                    await command.Connection.OpenAsync();

                await command.ExecuteNonQueryAsync();

                return Convert.ToInt32(resultParam.Value.ToString()) == 1;
            }
        }

        public async Task<int> GetParticipantsCountAsync(int advertId)
        {
            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
            DECLARE
                v_count NUMBER;
            BEGIN
                v_count := AdvertOperations.GetParticipantsCount(:advertId);
                :result := v_count;
            END;";

                command.Parameters.Add(new OracleParameter("advertId", OracleDbType.Int32));
                command.Parameters["advertId"].Value = advertId;

                var resultParam = new OracleParameter("result", OracleDbType.Decimal)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(resultParam);

                if (command.Connection.State != ConnectionState.Open)
                    await command.Connection.OpenAsync();

                await command.ExecuteNonQueryAsync();

                return Convert.ToInt32(resultParam.Value.ToString());
            }
        }

        public void Dispose()
        {
            _context?.Dispose();
        }
    }
}