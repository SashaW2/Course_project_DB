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
    public class AdvertParticipantRepository : IDisposable
    {
        private readonly AppDbContext _context;
        private bool _disposed = false;

        public AdvertParticipantRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<AdvertParticipant>> GetParticipantsByAdvertIdAsync(int advertId)
        {
            var participants = new List<AdvertParticipant>();

            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                // ИСПОЛЬЗУЕМ ПРОЦЕДУРУ С КУРСОРОМ
                command.CommandText = @"
            DECLARE
                v_cursor SYS_REFCURSOR;
            BEGIN
                AdvertOperations.GetAdvertParticipants(:advertId, v_cursor);
                :result := v_cursor;
            END;";

                command.Parameters.Add(new OracleParameter("advertId", advertId));

                var cursorParam = new OracleParameter("result", OracleDbType.RefCursor)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(cursorParam);

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                // Получаем курсор и читаем данные
                var cursor = (OracleRefCursor)cursorParam.Value;
                using (var reader = cursor.GetDataReader())
                {
                    while (await reader.ReadAsync())
                    {
                        participants.Add(new AdvertParticipant
                        {
                            Id = reader.GetInt32(0),
                            AdvertId = reader.GetInt32(1),
                            UserId = reader.GetInt32(2),
                            JoinStatus = reader.GetInt32(3),
                            JoinedDate = reader.GetDateTime(4)
                        });
                    }
                }
            }
            return participants.Where(p => p.JoinStatus == 1).ToList();
        }

        public async Task<int> GetParticipantsCountByAdvertIdAsync(int advertId)
        {
            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                // ИСПОЛЬЗУЕМ PL/SQL ФУНКЦИЮ
                command.CommandText = @"
            DECLARE
                v_count NUMBER;
            BEGIN
                v_count := AdvertOperations.GetParticipantsCount(:advertId);
                :result := v_count;
            END;";

                command.Parameters.Add(new OracleParameter("advertId", advertId));

                var resultParam = new OracleParameter("result", OracleDbType.Decimal)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(resultParam);

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                return Convert.ToInt32(resultParam.Value.ToString());
            }
        }

        public async Task<bool> IsUserParticipantAsync(int advertId, int userId)
        {
            using (var command = _context.Database.Connection.CreateCommand())
            {
                // Используем PL/SQL блок для обработки BOOLEAN результата
                command.CommandText = @"
            DECLARE
                v_result BOOLEAN;
                v_numeric_result NUMBER;
            BEGIN 
                v_result := ParticipationOperations.IsUserParticipant(:advertId, :userId); 
                
                -- Преобразуем BOOLEAN в NUMBER (1 или 0)
                IF v_result THEN
                    v_numeric_result := 1;
                ELSE
                    v_numeric_result := 0;
                END IF;
                
                :result := v_numeric_result;
            END;";

                command.Parameters.Add(new OracleParameter("advertId", advertId));
                command.Parameters.Add(new OracleParameter("userId", userId));
                var resultParam = new OracleParameter("result", OracleDbType.Decimal)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(resultParam);

                if (command.Connection.State != ConnectionState.Open)
                    await command.Connection.OpenAsync();

                await command.ExecuteNonQueryAsync();

                // Безопасное преобразование результата
                if (resultParam.Value == null || resultParam.Value == DBNull.Value)
                    return false;

                var resultString = resultParam.Value.ToString();
                return int.TryParse(resultString, out var resultInt) && resultInt == 1;
            }
        }

        public async Task<AdvertParticipant> AddParticipantAsync(int advertId, int userId)
        {
            using (var command = _context.Database.Connection.CreateCommand())
            {
                command.CommandText = "BEGIN ParticipationOperations.JoinAdvert(:advertId, :userId); END;";
                command.Parameters.Add(new OracleParameter("advertId", advertId));
                command.Parameters.Add(new OracleParameter("userId", userId));

                if (command.Connection.State != ConnectionState.Open)
                    await command.Connection.OpenAsync();

                await command.ExecuteNonQueryAsync();

                return new AdvertParticipant
                {
                    AdvertId = advertId,
                    UserId = userId,
                    JoinStatus = 1,
                    JoinedDate = DateTime.Now
                };
            }
        }

        public async Task RemoveParticipantAsync(int advertId, int userId)
        {
            using (var command = _context.Database.Connection.CreateCommand())
            {
                command.CommandText = "BEGIN ParticipationOperations.LeaveAdvert(:advertId, :userId); END;";
                command.Parameters.Add(new OracleParameter("advertId", advertId));
                command.Parameters.Add(new OracleParameter("userId", userId));

                if (command.Connection.State != ConnectionState.Open)
                    await command.Connection.OpenAsync();

                await command.ExecuteNonQueryAsync();
            }
        }

        public async Task<List<AdvertParticipant>> GetParticipantsByUserIdAsync(int userId)
        {
            var participants = new List<AdvertParticipant>();

            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                // Используем новую процедуру ParticipationOperations.GetParticipantsByUserId
                command.CommandText = @"
            DECLARE
                v_cursor SYS_REFCURSOR;
            BEGIN
                ParticipationOperations.GetParticipantsByUserId(:userId, v_cursor);
                :result := v_cursor;
            END;";

                command.Parameters.Add(new OracleParameter("userId", OracleDbType.Int32)
                {
                    Value = userId
                });

                var cursorParam = new OracleParameter("result", OracleDbType.RefCursor)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(cursorParam);

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                // Получаем курсор и читаем данные
                var cursor = (OracleRefCursor)cursorParam.Value;
                using (var reader = cursor.GetDataReader())
                {
                    while (await reader.ReadAsync())
                    {
                        participants.Add(new AdvertParticipant
                        {
                            Id = reader.GetInt32(0),
                            AdvertId = reader.GetInt32(1),
                            UserId = reader.GetInt32(2),
                            JoinStatus = reader.GetInt32(3),
                            JoinedDate = reader.GetDateTime(4)
                        });
                    }
                }
            }
            return participants;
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

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
    }
}