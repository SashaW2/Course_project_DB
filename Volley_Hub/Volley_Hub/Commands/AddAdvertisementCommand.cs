using System.Data.Entity.Infrastructure;
using System.Data.Entity.Validation;
using System.Text;
using System.Threading.Tasks;
using System;
using Volley_Hub.Commands;
using Volley_Hub.DB;
using Volley_Hub.Services;
using Volley_Hub;
using Volley_Hub.Views;

public class AddAdvertisementCommand : RelayCommand<AddAdvertisementWindow>
{
    private readonly AdvertRepository _advertRepository;
    private readonly User _currentUser;
    private readonly Action _refreshCallback;

    public AddAdvertisementCommand(Func<AddAdvertisementWindow> windowGetter,
                                  User currentUser,
                                  Action refreshCallback) : base(windowGetter)
    {
        _currentUser = currentUser;
        _advertRepository = new AdvertRepository(new AppDbContext());
        _refreshCallback = refreshCallback;
    }

    protected override async Task ExecuteAsync(AddAdvertisementWindow window, object parameter)
    {
        try
        {
            if (!ValidateAuthorization(window)) return;

            var validationResult = await ValidateAdvertisementAsync(window);
            if (!validationResult.isValid) return;

            await CreateAndSaveAdvertAsync(window, validationResult.normalizedAddress);

            _refreshCallback?.Invoke();
            window.ShowSuccess();
            window.Close();
        }
        catch (DbEntityValidationException ex)
        {
            HandleValidationErrors(window, ex);
        }
        catch (DbUpdateException ex)
        {
            HandleDatabaseError(window, ex);
        }
        catch (Exception ex)
        {
            HandleGeneralError(window, ex);
        }
    }

    private bool ValidateAuthorization(AddAdvertisementWindow window)
    {
        if (_currentUser != null) return true;
        window.ShowError("Для добавления объявления необходимо авторизоваться!");
        return false;
    }

    private async Task<(bool isValid, string normalizedAddress)> ValidateAdvertisementAsync(AddAdvertisementWindow window)
    {
        var errorMessage = new StringBuilder();
        var isValid = true;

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

        var (timeValid, timeError) = ValidateTime(window);
        if (!timeValid)
        {
            errorMessage.AppendLine($"• {timeError}");
            isValid = false;
        }

        if (!decimal.TryParse(window.GetCost(), out decimal cost) || cost <= 0 || cost >= 100)
        {
            errorMessage.AppendLine("• Стоимость должна быть больше 0 и меньше 100");
            isValid = false;
        }

        if (!int.TryParse(window.GetPeopleCount(), out int people) || people < 2)
        {
            errorMessage.AppendLine("• Минимум 2 участника");
            isValid = false;
        }

        if (!int.TryParse(window.GetPeopleCount(), out int _people) || _people > 50)
        {
            errorMessage.AppendLine("• Максимум 50 участников");
            isValid = false;
        }

        if (window.GetSelectedGameLevel() == null)
        {
            errorMessage.AppendLine("• Выберите уровень игры");
            isValid = false;
        }

        if (!isValid) window.ShowError($"Ошибки:\n{errorMessage}");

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

        // Создаем полную дату и время начала события
        var eventStart = eventDate.Add(startTime);
        var eventEnd = eventDate.Add(endTime);

        if (eventEnd < eventStart) eventEnd = eventEnd.AddDays(1);

        // Проверяем продолжительность
        var duration = eventEnd - eventStart;
        if (duration < TimeSpan.FromHours(1) || duration > TimeSpan.FromHours(3))
        {
            return (false, "Продолжительность должна быть 1-3 часа");
        }

        // Проверяем, что событие начинается минимум через 2 часа от текущего времени
        var now = DateTime.Now;
        var timeUntilEvent = eventStart - now;
        
        if (timeUntilEvent.TotalHours < 2)
        {
            // Если событие сегодня, проверяем 2 часа
            if (eventDate.Date == DateTime.Today.Date)
            {
                return (false, "Событие должно начинаться минимум через 2 часа от текущего времени");
            }
            // Если событие в будущем, но время начала меньше 2 часов от "сейчас"
            // Это может произойти если сегодня 23:00, а событие завтра в 00:30
            else if (timeUntilEvent.TotalHours < 2)
            {
                return (false, "Событие должно начинаться минимум через 2 часа от текущего времени");
            }
        }

        // Дополнительная проверка: если событие сегодня, время начала не должно быть в прошлом
        if (eventDate.Date == DateTime.Today.Date && startTime < DateTime.Now.TimeOfDay)
        {
            return (false, "Время начала не может быть в прошлом для сегодняшней даты");
        }

        return (true, null);
    }

    private async Task CreateAndSaveAdvertAsync(AddAdvertisementWindow window, string address)
    {
        var advert = new Advert()
        {
            Address = address,
            EventDate = window.GetDate().Value,
            UserId = _currentUser.Id,
        };

        // Устанавливаем время через вспомогательные методы
        advert.SetStartTime(TimeSpan.Parse(window.GetStartTime()));
        advert.SetEndTime(TimeSpan.Parse(window.GetEndTime()));

        advert.GameLevel = window.GetSelectedGameLevel().Value;
        advert.Cost = decimal.Parse(window.GetCost());
        advert.PeopleCount = int.Parse(window.GetPeopleCount());
        advert.Description = window.GetDescription();

        await _advertRepository.AddAsync(advert);
    }

    private void HandleValidationErrors(AddAdvertisementWindow window, DbEntityValidationException ex)
    {
        var errors = new StringBuilder();
        foreach (var entityError in ex.EntityValidationErrors)
        {
            foreach (var validationError in entityError.ValidationErrors)
            {
                errors.AppendLine($"• {validationError.PropertyName}: {validationError.ErrorMessage}");
            }
        }
        window.ShowError($"Ошибки валидации:\n{errors}");
    }

    private void HandleDatabaseError(AddAdvertisementWindow window, DbUpdateException ex)
    {
        var errorMessage = ex.InnerException?.InnerException?.Message ?? ex.Message;
        window.ShowError($"Ошибка базы данных:\n{errorMessage}");
    }

    private void HandleGeneralError(AddAdvertisementWindow window, Exception ex)
    {
        window.ShowError($"Ошибка: {ex.Message}");
    }
}