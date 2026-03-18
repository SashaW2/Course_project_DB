using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using Volley_Hub.Commands;
using Volley_Hub.DB;
using Volley_Hub.Services;

namespace Volley_Hub.Views
{
    public partial class DetailsPage : Page
    {
        private readonly Advert _advert;
        private readonly MainWindow _mainWindow;
        private readonly YandexMapService _mapService = new YandexMapService();
        private readonly AdvertRepository _advertRepository;
        private readonly NotificationRepository _notificationRepository;
        private readonly UserRepository _userRepository;
        private readonly AdvertParticipantRepository _participantRepository;
        private readonly AdvertSubscriberRepository _subscriberRepository;
        private bool _isProcessing = false;

        public bool IsAdmin => _mainWindow.IsAdmin;

        public DetailsPage(Advert advert, MainWindow mainWindow, AdvertRepository repository)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
            _advertRepository = repository;
            _advert = advert;

            // Инициализируем репозитории
            var dbContext = new AppDbContext();
            _participantRepository = new AdvertParticipantRepository(dbContext);
            _subscriberRepository = new AdvertSubscriberRepository(dbContext);
            _notificationRepository = new NotificationRepository(dbContext);
            _userRepository = new UserRepository(dbContext);

            DataContext = _advert;
            SignUpButton.Click += ToggleParticipation_Click;
            SubscribeButton.Click += SubscribeButton_Click;

            ((App)Application.Current).LanguageChanged += ChangeSubscribe;

            if (IsAdmin)
            {
                AdminButtons.Visibility = Visibility.Visible;
            }

            SetWebBrowserCompatibilityMode();
            InitializeMap();
            LoadAdvertData();
        }

        private async void LoadAdvertData()
        {
            try
            {
                // Загружаем свежие данные объявления через репозиторий
                var freshAdvert = await _advertRepository.GetByIdAsync(_advert.Id);
                if (freshAdvert != null)
                {
                    // Обновляем свойства
                    _advert.Address = freshAdvert.Address;
                    _advert.EventDate = freshAdvert.EventDate;
                    _advert.StartTime = freshAdvert.StartTime;
                    _advert.EndTime = freshAdvert.EndTime;
                    _advert.GameLevel = freshAdvert.GameLevel;
                    _advert.Cost = freshAdvert.Cost;
                    _advert.PeopleCount = freshAdvert.PeopleCount;
                    _advert.Description = freshAdvert.Description;
                    _advert.Status = freshAdvert.Status;
                    _advert.TwoHourNotificationSent = freshAdvert.TwoHourNotificationSent;

                    // Обновляем UI
                    Dispatcher.Invoke(() =>
                    {
                        DataContext = null;
                        DataContext = _advert;
                        UpdateDescriptionVisibility();
                        UpdateButtonsState();
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка при загрузке данных объявления: {ex.Message}");
            }
        }

        private async void ToggleParticipation_Click(object sender, RoutedEventArgs e)
        {
            if (_isProcessing) return;
            _isProcessing = true;

            try
            {
                // ЗАПРЕТ для встроенного администратора
                if (_mainWindow.CurrentUser?.Role == 0)
                {
                    MessageBox.Show(
                        "Встроенный администратор не может записываться на игры!",
                        "Ограничение",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                if (_mainWindow.CurrentUser == null)
                {
                    MessageBox.Show(
                        "Для записи необходимо авторизоваться!",
                        "Ошибка",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                var userId = _mainWindow.CurrentUser.Id;

                // Проверяем через репозиторий, является ли пользователь участником
                bool isParticipant = await _participantRepository.IsUserParticipantAsync(_advert.Id, userId);

                if (isParticipant)
                {
                    // Отписываемся через репозиторий
                    await _participantRepository.RemoveParticipantAsync(_advert.Id, userId);

                    // Обновляем кэш
                    var newCount = await _participantRepository.GetParticipantsCountByAdvertIdAsync(_advert.Id);
                    ParticipantsCounterService.UpdateCache(_advert.Id, newCount);

                    // Обновляем данные
                    await UpdateAdvertData();

                    MessageBox.Show("Вы успешно отписались!", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    // Записываемся через репозиторий
                    await _participantRepository.AddParticipantAsync(_advert.Id, userId);

                    // Обновляем кэш
                    var newCount = await _participantRepository.GetParticipantsCountByAdvertIdAsync(_advert.Id);
                    ParticipantsCounterService.UpdateCache(_advert.Id, newCount);

                    // Обновляем данные
                    await UpdateAdvertData();

                    MessageBox.Show("Вы успешно записаны!", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (OracleException oracleEx)
            {
                HandleOracleError(oracleEx);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _isProcessing = false;
                Dispatcher.Invoke(UpdateButtonsState);
            }
        }

        private async void SubscribeButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isProcessing) return;
            _isProcessing = true;

            try
            {
                if (_mainWindow.CurrentUser?.Role == 0)
                {
                    MessageBox.Show("Встроенный администратор не может подписываться на игры!",
                        "Ограничение",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                if (_mainWindow.CurrentUser == null)
                {
                    MessageBox.Show("Для подписки необходимо авторизоваться!",
                        "Ошибка",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                var userId = _mainWindow.CurrentUser.Id;
                bool isSubscribed = await _subscriberRepository.IsUserSubscribedAsync(_advert.Id, userId);

                if (isSubscribed)
                {
                    // Отписываемся через репозиторий
                    await _subscriberRepository.RemoveSubscriberAsync(_advert.Id, userId);

                    // Обновляем данные
                    await UpdateAdvertData();

                    MessageBox.Show("Вы отписались!", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    // Подписываемся через репозиторий
                    await _subscriberRepository.AddSubscriberAsync(_advert.Id, userId);

                    // Обновляем данные
                    await UpdateAdvertData();

                    MessageBox.Show("Вы подписаны!", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (OracleException oracleEx)
            {
                HandleOracleError(oracleEx);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _isProcessing = false;
                Dispatcher.Invoke(UpdateButtonsState);
            }
        }

        private async Task UpdateAdvertData()
        {
            try
            {
                // Загружаем свежие данные участников и подписчиков
                var participants = await _participantRepository.GetParticipantsByAdvertIdAsync(_advert.Id);
                var count = participants.Count(); // Получаем количество

                var subscribers = await _subscriberRepository.GetAdvertSubscribersAsync(_advert.Id);

                // Обновляем модель - ВАЖНО: обновляем коллекцию Participants
                _advert.Participants = participants.ToList();
                _advert.Subscribers = subscribers.ToList();

                // ВАЖНО: Устанавливаем счетчик участников
                _advert.SetParticipantsCount(count);
                _advert.OnPropertyChanged(nameof(Advert.Participants));
                _advert.OnPropertyChanged(nameof(Advert.ParticipantsCount));

                // Обновляем кэш
                ParticipantsCounterService.UpdateCache(_advert.Id, count);

                // Обновляем UI текущей страницы
                Dispatcher.Invoke(() =>
                {
                    // Принудительно обновляем привязки
                    DataContext = null;
                    DataContext = _advert;
                    UpdateButtonsState();
                });

                // СИНХРОНИЗИРУЕМ С ГЛАВНЫМ ОКНОМ
                if (Application.Current.MainWindow is MainWindow mainWindow)
                {
                    await mainWindow.SyncAdvertDataAsync(_advert.Id);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка при обновлении данных: {ex.Message}");
            }
        }

        private async void UpdateButtonsState()
        {
            bool isParticipating = false;
            bool isSubscribed = false;
            bool isCreator = false;
            int participantsCount = 0;

            if (_mainWindow.CurrentUser != null)
            {
                var userId = _mainWindow.CurrentUser.Id;
                isCreator = _advert.UserId == userId;

                try
                {
                    // Проверяем через репозитории
                    isParticipating = await _participantRepository.IsUserParticipantAsync(_advert.Id, userId);
                    isSubscribed = await _subscriberRepository.IsUserSubscribedAsync(_advert.Id, userId);
                    participantsCount = await _participantRepository.GetParticipantsCountByAdvertIdAsync(_advert.Id);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка при проверке состояния: {ex.Message}");
                }
            }

            bool isFull = participantsCount >= _advert.PeopleCount;

            Dispatcher.Invoke(() =>
            {
                DataContext = null;
                DataContext = _advert;

                // Логика отображения кнопок
                if (isParticipating)
                {
                    SignUpButton.Content = FindResource("Unsubscribe");
                    SignUpButton.Visibility = Visibility.Visible;
                    SignUpButton.IsEnabled = true;
                    SubscribeButton.Visibility = Visibility.Collapsed;
                }
                else if (!isFull)
                {
                    SignUpButton.Content = FindResource("Subscribe");
                    SignUpButton.Visibility = Visibility.Visible;
                    SignUpButton.IsEnabled = true;
                    SubscribeButton.Visibility = Visibility.Collapsed;
                }
                else
                {
                    SignUpButton.Visibility = Visibility.Collapsed;
                    SubscribeButton.Visibility = Visibility.Visible;
                }

                SubscribeButton.Content = isSubscribed
                    ? FindResource("Unsign")
                    : FindResource("Sign");
                SubscribeButton.IsEnabled = true;
            });
        }

        private void HandleOracleError(OracleException oracleEx)
        {
            string errorMessage;
            switch (oracleEx.Number)
            {
                case -20010:
                    errorMessage = "Запись на участие запрещена менее чем за 2 часа до начала игры";
                    break;
                case -20011:
                    errorMessage = "Вы уже участвуете в этом объявлении";
                    break;
                case -20012:
                    errorMessage = "Все места заняты";
                    break;
                case -20013:
                    errorMessage = "Отписка запрещена менее чем за 1 час до начала игры";
                    break;
                case -20014:
                    errorMessage = "Вы не участвуете в этом объявлении";
                    break;
                case -20015:
                    errorMessage = "Вы уже участвуете в этом объявлении (подписка)";
                    break;
                case -20016:
                    errorMessage = "Вы уже подписаны на это объявление";
                    break;
                case -20017:
                    errorMessage = "На это объявление еще есть свободные места";
                    break;
                case -20018:
                    errorMessage = "Вы не подписаны на это объявление";
                    break;
                case -20025:
                    errorMessage = "Нельзя подписаться на уже начавшееся событие";
                    break;
                case -20008:
                    errorMessage = "Объявление не найдено";
                    break;
                default:
                    errorMessage = $"Ошибка базы данных: {oracleEx.Message}";
                    break;
            }

            MessageBox.Show(errorMessage, "Ошибка",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private void SetWebBrowserCompatibilityMode()
        {
            var feature = System.Windows.Interop.BrowserInteropHelper.IsBrowserHosted ? null : "FEATURE_BROWSER_EMULATION";
            dynamic featureControlRegKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Internet Explorer\Main\FeatureControl", true);
            featureControlRegKey.SetValue(System.Diagnostics.Process.GetCurrentProcess().ProcessName + ".exe", 11001,
                Microsoft.Win32.RegistryValueKind.DWord);
        }

        private async void InitializeMap()
        {
            try
            {
                MapBrowser.Visibility = Visibility.Collapsed;
                var html = await _mapService.GenerateMapHtmlAsync(_advert.Address);
                if (!string.IsNullOrEmpty(html))
                {
                    var htmlBytes = System.Text.Encoding.UTF8.GetBytes(html);
                    var stream = new System.IO.MemoryStream(htmlBytes);
                    MapBrowser.NavigateToStream(stream);
                    MapBrowser.Visibility = Visibility.Visible;
                }
            }
            catch
            {
                MapBrowser.Visibility = Visibility.Collapsed;
            }
        }

        private void UpdateDescriptionVisibility()
        {
            DescriptionPanel.Visibility = string.IsNullOrEmpty(_advert.Description)
                ? Visibility.Collapsed
                : Visibility.Visible;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            _mainWindow.ReturnToMain();
            _mainWindow.RefreshAdverts();
        }

        private async void ViewCreatorButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var creator = await _userRepository.GetByIdAsync(_advert.UserId);
                if (creator != null)
                {
                    int currentUserId = _mainWindow.CurrentUser?.Id ?? 0;
                    var userWindow = new AdminUsersWindow(currentUserId, creator);
                    userWindow.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (MessageBox.Show("Вы уверены, что хотите удалить это объявление?",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning) != MessageBoxResult.Yes)
                    return;

                // Получаем причину удаления
                var dialog = new NotificationDialog { DialogTitle = "Введите причину удаления:" };
                if (dialog.ShowDialog() != true) return;

                if (_mainWindow.CurrentUser == null)
                {
                    MessageBox.Show("Ошибка: пользователь не авторизован!", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Проверяем права администратора через репозиторий
                bool isAdmin = await _userRepository.IsUserAdminAsync(_mainWindow.CurrentUser.Id);
                if (!isAdmin && _advert.UserId != _mainWindow.CurrentUser.Id)
                {
                    MessageBox.Show("Только администратор может удалять чужие объявления!", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (isAdmin)
                {
                    // Используем процедуру админского удаления
                    await DeleteAdvertAsAdmin(_advert.Id, _mainWindow.CurrentUser.Id, dialog.Message);
                }
                else
                {
                    // Используем обычное удаление через репозиторий
                    await _advertRepository.DeleteAsync(_advert.Id, _mainWindow.CurrentUser.Id);
                }

                _mainWindow.RefreshAdverts();
                _mainWindow.ReturnToMain();

                MessageBox.Show("Объявление удалено!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (OracleException oracleEx)
            {
                HandleOracleError(oracleEx);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task DeleteAdvertAsAdmin(int advertId, int adminId, string reason)
        {
            using (var connection = new OracleConnection(_advertRepository.GetContext().Database.Connection.ConnectionString))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
                    BEGIN 
                        AdminOperations.DeleteAdvertAdmin(:advertId, :adminId, :reason); 
                    END;";

                command.Parameters.Add(new OracleParameter("advertId", advertId));
                command.Parameters.Add(new OracleParameter("adminId", adminId));
                command.Parameters.Add(new OracleParameter("reason",
                    string.IsNullOrEmpty(reason) ? DBNull.Value : (object)reason));

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();
            }
        }

        private void OpenMap_Click(object sender, RoutedEventArgs e)
        {
            MapOverlay.Visibility = Visibility.Visible;
            MainScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
        }

        private void CloseMap_Click(object sender, RoutedEventArgs e)
        {
            MapOverlay.Visibility = Visibility.Collapsed;
            MainScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        }

        private void ChangeSubscribe(object sender, Languagee language)
        {
            UpdateButtonsState();
        }

        // Очистка ресурсов при закрытии страницы
        public void Cleanup()
        {
            // Отписываемся от событий
            ((App)Application.Current).LanguageChanged -= ChangeSubscribe;

            // Освобождаем репозитории
            _participantRepository?.Dispose();
            _subscriberRepository?.Dispose();
            _notificationRepository?.Dispose();
        }

        private void MapBrowser_Loaded(object sender, RoutedEventArgs e)
        {
            var webBrowser = (WebBrowser)sender;
            webBrowser.Navigating += (s, args) =>
            {
                dynamic activeX = webBrowser.GetType().InvokeMember("ActiveXInstance",
                    System.Reflection.BindingFlags.GetProperty |
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic,
                    null, webBrowser, new object[] { });

                activeX.Silent = true;
            };
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e)
        {
            // При закрытии страницы обновляем главное окно
            if (Application.Current.MainWindow is MainWindow mainWindow)
            {
                mainWindow.RefreshAdverts();
            }
            Cleanup();
        }
    }
}