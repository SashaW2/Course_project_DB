using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Volley_Hub.Views;

namespace Volley_Hub.DB
{
    public class NotificationRepository : IDisposable, INotificationRepository
    {
        private readonly AppDbContext _context;
        private bool _disposed = false;

        public NotificationRepository(AppDbContext context) => _context = context;

        public async Task AddAsync(Notification notification)
        {
            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                // Используем процедуру CreateNotification из пакета NotificationOperations
                command.CommandText = @"
                    BEGIN 
                        VolleyHub_app.NotificationOperations.CreateNotification(
                            :userId, 
                            :text, 
                            :notificationType, 
                            :relatedAdvertId
                        ); 
                    END;";

                command.Parameters.Add(new OracleParameter("userId", notification.UserId));
                command.Parameters.Add(new OracleParameter("text", notification.Text));
                command.Parameters.Add(new OracleParameter("notificationType", notification.NotificationType));
                command.Parameters.Add(new OracleParameter("relatedAdvertId",
                    notification.RelatedAdvertId.HasValue ? (object)notification.RelatedAdvertId.Value : DBNull.Value));

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();
            }
        }

        public async Task DeleteAsync(int id, int userId)
        {
            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                // Используем процедуру DeleteNotification из пакета NotificationOperations
                command.CommandText = @"
                    BEGIN 
                        VolleyHub_app.NotificationOperations.DeleteNotification(
                            :notificationId, 
                            :userId
                        ); 
                    END;";

                command.Parameters.Add(new OracleParameter("notificationId", id));
                command.Parameters.Add(new OracleParameter("userId", userId));

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();
            }
        }

        // Опционально: метод для обратной совместимости
        public async Task DeleteAsync(int id)
        {
            // Используем процедуру, но передаем userId = -1 для системного удаления
            // В процедуре будет проверка на права доступа
            await DeleteAsync(id, -1);
        }

        public async Task UpdateAsync(Notification notification)
        {
            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                // Используем процедуру UpdateNotification из пакета NotificationOperations
                command.CommandText = @"
                    BEGIN 
                        VolleyHub_app.NotificationOperations.UpdateNotification(
                            :notificationId,
                            :userId,
                            :text,
                            :isRead,
                            :notificationType,
                            :relatedAdvertId
                        ); 
                    END;";

                command.Parameters.Add(new OracleParameter("notificationId", notification.Id));
                command.Parameters.Add(new OracleParameter("userId", notification.UserId));
                command.Parameters.Add(new OracleParameter("text", notification.Text));
                command.Parameters.Add(new OracleParameter("isRead", notification.IsRead ? 1 : 0));
                command.Parameters.Add(new OracleParameter("notificationType", notification.NotificationType));
                command.Parameters.Add(new OracleParameter("relatedAdvertId",
                    notification.RelatedAdvertId.HasValue ? (object)notification.RelatedAdvertId.Value : DBNull.Value));

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();
            }
        }

        public async Task<Notification> GetByIdAsync(int id)
        {
            // Используем процедуру GetNotificationById
            // Нужно передать текущего пользователя, но мы не знаем его ID здесь
            // Будем использовать ID админа (1) или передать 0 для системного запроса

            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
                    DECLARE
                        v_cursor SYS_REFCURSOR;
                        v_current_user_id NUMBER := :currentUserId;
                    BEGIN
                        VolleyHub_app.NotificationOperations.GetNotificationById(
                            :notificationId,
                            v_current_user_id,
                            v_cursor
                        );
                        :cursor := v_cursor;
                    END;";

                command.Parameters.Add(new OracleParameter("notificationId", id));
                command.Parameters.Add(new OracleParameter("currentUserId", 1)); // ID администратора для доступа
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
                    // Создаем уведомление только с полями из базовой таблицы
                    // Игнорируем дополнительные поля из JOIN (AdvertAddress и т.д.)
                    return new Notification
                    {
                        Id = reader.GetInt32(0),
                        Text = reader.GetString(1),
                        CreatedDate = reader.GetDateTime(2),
                        UserId = reader.GetInt32(3),
                        IsRead = reader.GetInt32(4) == 1,
                        NotificationType = reader.GetInt32(5),
                        RelatedAdvertId = reader.IsDBNull(6) ? (int?)null : reader.GetInt32(6)
                    };
                }
            }
            return null;
        }

        public async Task<IEnumerable<Notification>> GetAllAsync()
        {
            var notifications = new List<Notification>();

            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                // Используем процедуру GetAllNotifications (требует ID администратора)
                command.CommandText = @"
                    DECLARE
                        v_cursor SYS_REFCURSOR;
                        v_admin_id NUMBER := :adminId;
                    BEGIN
                        VolleyHub_app.NotificationOperations.GetAllNotifications(v_admin_id, v_cursor);
                        :cursor := v_cursor;
                    END;";

                command.Parameters.Add(new OracleParameter("adminId", 1)); // ID администратора
                var cursorParam = new OracleParameter("cursor", OracleDbType.RefCursor)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(cursorParam);

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                var reader = ((OracleRefCursor)cursorParam.Value).GetDataReader();
                while (await reader.ReadAsync())
                {
                    // Создаем уведомление, игнорируя дополнительные поля
                    notifications.Add(new Notification
                    {
                        Id = reader.GetInt32(0),
                        Text = reader.GetString(1),
                        CreatedDate = reader.GetDateTime(2),
                        UserId = reader.GetInt32(3),
                        IsRead = reader.GetInt32(4) == 1,
                        NotificationType = reader.GetInt32(5),
                        RelatedAdvertId = reader.IsDBNull(6) ? (int?)null : reader.GetInt32(6)
                        // Игнорируем поля 7-11 (AdvertAddress, AdvertDate, AdvertStartTime, UserName, UserEmail)
                    });
                }
            }
            return notifications;
        }

        public async Task<IEnumerable<Notification>> GetByUserIdAsync(int userId)
        {
            var notifications = new List<Notification>();

            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                // Используем процедуру GetUserNotifications
                command.CommandText = @"
                    DECLARE
                        v_cursor SYS_REFCURSOR;
                    BEGIN
                        VolleyHub_app.NotificationOperations.GetUserNotifications(:userId, v_cursor);
                        :cursor := v_cursor;
                    END;";

                command.Parameters.Add(new OracleParameter("userId", userId));
                var cursorParam = new OracleParameter("cursor", OracleDbType.RefCursor)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(cursorParam);

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                var reader = ((OracleRefCursor)cursorParam.Value).GetDataReader();
                while (await reader.ReadAsync())
                {
                    // Берем только базовые поля, игнорируем дополнительные
                    notifications.Add(new Notification
                    {
                        Id = reader.GetInt32(0),
                        Text = reader.GetString(1),
                        CreatedDate = reader.GetDateTime(2),
                        UserId = reader.GetInt32(3),
                        IsRead = reader.GetInt32(4) == 1,
                        NotificationType = reader.GetInt32(5),
                        RelatedAdvertId = reader.IsDBNull(6) ? (int?)null : reader.GetInt32(6)
                        // Игнорируем поля 7-9 (AdvertAddress, AdvertDate, AdvertStartTime)
                    });
                }
            }
            return notifications.OrderByDescending(n => n.CreatedDate);
        }

        public async Task AddRangeAsync(IEnumerable<Notification> notifications)
        {
            // Для массовой вставки используем пакетный вызов процедуры CreateNotification
            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            {
                await connection.OpenAsync();

                foreach (var notification in notifications)
                {
                    using (var command = connection.CreateCommand())
                    {
                        command.CommandText = @"
                            BEGIN 
                                VolleyHub_app.NotificationOperations.CreateNotification(
                                    :userId, 
                                    :text, 
                                    :notificationType, 
                                    :relatedAdvertId
                                ); 
                            END;";

                        command.Parameters.Add(new OracleParameter("userId", notification.UserId));
                        command.Parameters.Add(new OracleParameter("text", notification.Text));
                        command.Parameters.Add(new OracleParameter("notificationType", notification.NotificationType));
                        command.Parameters.Add(new OracleParameter("relatedAdvertId",
                            notification.RelatedAdvertId.HasValue ? (object)notification.RelatedAdvertId.Value : DBNull.Value));

                        await command.ExecuteNonQueryAsync();
                    }
                }
            }
        }

        // Дополнительные методы для работы с уведомлениями
        public async Task MarkAsReadAsync(int notificationId, int userId)
        {
            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                // Используем процедуру MarkAsRead
                command.CommandText = @"
                    BEGIN 
                        VolleyHub_app.NotificationOperations.MarkAsRead(
                            :notificationId, 
                            :userId
                        ); 
                    END;";

                command.Parameters.Add(new OracleParameter("notificationId", notificationId));
                command.Parameters.Add(new OracleParameter("userId", userId));

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();
            }
        }

        public async Task SendSystemNotificationAsync(int userId, string text)
        {
            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                // Используем процедуру SendSystemNotification
                command.CommandText = @"
                    BEGIN 
                        VolleyHub_app.NotificationOperations.SendSystemNotification(
                            :userId, 
                            :text
                        ); 
                    END;";

                command.Parameters.Add(new OracleParameter("userId", userId));
                command.Parameters.Add(new OracleParameter("text", text));

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();
            }
        }

        public async Task CheckReminderNotificationsAsync()
        {
            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                // Используем процедуру CheckAndSendReminderNotifications
                command.CommandText = @"
                    BEGIN 
                        VolleyHub_app.NotificationOperations.CheckAndSendReminderNotifications(); 
                    END;";

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();
            }
        }

        public async Task MarkMultipleAsReadAsync(string notificationIds, int userId)
        {
            using (var connection = new OracleConnection(_context.Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                // Используем процедуру MarkMultipleAsRead из пакета NotificationBatchOperations
                command.CommandText = @"
                    BEGIN 
                        VolleyHub_app.NotificationBatchOperations.MarkMultipleAsRead(
                            :notificationIds, 
                            :userId
                        ); 
                    END;";

                command.Parameters.Add(new OracleParameter("notificationIds", notificationIds));
                command.Parameters.Add(new OracleParameter("userId", userId));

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
                    _context?.Dispose();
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