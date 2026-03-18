using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Volley_Hub.DB;
using Volley_Hub.Services;
using Volley_Hub.Views;

namespace Volley_Hub.Commands
{
    public class EditAdvertisementCommand : RelayCommand<AddAdvertisementWindow>
    {
        private readonly User _currentUser;
        private readonly Action _refreshCallback;
        private readonly Advert _existingAdvert;

        public EditAdvertisementCommand(
            Func<AddAdvertisementWindow> windowGetter,
            User currentUser,
            Action refreshCallback,
            Advert existingAdvert,
            AdvertRepository advertRepository) : base(windowGetter)
        {
            _currentUser = currentUser;
            _refreshCallback = refreshCallback;
            _existingAdvert = existingAdvert;
        }

        protected override async Task ExecuteAsync(AddAdvertisementWindow window, object parameter)
        {
            try
            {
                var validationResult = await ValidateAdvertisementAsync(window);
                if (!validationResult.isValid) return;

                // ВЫЗЫВАЕМ PL/SQL ПРОЦЕДУРУ для обновления объявления
                await UpdateAdvertViaPLSQL(window, validationResult.normalizedAddress);

                // Обновляем локальный объект
                _existingAdvert.Address = validationResult.normalizedAddress;
                _existingAdvert.EventDate = window.GetDate().Value;
                _existingAdvert.SetStartTime(TimeSpan.Parse(window.GetStartTime()));
                _existingAdvert.SetEndTime(TimeSpan.Parse(window.GetEndTime()));
                _existingAdvert.GameLevel = window.GetSelectedGameLevel().Value;
                _existingAdvert.Cost = decimal.Parse(window.GetCost());
                _existingAdvert.PeopleCount = int.Parse(window.GetPeopleCount());
                _existingAdvert.Description = window.GetDescription();

                _refreshCallback?.Invoke();
                MessageBox.Show("Объявление успешно обновлено!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                window.Close();
            }
            catch (OracleException ex)
            {
                HandleOracleError(window, ex);
            }
            catch (Exception ex)
            {
                HandleGeneralError(window, ex);
            }
        }

        // Метод для вызова PL/SQL процедуры обновления объявления
        private async Task UpdateAdvertViaPLSQL(AddAdvertisementWindow window, string normalizedAddress)
        {
            using (var connection = new OracleConnection(GetConnectionString()))
            {
                await connection.OpenAsync();

                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"
                        BEGIN
                            VolleyHub_app.AdvertOperations.UpdateAdvert(
                                p_advert_id => :advertId,
                                p_address => :address,
                                p_event_date => :eventDate,
                                p_start_time => :startTime,
                                p_end_time => :endTime,
                                p_game_level => :gameLevel,
                                p_cost => :cost,
                                p_people_count => :peopleCount,
                                p_description => :description,
                                p_user_id => :userId
                            );
                        END;";

                    // Преобразуем дату и время
                    var eventDate = window.GetDate().Value;
                    var startTimeStr = window.GetStartTime();
                    var endTimeStr = window.GetEndTime();

                    TimeSpan startTimeSpan = TimeSpan.Parse(startTimeStr);
                    TimeSpan endTimeSpan = TimeSpan.Parse(endTimeStr);

                    DateTime startDateTime = eventDate.Date.Add(startTimeSpan);
                    DateTime endDateTime = eventDate.Date.Add(endTimeSpan);

                    if (endDateTime < startDateTime)
                        endDateTime = endDateTime.AddDays(1);

                    // Параметры
                    command.Parameters.Add(new OracleParameter("advertId", OracleDbType.Decimal)
                    {
                        Value = _existingAdvert.Id
                    });
                    command.Parameters.Add(new OracleParameter("address", OracleDbType.NVarchar2)
                    {
                        Value = normalizedAddress,
                        Size = 400
                    });
                    command.Parameters.Add(new OracleParameter("eventDate", OracleDbType.Date)
                    {
                        Value = eventDate
                    });
                    command.Parameters.Add(new OracleParameter("startTime", OracleDbType.TimeStamp)
                    {
                        Value = startDateTime
                    });
                    command.Parameters.Add(new OracleParameter("endTime", OracleDbType.TimeStamp)
                    {
                        Value = endDateTime
                    });
                    command.Parameters.Add(new OracleParameter("gameLevel", OracleDbType.Decimal)
                    {
                        Value = window.GetSelectedGameLevel().Value
                    });
                    command.Parameters.Add(new OracleParameter("cost", OracleDbType.Decimal)
                    {
                        Value = decimal.Parse(window.GetCost())
                    });
                    command.Parameters.Add(new OracleParameter("peopleCount", OracleDbType.Decimal)
                    {
                        Value = int.Parse(window.GetPeopleCount())
                    });
                    command.Parameters.Add(new OracleParameter("description", OracleDbType.NClob)
                    {
                        Value = window.GetDescription() ?? string.Empty
                    });
                    command.Parameters.Add(new OracleParameter("userId", OracleDbType.Decimal)
                    {
                        Value = _currentUser.Id
                    });

                    await command.ExecuteNonQueryAsync();
                }
            }
        }

        // Метод для получения количества участников через PL/SQL функцию
        private async Task<int> GetParticipantsCountViaPLSQL(int advertId)
        {
            using (var connection = new OracleConnection(GetConnectionString()))
            {
                await connection.OpenAsync();

                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"
                        BEGIN
                            :result := VolleyHub_app.AdvertOperations.GetParticipantsCount(:advertId);
                        END;";

                    command.Parameters.Add(new OracleParameter("advertId", OracleDbType.Decimal)
                    {
                        Value = advertId
                    });

                    var resultParam = new OracleParameter("result", OracleDbType.Decimal)
                    {
                        Direction = ParameterDirection.Output
                    };
                    command.Parameters.Add(resultParam);

                    await command.ExecuteNonQueryAsync();

                    if (resultParam.Value == DBNull.Value || resultParam.Value == null)
                        return 0;

                    return Convert.ToInt32(resultParam.Value);
                }
            }
        }

        // Метод для валидации объявления
        private async Task<(bool isValid, string normalizedAddress)> ValidateAdvertisementAsync(AddAdvertisementWindow window)
        {
            var errorMessage = new StringBuilder();
            var isValid = true;

            // Валидация адреса
            var addressResult = await AddressValidator.ValidateAddressAsync(window.GetAddress());
            if (!addressResult.IsValid)
            {
                errorMessage.AppendLine($"• {addressResult.ErrorMessage}");
                isValid = false;
            }
            else
            {
                window.UpdateAddress(addressResult.NormalizedAddress);
            }

            // Валидация даты
            if (!window.GetDate().HasValue)
            {
                errorMessage.AppendLine("• Выберите дату");
                isValid = false;
            }
            else if (window.GetDate().Value < DateTime.Today)
            {
                errorMessage.AppendLine("• Дата не может быть в прошлом");
                isValid = false;
            }

            // Валидация времени
            var (timeValid, timeError) = ValidateTime(window);
            if (!timeValid)
            {
                errorMessage.AppendLine($"• {timeError}");
                isValid = false;
            }

            // Валидация стоимости
            if (!decimal.TryParse(window.GetCost(), out decimal cost) || cost <= 0 || cost >= 100)
            {
                errorMessage.AppendLine("• Стоимость должна быть больше 0 и меньше 100");
                isValid = false;
            }

            // Валидация количества участников
            if (!int.TryParse(window.GetPeopleCount(), out int people) || people < 2)
            {
                errorMessage.AppendLine("• Минимум 2 участника");
                isValid = false;
            }

            if (people > 50)
            {
                errorMessage.AppendLine("• Максимум 50 участников");
                isValid = false;
            }

            // Проверка количества уже записанных участников через PL/SQL
            try
            {
                var currentParticipants = await GetParticipantsCountViaPLSQL(_existingAdvert.Id);

                if (people < currentParticipants)
                {
                    errorMessage.AppendLine($"• Невозможно указать меньше участников ({people}), чем уже записано ({currentParticipants})");
                    isValid = false;
                }
            }
            catch (OracleException ex)
            {
                // Обработка Oracle ошибок
                if (ex.Number == 20008) // Объявление не найдено
                {
                    errorMessage.AppendLine("• Объявление не найдено в базе данных");
                }
                else
                {
                    errorMessage.AppendLine($"• Ошибка проверки количества участников: {ex.Message}");
                }
                isValid = false;
            }
            catch (Exception ex)
            {
                errorMessage.AppendLine($"• Ошибка проверки количества участников: {ex.Message}");
                isValid = false;
            }

            // Валидация уровня игры
            if (window.GetSelectedGameLevel() == null)
            {
                errorMessage.AppendLine("• Выберите уровень игры");
                isValid = false;
            }

            if (!isValid)
            {
                window.ShowError($"Ошибки:\n{errorMessage}");
                return (false, null);
            }

            return (isValid, addressResult.NormalizedAddress);
        }

        private (bool valid, string error) ValidateTime(AddAdvertisementWindow window)
        {
            if (window == null) return (false, "Окно не инициализировано");

            var eventDateNullable = window.GetDate();
            if (!eventDateNullable.HasValue) return (false, "Дата не выбрана");

            var eventDate = eventDateNullable.Value;

            if (!TimeSpan.TryParse(window.GetStartTime(), out var startTime) ||
                !TimeSpan.TryParse(window.GetEndTime(), out var endTime))
            {
                return (false, "Некорректный формат времени");
            }

            var eventStart = eventDate.Add(startTime);
            var eventEnd = eventDate.Add(endTime);

            if (eventEnd < eventStart) eventEnd = eventEnd.AddDays(1);

            var duration = eventEnd - eventStart;
            if (duration < TimeSpan.FromHours(1) || duration > TimeSpan.FromHours(3))
            {
                return (false, "Продолжительность должна быть 1-3 часа");
            }

            var now = DateTime.Now;
            var timeUntilEvent = eventStart - now;

            if (timeUntilEvent.TotalHours < 2)
            {
                return (false, "Событие должно начинаться минимум через 2 часа от текущего времени");
            }

            return (true, null);
        }

        private void HandleOracleError(AddAdvertisementWindow window, OracleException ex)
        {
            string errorMessage;

            switch (ex.Number)
            {
                case 20002:
                    errorMessage = "Событие должно начинаться минимум через 2 часа";
                    break;
                case 20003:
                    errorMessage = "Продолжительность должна быть 1-3 часа";
                    break;
                case 20004:
                    errorMessage = "Стоимость должна быть больше 0 и меньше 100";
                    break;
                case 20005:
                    errorMessage = "Количество участников должно быть от 2 до 50";
                    break;
                case 20006:
                    errorMessage = "Нет прав на редактирование этого объявления";
                    break;
                case 20007:
                    errorMessage = "Невозможно указать меньшее количество участников, чем уже записано";
                    break;
                case 20008:
                    errorMessage = "Объявление не найдено";
                    break;
                case 20030:
                    errorMessage = "Пользователь с таким email уже существует";
                    break;
                case 20031:
                    errorMessage = "Пользователь не найден";
                    break;
                default:
                    errorMessage = $"Ошибка базы данных (Код: {ex.Number}): {ex.Message}";
                    break;
            }

            window.ShowError(errorMessage);
        }

        private void HandleGeneralError(AddAdvertisementWindow window, Exception ex)
        {
            window.ShowError($"Ошибка: {ex.Message}");
        }

        private string GetConnectionString()
        {
            // Используем ту же строку подключения, что и в App.config
            return "DATA SOURCE=localhost:1521/VolleyHub_pdb;USER ID=VolleyHub_app;PASSWORD=2006;";
        }
    }
}