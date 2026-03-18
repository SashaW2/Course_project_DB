using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.Remoting.Messaging;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Volley_Hub.DB;
using Volley_Hub.Services;
using Volley_Hub.ViewModel;

namespace Volley_Hub.Views
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        public User CurrentUser { get; set; }
        public readonly AdvertRepository _advertRepository = new AdvertRepository(new AppDbContext());
        public FilterParameters CurrentFilters { get; set; } = new FilterParameters();

        // Репозитории для работы с данными
        private readonly AdvertParticipantRepository _participantRepository;
        private readonly AdvertSubscriberRepository _subscriberRepository;

        private ObservableCollection<Advert> _adverts = new ObservableCollection<Advert>();

        private bool _isAdmin = false;
        public bool IsAdmin
        {
            get => _isAdmin;
            set
            {
                _isAdmin = value;
                OnPropertyChanged(nameof(IsAdmin));
            }
        }

        private void AdminUsersButton_Click(object sender, RoutedEventArgs e)
        {
            if (AdminUsersWindow.Instance != null) return;

            // Проверяем, что текущий пользователь авторизован
            if (CurrentUser == null)
            {
                MessageBox.Show("Вы не авторизованы!");
                return;
            }

            // Для специального администратора (Id = -1) используем Id = 0
            int adminId = CurrentUser.Id;
            if (CurrentUser.Id == -1)
            {
                adminId = 0; // Или можно использовать специальный ID для встроенного админа
            }

            // Открываем окно с передачей ID администратора
            AdminUsersWindow adminWindow = new AdminUsersWindow(adminId);
            AdminUsersWindow.Instance = adminWindow;
            adminWindow.Show();
        }

        private void AdminStatiStatisticsButton_Click(object sender, RoutedEventArgs e)
        {
            if (AdminStatisticsWindow.Instance != null) return;

            AdminStatisticsWindow adminStatisticsWindow = new AdminStatisticsWindow();
            AdminStatisticsWindow.Instance = adminStatisticsWindow;
            adminStatisticsWindow.Show();
        }

        public ObservableCollection<Advert> Adverts
        {
            get => _adverts;
            set
            {
                _adverts = value;
                OnPropertyChanged();
            }
        }

        public MainWindow()
        {
            InitializeComponent();

            // Инициализируем репозитории
            _participantRepository = new AdvertParticipantRepository(new AppDbContext());
            _subscriberRepository = new AdvertSubscriberRepository(new AppDbContext());

            Loaded += async (s, e) => await LoadAdverts();
            Loaded += async (s, e) => ((App)Application.Current).ChangeLanguage(Languagee.Russian);
            Loaded += async (s, e) => ((App)Application.Current).ChangeTheme(Theme.Light);
            DataContext = this;
        }

        private void OpenBrowser(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            catch
            {
                MessageBox.Show("Не удалось открыть ссылку", "Ошибка",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenGmail_Click(object sender, RoutedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://mail.google.com/mail/?view=cm&fs=1&to=alexibilyi@gmail.com")
            {
                UseShellExecute = true
            });
        }

        private void OpenTelegram_Click(object sender, RoutedEventArgs e)
        {
            OpenBrowser("https://t.me/sashabilyi@gmail.com");
        }

        private void OpenViber_Click(object sender, RoutedEventArgs e)
        {
            OpenBrowser("https://viber.click/375299051533");
        }

        private void OpenInstagram_Click(object sender, RoutedEventArgs e)
        {
            OpenBrowser("https://www.instagram.com/aleksi_bit");
        }

        private async Task LoadAdverts()
        {
            try
            {
                IEnumerable<Advert> adverts = Enumerable.Empty<Advert>();
                bool showAll = true;
                DateTime currentTime = DateTime.Now;

                FilterParameters filters = CurrentUser?.SavedFilters ?? new FilterParameters();
                IEnumerable<Advert> allAdverts = await _advertRepository.GetFilteredAdvertsAsync(filters, CurrentUser, filters.UserLocation);

                // Определяем активную вкладку с проверкой авторизации
                if (AllAdvertsButton.IsChecked == true)
                {
                    if (CurrentUser != null)
                    {
                        // ИСПРАВЛЕНО: Убираем проверку на UserId != CurrentUser.Id
                        var participatingAdverts = await _participantRepository.GetParticipantsByUserIdAsync(CurrentUser.Id);
                        var participatingAdvertIds = participatingAdverts.Select(p => p.AdvertId).ToList();

                        // ВАЖНО: Убираем фильтр по UserId
                        adverts = allAdverts.Where(a =>
                            !participatingAdvertIds.Contains(a.Id) && // не участвует
                            a.EventDate.Date.Add(a.StartTime.TimeOfDay) > currentTime);
                    }
                    else
                    {
                        adverts = allAdverts.Where(a =>
                            a.EventDate.Date.Add(a.StartTime.TimeOfDay) > currentTime);
                    }
                    showAll = false;
                }
                else if (MyAdvertsButton.IsChecked == true)
                {
                    if (CurrentUser != null)
                    {
                        // Получаем объявления пользователя через репозиторий
                        var myAds = await _advertRepository.GetByUserIdAsync(CurrentUser.Id);
                        adverts = myAds.Where(a =>
                            a.EventDate.Date.Add(a.StartTime.TimeOfDay) > currentTime);
                    }
                    showAll = false;
                }
                else if (ParticipatingButton.IsChecked == true)
                {
                    if (CurrentUser != null)
                    {
                        // ИСПРАВЛЕНО: Убираем проверку на UserId != CurrentUser.Id
                        var participatingAdverts = await _participantRepository.GetParticipantsByUserIdAsync(CurrentUser.Id);
                        var participatingAdvertIds = participatingAdverts.Select(p => p.AdvertId).ToList();

                        // Получаем все объявления и фильтруем
                        var allAds = await _advertRepository.GetAllAsync();
                        adverts = allAds.Where(a =>
                            participatingAdvertIds.Contains(a.Id) && // участвует
                            a.EventDate.Date.Add(a.StartTime.TimeOfDay) > currentTime);
                    }
                    showAll = false;
                }

                // Если выбраны "Все объявления" (только для неавторизованных)
                if (showAll)
                {
                    adverts = allAdverts.Where(a =>
                        a.EventDate.Date.Add(a.StartTime.TimeOfDay) > currentTime);
                }

                await Dispatcher.InvokeAsync(async () =>
                {
                    // ВАЖНО: Очищаем коллекцию ПЕРЕД добавлением
                    Adverts.Clear();
                    var advertList = adverts.OrderBy(a => a.EventDate).ToList();

                    // УДАЛЯЕМ ДУБЛИКАТЫ по Id
                    var uniqueAdverts = advertList
                        .GroupBy(a => a.Id)
                        .Select(g => g.First())
                        .ToList();

                    foreach (var advert in uniqueAdverts)
                    {
                        try
                        {
                            // Убедимся, что загружены связанные данные
                            if (advert.Participants == null)
                                advert.Participants = new List<AdvertParticipant>();
                            if (advert.Subscribers == null)
                                advert.Subscribers = new List<AdvertSubscriber>();

                            // Загружаем актуальный счетчик участников
                            using (var context = new AppDbContext())
                            using (var repo = new AdvertParticipantRepository(context))
                            {
                                var count = await repo.GetParticipantsCountByAdvertIdAsync(advert.Id);
                                // Загружаем участников
                                var participants = await repo.GetParticipantsByAdvertIdAsync(advert.Id);
                                advert.Participants = participants.ToList();

                                // ВАЖНО: Устанавливаем счетчик
                                advert.SetParticipantsCount(count);
                                advert.OnPropertyChanged(nameof(Advert.Participants));
                                advert.OnPropertyChanged(nameof(Advert.ParticipantsCount));
                            }

                            // Проверяем, нет ли уже такого объявления в коллекции
                            if (!Adverts.Any(a => a.Id == advert.Id))
                            {
                                Adverts.Add(advert);
                            }
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine($"Ошибка загрузки advert {advert.Id}: {ex.Message}");
                        }
                    }

                    NoAdvertsMessage.Visibility = Adverts.Any()
                        ? Visibility.Collapsed
                        : Visibility.Visible;

                    AdvertsList.Visibility = Adverts.Any()
                        ? Visibility.Visible
                        : Visibility.Collapsed;
                });
            }
            catch (Exception ex)
            {
                await Dispatcher.InvokeAsync(() =>
                {
                    MessageBox.Show($"Ошибка загрузки: {ex.Message}");
                    NoAdvertsMessage.Visibility = Visibility.Visible;
                    AdvertsList.Visibility = Visibility.Collapsed;
                });
            }
        }

        public async void RefreshAdverts()
        {
            try
            {
                await Dispatcher.InvokeAsync(async () =>
                {
                    // Очищаем кэш
                    ParticipantsCounterService.ClearAllCache();

                    // Загружаем заново
                    await LoadAdverts();

                    // Принудительно обновляем все счетчики
                    foreach (var advert in Adverts)
                    {
                        advert.ForceUpdateParticipants();
                    }
                });
            }
            catch (Exception ex)
            {
                await Dispatcher.InvokeAsync(() => MessageBox.Show(
                    $"Ошибка обновления: {ex.Message}"));
            }
        }

        public async Task SyncAdvertDataAsync(int advertId)
        {
            try
            {
                await Dispatcher.InvokeAsync(async () =>
                {
                    // Находим объявление в коллекции
                    var advert = Adverts.FirstOrDefault(a => a.Id == advertId);
                    if (advert != null)
                    {
                        // Загружаем свежие данные из БД
                        using (var context = new AppDbContext())
                        using (var repo = new AdvertParticipantRepository(context))
                        using (var subRepo = new AdvertSubscriberRepository(context))
                        {
                            // Получаем количество участников
                            var count = await repo.GetParticipantsCountByAdvertIdAsync(advertId);

                            // Обновляем объект advert
                            advert.ParticipantsCount = count;

                            var participants = await repo.GetParticipantsByAdvertIdAsync(advertId);
                            var subscribers = await subRepo.GetAdvertSubscribersAsync(advertId);

                            advert.Participants = participants.ToList();
                            advert.Subscribers = subscribers.ToList();

                            // Обновляем кэш
                            ParticipantsCounterService.UpdateCache(advertId, count);
                        }

                        // Обновляем UI карточки
                        var container = AdvertsList.ItemContainerGenerator.ContainerFromItem(advert);
                        if (container != null)
                        {
                            var card = FindVisualChild<AdvertCard>(container);
                            if (card != null)
                            {
                                card.UpdateButtonsVisibility();
                            }
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка синхронизации объявления {advertId}: {ex.Message}");
            }
        }

        private async Task UpdateSingleAdvertCard(Advert advert)
        {
            try
            {
                // Находим контейнер карточки
                var container = AdvertsList.ItemContainerGenerator.ContainerFromItem(advert);
                if (container == null) return;

                var card = FindVisualChild<AdvertCard>(container);
                if (card == null) return;

                // Обновляем только данные для этой карточки
                using (var context = new AppDbContext())
                using (var repo = new AdvertParticipantRepository(context))
                {
                    // Обновляем счетчик участников
                    var count = await repo.GetParticipantsCountByAdvertIdAsync(advert.Id);
                    advert.ParticipantsCount = count;

                    // Обновляем состояние кнопок
                    await card.Dispatcher.InvokeAsync(() =>
                    {
                        card.UpdateButtonsVisibility();
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка обновления карточки {advert.Id}: {ex.Message}");
            }
        }

        public async Task RefreshSingleAdvertAsync(int advertId)
        {
            try
            {
                // Находим объявление в коллекции
                var advert = Adverts.FirstOrDefault(a => a.Id == advertId);
                if (advert != null)
                {
                    // Обновляем счетчик
                    await advert.RefreshParticipantsCountAsync();

                    // Обновляем карточку
                    await UpdateSingleAdvertCard(advert);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка обновления объявления {advertId}: {ex.Message}");
            }
        }

        // Вспомогательный метод для поиска контролов
        private T FindVisualChild<T>(DependencyObject obj) where T : DependencyObject
        {
            if (obj == null) return null;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(obj); i++)
            {
                var child = VisualTreeHelper.GetChild(obj, i);
                if (child is T result) return result;

                var childResult = FindVisualChild<T>(child);
                if (childResult != null) return childResult;
            }

            return null;
        }

        private void OpenFiltersWindow(object sender, RoutedEventArgs e)
        {
            if (FiltersWindow.Instance != null) return;
            FiltersWindow filtersWindow = new FiltersWindow(CurrentUser?.SavedFilters);
            FiltersWindow.Instance = filtersWindow;
            filtersWindow.FiltersApplied += OnFiltersApplied;
            filtersWindow.Show();
        }

        private async void OnFiltersApplied(IEnumerable<Advert> filteredAdverts)
        {
            await Dispatcher.InvokeAsync(() =>
            {
                Adverts.Clear();
                foreach (var advert in filteredAdverts)
                {
                    Adverts.Add(advert);
                }
            });
        }

        private void AddAdvertisementButton_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentUser == null)
            {
                MessageBox.Show("Для добавления объявления необходимо авторизоваться!");
                return;
            }

            // ЗАПРЕТ для администраторов
            if (CurrentUser.Role == 0 || CurrentUser.Role == -1)
            {
                MessageBox.Show("Администраторы не могут создавать объявления!", "Ограничение",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (AddAdvertisementWindow.Instance != null) return;

            AddAdvertisementWindow addWindow = new AddAdvertisementWindow(CurrentUser, RefreshAdverts);
            AddAdvertisementWindow.Instance = addWindow;
            addWindow.Show();
        }

        private void AuthorizationButton_Click(object sender, RoutedEventArgs e)
        {
            if (AuthorizationWindow.Instance != null) return;
            AuthorizationWindow authorizationWindow = new AuthorizationWindow(this);
            AuthorizationWindow.Instance = authorizationWindow;
            authorizationWindow.Show();
        }

        private void RegistrationButton_Click(object sender, RoutedEventArgs e)
        {
            if (RegistrationWindow.Instance != null) return;
            RegistrationWindow registrationWindow = new RegistrationWindow();
            RegistrationWindow.Instance = registrationWindow;
            registrationWindow.Show();
        }

        private void ProfileButton_Click(object sender, RoutedEventArgs e)
        {
            if (AccountWindow.Instance != null) return;

            if (CurrentUser != null)
            {
                AccountWindow accountWindow = new AccountWindow(CurrentUser);
                AccountWindow.Instance = accountWindow;
                accountWindow.Show();
            }
            else
            {
                MessageBox.Show("Вы не авторизованы!");
            }
        }

        private void AboutAppButton_Click(object sender, RoutedEventArgs e)
        {
            if (AboutAppWindow.Instance != null) return;
            AboutAppWindow aboutAppWindow = new AboutAppWindow();
            AboutAppWindow.Instance = aboutAppWindow;
            aboutAppWindow.Show();
        }

        private void FilterTabButton_Checked(object sender, RoutedEventArgs e)
        {
            if (!(sender is ToggleButton pressedButton)) return;

            var buttons = new[] { AllAdvertsButton, MyAdvertsButton, ParticipatingButton };

            foreach (var button in buttons.Where(b => b != pressedButton))
            {
                button.IsChecked = false;
            }

            RefreshAdverts();
        }

        public void ChangeUser()
        {
            if (AuthorizationWindow.Instance != null)
            {
                AuthorizationWindow.Instance.Close();
                AuthorizationWindow.Instance = null;
                return;
            }

            AccountWindow.Instance?.Close();
            AccountWindow.Instance = null;

            AuthorizationWindow authorizationWindow = new AuthorizationWindow(this);
            AuthorizationWindow.Instance = authorizationWindow;
            authorizationWindow.Show();
        }

        public void ShowDetailsPage(Advert advert)
        {
            DetailsFrame.Navigate(new DetailsPage(advert, this, _advertRepository));
            DetailsFrame.Visibility = Visibility.Visible;
            MainContent.Visibility = Visibility.Collapsed;
        }

        public void ReturnToMain()
        {
            DetailsFrame.Visibility = Visibility.Collapsed;
            MainContent.Visibility = Visibility.Visible;
            DetailsFrame.Content = null;
        }

        private void NotificationButton_Click(object sender, RoutedEventArgs e)
        {
            if (NotificationsWindow.Instance != null) return;

            if (CurrentUser != null)
            {
                // ЗАПРЕТ для главного администратора
                if (CurrentUser.Role == -1)
                {
                    MessageBox.Show("Главный администратор не имеет уведомлений!", "Ограничение",
                                   MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var notificationVM = new NotificationsViewModel(
                    new NotificationRepository(new AppDbContext()),
                    () => this);

                NotificationsWindow notificationWindow = new NotificationsWindow(CurrentUser);
                NotificationsWindow.Instance = notificationWindow;

                notificationWindow.DataContext = notificationVM;
                notificationWindow.Show();
            }
            else
            {
                MessageBox.Show("Вы не авторизованы!");
            }
        }

        private void AdvertCard_SignUpClicked(object sender, RoutedEventArgs e)
        {
            if (sender is AdvertCard card && card.DataContext is Advert advert)
            {
                ShowDetailsPage(advert);
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}