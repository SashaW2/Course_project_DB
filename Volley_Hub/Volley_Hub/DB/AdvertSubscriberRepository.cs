using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using Volley_Hub.DB;

namespace Volley_Hub.Services
{
    public class AdvertSubscriberRepository : IDisposable
    {
        private readonly AppDbContext _context;
        private bool _disposed = false;

        public AdvertSubscriberRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<AdvertSubscriber>> GetSubscribersByAdvertIdAsync(int advertId)
        {
            var subscribers = new List<AdvertSubscriber>();

            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
                    DECLARE
                        v_cursor SYS_REFCURSOR;
                    BEGIN
                        AdvertOperations.GetAdvertSubscribers(:advertId, v_cursor);
                        :result := v_cursor;
                    END;";

                command.Parameters.Add(new OracleParameter("advertId", OracleDbType.Int32)
                {
                    Value = advertId
                });

                var cursorParam = new OracleParameter("result", OracleDbType.RefCursor)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(cursorParam);

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                var cursor = (OracleRefCursor)cursorParam.Value;
                using (var reader = cursor.GetDataReader())
                {
                    while (await reader.ReadAsync())
                    {
                        subscribers.Add(new AdvertSubscriber
                        {
                            Id = reader.GetInt32(0),
                            AdvertId = reader.GetInt32(1),
                            UserId = reader.GetInt32(2),
                            SubscribedDate = reader.GetDateTime(3)
                        });
                    }
                }
            }
            return subscribers;
        }

        public async Task<bool> IsUserSubscribedAsync(int advertId, int userId)
        {
            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
            DECLARE
                v_is_subscribed BOOLEAN;
            BEGIN
                v_is_subscribed := ParticipationOperations.IsUserSubscribed(:advertId, :userId);
                :result := CASE WHEN v_is_subscribed THEN 1 ELSE 0 END;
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

        public async Task<AdvertSubscriber> AddSubscriberAsync(int advertId, int userId)
        {
            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                // ВАЖНО: Используем анонимный PL/SQL блок с правильным синтаксисом
                command.CommandText = @"
            DECLARE
                v_advert_id NUMBER := :advertId;
                v_user_id NUMBER := :userId;
            BEGIN
                ParticipationOperations.SubscribeToAdvert(v_advert_id, v_user_id);
            END;";

                // Правильное создание параметров с явным указанием типа
                command.Parameters.Add(new OracleParameter("advertId", OracleDbType.Int32)
                {
                    Value = advertId,
                    Direction = ParameterDirection.Input
                });

                command.Parameters.Add(new OracleParameter("userId", OracleDbType.Int32)
                {
                    Value = userId,
                    Direction = ParameterDirection.Input
                });

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                return new AdvertSubscriber
                {
                    AdvertId = advertId,
                    UserId = userId,
                    SubscribedDate = DateTime.Now
                };
            }
        }

        public async Task RemoveSubscriberAsync(int advertId, int userId)
        {
            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "BEGIN ParticipationOperations.UnsubscribeFromAdvert(:advertId, :userId); END;";

                // Используем правильный синтаксис для параметров
                command.Parameters.Add("advertId", OracleDbType.Int32).Value = advertId;
                command.Parameters.Add("userId", OracleDbType.Int32).Value = userId;

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();
            }
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    // _context не освобождаем здесь, т.к. он создан извне
                }
                _disposed = true;
            }
        }

        public async Task<IEnumerable<AdvertSubscriber>> GetAdvertSubscribersAsync(int advertId)
        {
            var subscribers = new List<AdvertSubscriber>();

            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
            DECLARE
                v_cursor SYS_REFCURSOR;
            BEGIN
                AdvertOperations.GetAdvertSubscribers(:advertId, v_cursor);
                :cursor := v_cursor;
            END;";

                command.Parameters.Add(new OracleParameter("advertId", OracleDbType.Int32));
                command.Parameters["advertId"].Value = advertId;

                var cursorParam = new OracleParameter("cursor", OracleDbType.RefCursor)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(cursorParam);

                if (command.Connection.State != ConnectionState.Open)
                    await command.Connection.OpenAsync();

                await command.ExecuteNonQueryAsync();

                var reader = ((OracleRefCursor)cursorParam.Value).GetDataReader();
                while (await reader.ReadAsync())
                {
                    subscribers.Add(new AdvertSubscriber
                    {
                        Id = reader.GetInt32(0),
                        AdvertId = reader.GetInt32(1),
                        UserId = reader.GetInt32(2),
                        SubscribedDate = reader.GetDateTime(3)
                    });
                }
            }
            return subscribers;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
    }
}