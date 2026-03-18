using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls.Primitives;
using System.Windows;
using Volley_Hub.DB;
using Volley_Hub.Services;
using System.Globalization;
using Volley_Hub.Views;
using System.Threading;

namespace Volley_Hub.Commands
{
    public class ApplyFilterCommand : RelayCommand<FiltersWindow>
    {
        private readonly AdvertRepository _advertRepository;

        public ApplyFilterCommand(Func<FiltersWindow> windowGetter) : base(windowGetter)
        {
            _advertRepository = new AdvertRepository(new AppDbContext());
        }

        protected override async Task ExecuteAsync(FiltersWindow window, object parameter)
        {
            try
            {
                if (Application.Current.MainWindow is MainWindow mainWindow
                    && mainWindow.CurrentUser == null)
                {
                    MessageBox.Show("Необходимо авторизоваться!");
                    return;
                }

                if (Application.Current.MainWindow is MainWindow mainWindow1 && mainWindow1.CurrentUser.Role == -1)
                {
                    MessageBox.Show("Главный администратор не может фильтровать объявления!");
                    return;
                }

                var filters = new FilterParameters();
                
                // Сбор параметров фильтрации
                if (window.StreetTextBox.Text.Trim() != null)
                {
                    filters.Street = window.StreetTextBox.Text.Trim();
                }
                if (window.DatePickerControl.SelectedDate.HasValue)
                {
                    filters.SelectedDate = window.DatePickerControl.SelectedDate.Value;
                }

                if (TimeSpan.TryParse(window.StartTimeTextBoxControl.Text, out TimeSpan startTime))
                {
                    filters.StartTime = startTime;
                }

                if (TimeSpan.TryParse(window.EndTimeTextBoxControl.Text, out TimeSpan endTime))
                {
                    filters.EndTime = endTime;
                }

                var selectedLevels = window.LevelButtonsPanel.Children
                    .OfType<ToggleButton>()
                    .Where(tb => tb.IsChecked == true)
                    .Select(tb =>
                    {
                        if (tb.Content.ToString().Contains('+'))
                        {
                            tb.Content = tb.Content.ToString().Replace("+", "Plus");
                        }
                        // Преобразование текста кнопки в enum GameLevel
                        if (Enum.TryParse(tb.Content.ToString(), out GameLevel level))
                            return level;
                        return (GameLevel?)null;
                    })
                    .Where(level => level.HasValue)
                    .Select(level => level.Value)
                    .ToList();

                filters.SelectedLevels = selectedLevels;

                // Получаем состояние кнопки "Ближайшие площадки"
                filters.UseNearestLocations = window.NearestLocationsToggleControl.IsChecked == true;
                filters.UserLocation = window.UserAddress;

                // Валидация параметров
                var errorMessage = new StringBuilder();
                bool isValid = true;

                // 1. Проверка даты
                if (filters.SelectedDate.HasValue && filters.SelectedDate.Value.Date < DateTime.Today.Date)
                {
                    errorMessage.AppendLine("• Дата не может быть в прошлом");
                    isValid = false;
                }

                // 2. Проверка формата времени
                if (!TimeSpan.TryParseExact(
                    window.StartTimeTextBoxControl.Text,
                    @"hh\:mm",
                    CultureInfo.InvariantCulture,
                    out _))
                {
                    errorMessage.AppendLine("• Некорректный формат времени начала (используйте 00:00)");
                    isValid = false;
                }

                if (!TimeSpan.TryParseExact(
                    window.EndTimeTextBoxControl.Text,
                    @"hh\:mm",
                    CultureInfo.InvariantCulture,
                    out _))
                {
                    errorMessage.AppendLine("• Некорректный формат времени окончания (используйте 00:00)");
                    isValid = false;
                }

                // 3. Проверка стоимости
                var culture = new CultureInfo("ru-RU"); // Культура с запятой как разделителем

                // Проверка минимальной цены
                if (!decimal.TryParse(window.MinPriceTextBoxControl.Text,
                    NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                    culture,
                    out decimal minPrice)
                    || minPrice < 0
                    || minPrice > 100)
                {
                    errorMessage.AppendLine("• Минимальная стоимость: допустим ввод чисел от 0 до 100 (формат: 50 или 50,5)");
                    isValid = false;
                }
                else
                {
                    filters.MinPrice = minPrice;
                }

                // Проверка максимальной цены
                if (!decimal.TryParse(window.MaxPriceTextBoxControl.Text,
                    NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                    culture,
                    out decimal maxPrice)
                    || maxPrice < 0
                    || maxPrice > 100)
                {
                    errorMessage.AppendLine("• Максимальная стоимость: допустим ввод чисел от 0 до 100 (формат: 100 или 99,9)");
                    isValid = false;
                }
                else
                {
                    filters.MaxPrice = maxPrice;
                }

                // Проверка диапазона
                if (filters.MinPrice.HasValue
                    && filters.MaxPrice.HasValue
                    && filters.MinPrice > filters.MaxPrice)
                {
                    errorMessage.AppendLine("• Минимальная стоимость не может превышать максимальную");
                    isValid = false;
                }

                if (!isValid)
                {
                    MessageBox.Show(window,
                        $"Ошибки в фильтрах:\n{errorMessage}",
                        "Ошибка",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }

                var __mainWindow = Application.Current.MainWindow as MainWindow;

                // Получение отфильтрованных объявлений
                var filteredAdverts = await _advertRepository.GetFilteredAdvertsAsync(filters, __mainWindow.CurrentUser, window.UserAddress);

                // Передача списка в главное окно
                window.FiltersApplied?.Invoke(filteredAdverts);

                // Сохраняем фильтры для текущего пользователя
                if (Application.Current.MainWindow is MainWindow _mainWindow
                    && _mainWindow.CurrentUser != null)
                {
                    _mainWindow.CurrentUser.SavedFilters = filters;

                    // Для немедленного применения фильтров (опционально):
                    _mainWindow.RefreshAdverts();
                }

                window.Close();
            }
            catch (Exception ex)
            {
                HandleException(window, ex);
            }
        }

        protected new virtual void HandleException(FiltersWindow window, Exception ex)
        {
            MessageBox.Show(window, $"Ошибка при применении фильтров: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
