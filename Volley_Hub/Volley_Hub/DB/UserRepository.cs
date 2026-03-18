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
    public class UserRepository
    {
        private readonly AppDbContext _context;

        public UserRepository(AppDbContext context) => _context = context;

        public async Task AddAsync(User user)
        {
            using (var command = _context.Database.Connection.CreateCommand())
            {
                int currentUserId = 0;
                if ((Application.Current.MainWindow as MainWindow)?.CurrentUser?.Role == -1)
                {
                    currentUserId = (Application.Current.MainWindow as MainWindow).CurrentUser.Id;
                }

                command.CommandText = @"
            BEGIN 
                Auth_Package.CreateUser(
                    :name, :email, :phone, :gameLevel, :password,
                    :language, :theme, :userId, :currentUserId
                ); 
            END;";

                command.Parameters.Add(new OracleParameter("name", user.Name));
                command.Parameters.Add(new OracleParameter("email", user.Email));
                command.Parameters.Add(new OracleParameter("phone",
                    string.IsNullOrEmpty(user.Phone) ? DBNull.Value : (object)user.Phone));
                command.Parameters.Add(new OracleParameter("gameLevel", (int)user.GameLevel));
                command.Parameters.Add(new OracleParameter("password", user.Password));
                command.Parameters.Add(new OracleParameter("language", (int)user.Language));
                command.Parameters.Add(new OracleParameter("theme", (int)user.Theme));

                var userIdParam = new OracleParameter("userId", OracleDbType.Decimal)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(userIdParam);

                command.Parameters.Add(new OracleParameter("currentUserId", currentUserId));

                // Проверяем состояние соединения
                if (command.Connection.State == ConnectionState.Closed)
                {
                    await command.Connection.OpenAsync();
                }

                await command.ExecuteNonQueryAsync();

                user.Id = Convert.ToInt32(userIdParam.Value.ToString());
            }
        }

        public async Task DeleteAsync(int id)
        {
            using (var command = _context.Database.Connection.CreateCommand())
            {
                command.CommandText = @"
                    BEGIN
                        UserManagement.DELETE_USER(:id);
                    END;";

                command.Parameters.Add(new OracleParameter("id", OracleDbType.Int32));
                command.Parameters["id"].Value = id;

                if (command.Connection.State != ConnectionState.Open)
                    await command.Connection.OpenAsync();

                await command.ExecuteNonQueryAsync();
            }
        }

        public async Task UpdateAsync(User user)
        {
            try
            {
                Console.WriteLine($"DEBUG UpdateAsync: Обновление пользователя через Auth_Package.UpdateUser ID={user.Id}");

                // ВАЖНО: Если пароль пустой, получаем его из БД
                if (string.IsNullOrEmpty(user.Password))
                {
                    Console.WriteLine("DEBUG: Password is empty, getting from DB...");
                    var dbUser = await GetByIdAsync(user.Id);
                    if (dbUser != null)
                    {
                        user.Password = dbUser.Password;
                        Console.WriteLine($"DEBUG: Got password from DB");
                    }
                    else
                    {
                        Console.WriteLine($"ERROR: User with ID {user.Id} not found in GetByIdAsync!");
                        throw new Exception($"Пользователь с ID {user.Id} не найден в базе данных");
                    }
                }

                using (var command = _context.Database.Connection.CreateCommand())
                {
                    command.CommandText = @"
                BEGIN 
                    Auth_Package.UpdateUser(
                        :id, 
                        :name, 
                        :email, 
                        :phone, 
                        :gameLevel, 
                        :password, 
                        :language, 
                        :theme
                    ); 
                END;";

                    Console.WriteLine($"DEBUG: Вызов процедуры Auth_Package.UpdateUser");

                    // Правильно создаем параметры - имена должны совпадать с PL/SQL
                    command.Parameters.Add(new OracleParameter("id", OracleDbType.Int32));
                    command.Parameters["id"].Value = user.Id;

                    command.Parameters.Add(new OracleParameter("name", OracleDbType.NVarchar2));
                    command.Parameters["name"].Value = user.Name;

                    command.Parameters.Add(new OracleParameter("email", OracleDbType.NVarchar2));
                    command.Parameters["email"].Value = user.Email;

                    command.Parameters.Add(new OracleParameter("phone", OracleDbType.NVarchar2));
                    command.Parameters["phone"].Value = string.IsNullOrEmpty(user.Phone) ? DBNull.Value : (object)user.Phone;

                    command.Parameters.Add(new OracleParameter("gameLevel", OracleDbType.Int32));
                    command.Parameters["gameLevel"].Value = (int)user.GameLevel;

                    command.Parameters.Add(new OracleParameter("password", OracleDbType.NVarchar2));
                    command.Parameters["password"].Value = user.Password;

                    command.Parameters.Add(new OracleParameter("language", OracleDbType.Int32));
                    command.Parameters["language"].Value = (int)user.Language;

                    command.Parameters.Add(new OracleParameter("theme", OracleDbType.Int32));
                    command.Parameters["theme"].Value = (int)user.Theme;

                    if (command.Connection.State != ConnectionState.Open)
                    {
                        Console.WriteLine("DEBUG: Opening connection...");
                        await command.Connection.OpenAsync();
                    }

                    Console.WriteLine("DEBUG: Executing PL/SQL procedure...");

                    try
                    {
                        await command.ExecuteNonQueryAsync();
                        Console.WriteLine("DEBUG: Procedure executed successfully");
                    }
                    catch (OracleException ex) when (ex.Number == 20030)
                    {
                        throw new Exception("Пользователь с таким email уже существует!");
                    }
                    catch (OracleException ex) when (ex.Number == 20031)
                    {
                        throw new Exception($"Пользователь с ID {user.Id} не найден в базе данных");
                    }
                    catch (OracleException ex)
                    {
                        Console.WriteLine($"ORACLE ERROR in UpdateAsync: Code={ex.Number}, Message={ex.Message}");
                        throw new Exception($"Ошибка базы данных: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR in UpdateAsync: {ex.Message}");
                throw;
            }
        }

        public async Task<bool> UserExistsAsync(int id)
        {
            using (var command = _context.Database.Connection.CreateCommand())
            {
                command.CommandText = @"
                    DECLARE
                        v_exists NUMBER;
                    BEGIN
                        v_exists := UserOperations.USER_EXISTS(:id);
                        :result := v_exists;
                    END;";

                command.Parameters.Add(new OracleParameter("id", OracleDbType.Int32));
                command.Parameters["id"].Value = id;

                var resultParam = new OracleParameter("result", OracleDbType.Decimal)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(resultParam);

                if (command.Connection.State != ConnectionState.Open)
                    await command.Connection.OpenAsync();

                await command.ExecuteNonQueryAsync();
                return Convert.ToInt32(resultParam.Value.ToString()) > 0;
            }
        }

        public async Task<User> GetByIdAsync(int id)
        {
            using (var command = _context.Database.Connection.CreateCommand())
            {
                command.CommandText = @"
                    DECLARE
                        v_cursor SYS_REFCURSOR;
                    BEGIN
                        UserOperations.GET_USER_BY_ID(:id, v_cursor);
                        :cursor := v_cursor;
                    END;";

                command.Parameters.Add(new OracleParameter("id", OracleDbType.Int32));
                command.Parameters["id"].Value = id;

                var cursorParam = new OracleParameter("cursor", OracleDbType.RefCursor)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(cursorParam);

                if (command.Connection.State != ConnectionState.Open)
                    await command.Connection.OpenAsync();

                await command.ExecuteNonQueryAsync();

                var reader = ((OracleRefCursor)cursorParam.Value).GetDataReader();
                if (await reader.ReadAsync())
                {
                    return new User
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Email = reader.GetString(2),
                        Phone = reader.IsDBNull(3) ? null : reader.GetString(3),
                        GameLevel = (GameLevel)reader.GetInt32(4),
                        Password = reader.GetString(5),
                        Language = (Languagee)reader.GetInt32(6),
                        Theme = (Theme)reader.GetInt32(7),
                        IsBlocked = reader.GetInt32(8) == 1,
                        CreatedDate = reader.GetDateTime(9),
                        Role = reader.GetInt32(10)
                    };
                }
            }
            return null;
        }

        public async Task<IEnumerable<User>> GetAllAsync()
        {
            var users = new List<User>();

            using (var command = _context.Database.Connection.CreateCommand())
            {
                command.CommandText = @"
                    DECLARE
                        v_cursor SYS_REFCURSOR;
                    BEGIN
                        UserOperations.GET_ALL_USERS(v_cursor);
                        :cursor := v_cursor;
                    END;";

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
                    users.Add(new User
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Email = reader.GetString(2),
                        Phone = reader.IsDBNull(3) ? null : reader.GetString(3),
                        GameLevel = (GameLevel)reader.GetInt32(4),
                        Password = reader.GetString(5),
                        Language = (Languagee)reader.GetInt32(6),
                        Theme = (Theme)reader.GetInt32(7),
                        IsBlocked = reader.GetInt32(8) == 1,
                        CreatedDate = reader.GetDateTime(9),
                        Role = reader.GetInt32(10)
                    });
                }
            }
            return users;
        }

        public async Task<IEnumerable<User>> FilterByGameLevelAsync(GameLevel level)
        {
            var users = new List<User>();

            using (var command = _context.Database.Connection.CreateCommand())
            {
                command.CommandText = @"
                    DECLARE
                        v_cursor SYS_REFCURSOR;
                    BEGIN
                        UserManagement.FILTER_USERS_BY_LEVEL(:level, v_cursor);
                        :cursor := v_cursor;
                    END;";

                command.Parameters.Add(new OracleParameter("level", OracleDbType.Int32));
                command.Parameters["level"].Value = (int)level;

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
                    users.Add(new User
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Email = reader.GetString(2),
                        Phone = reader.IsDBNull(3) ? null : reader.GetString(3),
                        GameLevel = (GameLevel)reader.GetInt32(4),
                        Password = reader.GetString(5),
                        Language = (Languagee)reader.GetInt32(6),
                        Theme = (Theme)reader.GetInt32(7),
                        IsBlocked = reader.GetInt32(8) == 1,
                        CreatedDate = reader.GetDateTime(9),
                        Role = reader.GetInt32(10)
                    });
                }
            }
            return users;
        }

        public async Task<IEnumerable<User>> SearchAsync(string term)
        {
            var users = new List<User>();

            using (var command = _context.Database.Connection.CreateCommand())
            {
                command.CommandText = @"
                    DECLARE
                        v_cursor SYS_REFCURSOR;
                    BEGIN
                        UserManagement.SEARCH_USERS(:term, v_cursor);
                        :cursor := v_cursor;
                    END;";

                command.Parameters.Add(new OracleParameter("term", OracleDbType.NVarchar2));
                command.Parameters["term"].Value = term;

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
                    users.Add(new User
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Email = reader.GetString(2),
                        Phone = reader.IsDBNull(3) ? null : reader.GetString(3),
                        GameLevel = (GameLevel)reader.GetInt32(4),
                        Password = reader.GetString(5),
                        Language = (Languagee)reader.GetInt32(6),
                        Theme = (Theme)reader.GetInt32(7),
                        IsBlocked = reader.GetInt32(8) == 1,
                        CreatedDate = reader.GetDateTime(9),
                        Role = reader.GetInt32(10)
                    });
                }
            }
            return users;
        }

        public async Task<IEnumerable<User>> SortByNameAsync()
        {
            var users = new List<User>();

            using (var command = _context.Database.Connection.CreateCommand())
            {
                command.CommandText = @"
                    DECLARE
                        v_cursor SYS_REFCURSOR;
                    BEGIN
                        UserManagement.GET_USERS_SORTED_BY_NAME(v_cursor);
                        :cursor := v_cursor;
                    END;";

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
                    users.Add(new User
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Email = reader.GetString(2),
                        Phone = reader.IsDBNull(3) ? null : reader.GetString(3),
                        GameLevel = (GameLevel)reader.GetInt32(4),
                        Password = reader.GetString(5),
                        Language = (Languagee)reader.GetInt32(6),
                        Theme = (Theme)reader.GetInt32(7),
                        IsBlocked = reader.GetInt32(8) == 1,
                        CreatedDate = reader.GetDateTime(9),
                        Role = reader.GetInt32(10)
                    });
                }
            }
            return users;
        }

        public async Task<User> GetUserByEmailAsync(string email)
        {
            using (var command = _context.Database.Connection.CreateCommand())
            {
                command.CommandText = @"
                    DECLARE
                        v_cursor SYS_REFCURSOR;
                    BEGIN
                        UserOperations.GET_USER_BY_EMAIL(:email, v_cursor);
                        :cursor := v_cursor;
                    END;";

                command.Parameters.Add(new OracleParameter("email", OracleDbType.NVarchar2));
                command.Parameters["email"].Value = email;

                var cursorParam = new OracleParameter("cursor", OracleDbType.RefCursor)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(cursorParam);

                if (command.Connection.State != ConnectionState.Open)
                    await command.Connection.OpenAsync();

                await command.ExecuteNonQueryAsync();

                var reader = ((OracleRefCursor)cursorParam.Value).GetDataReader();
                if (await reader.ReadAsync())
                {
                    return new User
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Email = reader.GetString(2),
                        Phone = reader.IsDBNull(3) ? null : reader.GetString(3),
                        GameLevel = (GameLevel)reader.GetInt32(4),
                        Password = reader.GetString(5),
                        Language = (Languagee)reader.GetInt32(6),
                        Theme = (Theme)reader.GetInt32(7),
                        IsBlocked = reader.GetInt32(8) == 1,
                        CreatedDate = reader.GetDateTime(9),
                        Role = reader.GetInt32(10)
                    };
                }
            }
            return null;
        }

        public async Task<bool> IsUserAdminAsync(int userId)
        {
            using (var command = _context.Database.Connection.CreateCommand())
            {
                command.CommandText = @"
                DECLARE
                    v_role NUMBER;
                BEGIN
                    v_role := Auth_Package.GetUserRole(:userId);
                    :result := v_role;
                END;";

                command.Parameters.Add(new OracleParameter("userId", userId));

                var resultParam = new OracleParameter("result", OracleDbType.Decimal)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(resultParam);

                if (command.Connection.State != ConnectionState.Open)
                    await command.Connection.OpenAsync();

                await command.ExecuteNonQueryAsync();

                int role = Convert.ToInt32(resultParam.Value.ToString());
                return role == 0; // 0 = admin
            }
        }

        public async Task<IEnumerable<Notification>> GetUserNotificationsAsync(int userId)
        {
            var notifications = new List<Notification>();

            using (var command = _context.Database.Connection.CreateCommand())
            {
                command.CommandText = @"
                    DECLARE
                        v_cursor SYS_REFCURSOR;
                    BEGIN
                        NotificationOperations.GetUserNotifications(:userId, v_cursor);
                        :cursor := v_cursor;
                    END;";

                command.Parameters.Add(new OracleParameter("userId", userId));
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
                    notifications.Add(new Notification
                    {
                        Id = reader.GetInt32(0),
                        Text = reader.GetString(1),
                        CreatedDate = reader.GetDateTime(2),
                        UserId = reader.GetInt32(3),
                        IsRead = reader.GetInt32(4) == 1,
                        NotificationType = reader.GetInt32(5),
                        RelatedAdvertId = reader.IsDBNull(6) ? (int?)null : reader.GetInt32(6)
                    });
                }
            }
            return notifications.OrderByDescending(n => n.CreatedDate);
        }

        // Метод для блокировки/разблокировки пользователя (для админов)
        public async Task ToggleUserBlockAsync(int targetUserId, int adminUserId)
        {
            using (var command = _context.Database.Connection.CreateCommand())
            {
                command.CommandText = @"
                    BEGIN
                        AdminOperations.ToggleUserBlock(:targetUserId, :adminUserId);
                    END;";

                command.Parameters.Add(new OracleParameter("targetUserId", OracleDbType.Int32));
                command.Parameters["targetUserId"].Value = targetUserId;

                command.Parameters.Add(new OracleParameter("adminUserId", OracleDbType.Int32));
                command.Parameters["adminUserId"].Value = adminUserId;

                if (command.Connection.State != ConnectionState.Open)
                    await command.Connection.OpenAsync();

                await command.ExecuteNonQueryAsync();
            }
        }
    }
}