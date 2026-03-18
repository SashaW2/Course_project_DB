using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Volley_Hub.Commands;
using Volley_Hub.DB;

namespace Volley_Hub.Views
{
    /// <summary>
    /// Логика взаимодействия для AdminUsersWindow.xaml
    /// </summary>
    public partial class AdminUsersWindow : Window, INotifyPropertyChanged
    {
        public static AdminUsersWindow Instance { get; set; }

        public readonly AdvertRepository _advertRepository = new AdvertRepository(new AppDbContext());
        public readonly UserRepository _userRepository = new UserRepository(new AppDbContext());
        public readonly NotificationRepository _notificationRepository = new NotificationRepository(new AppDbContext());

        private ObservableCollection<User> _users = new ObservableCollection<User>();
        private int _adminUserId; // Храним ID администратора

        public ObservableCollection<User> Users
        {
            get => _users;
            set
            {
                _users = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsUsersEmpty));
            }
        }

        // Изменяем конструктор - добавляем параметр adminUserId
        public AdminUsersWindow(int adminUserId, User user = null)
        {
            InitializeComponent();

            _adminUserId = adminUserId; // Сохраняем ID администратора

            // Устанавливаем ссылку на экземпляр окна
            Instance = this;

            // Сбрасываем `Instance`, когда окно закрывается
            this.Closed += (s, e) => Instance = null;

            DataContext = this;

            if (user != null)
            {
                Users = new ObservableCollection<User> { user };
                Title = "Информация о создателе";
            }
            else
            {
                LoadUsers();
            }
        }

        public bool IsUsersEmpty => Users?.Count == 0;

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }

        private void CloseWindow(object sender, MouseButtonEventArgs e)
        {
            this.Close();
        }

        private async void LoadUsers()
        {
            try
            {
                // Загрузка пользователей из БД
                var users = await _userRepository.GetAllAsync();

                List<User> filteredUsers;
                // Если текущий пользователь - это главный администратор
                if ((Application.Current.MainWindow as MainWindow).CurrentUser.Role == -1)
                {
                    // Фильтруем: показываем только администраторов
                    filteredUsers = users.Where(user => user.Role == 0).ToList();
                }
                else
                {
                    // Фильтруем: исключаем администраторов (role == 0 или role == -1)
                    filteredUsers = users.Where(user => user.Role != 0 && user.Role != -1).ToList();
                }

                    // Обновляем коллекцию на UI потоке
                    Application.Current.Dispatcher.Invoke(() =>
                {
                    Users = new ObservableCollection<User>(filteredUsers);
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пользователей: {ex.Message}",
                               "Ошибка",
                               MessageBoxButton.OK,
                               MessageBoxImage.Error);
            }
        }

        private async void SendNotification_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is User user)
            {
                try
                {
                    // Создаем и показываем диалог ввода
                    var dialog = new NotificationDialog
                    {
                        DialogTitle = "Введите текст уведомления:"
                    };

                    if (dialog.ShowDialog() != true) return;

                    // Создаем уведомление - заполняем ВСЕ обязательные поля
                    var notification = new Notification
                    {
                        UserId = user.Id,
                        Text = dialog.Message,
                        CreatedDate = DateTime.Now,
                        IsRead = false, // Обязательное поле
                        NotificationType = 0, // system notification - Обязательное поле
                        RelatedAdvertId = null // Явно устанавливаем null
                    };

                    // Используем прямую процедуру для сохранения
                    await SaveNotificationViaProcedure(notification);

                    MessageBox.Show($"Уведомление успешно отправлено пользователю {user.Name}!");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка отправки: {ex.Message}\n\nДетали: {ex.InnerException?.Message}");
                }
            }
        }

        private async Task SaveNotificationViaProcedure(Notification notification)
        {
            try
            {
                using (var context = new AppDbContext())
                using (var command = context.Database.Connection.CreateCommand())
                {
                    // Используем процедуру из пакета NotificationOperations
                    command.CommandText = @"
                BEGIN 
                    NotificationOperations.CreateNotification(
                        :userId, 
                        :text, 
                        :notificationType, 
                        NULL
                    ); 
                END;";

                    command.Parameters.Add(new OracleParameter("userId", notification.UserId));
                    command.Parameters.Add(new OracleParameter("text", notification.Text));
                    command.Parameters.Add(new OracleParameter("notificationType", notification.NotificationType));

                    if (command.Connection.State != System.Data.ConnectionState.Open)
                        await command.Connection.OpenAsync();

                    await command.ExecuteNonQueryAsync();
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка сохранения уведомления: {ex.Message}", ex);
            }
        }

        private async void BlockUser_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is User user)
            {
                try
                {
                    var action = user.IsBlocked ? "разблокировку" : "блокировку";
                    var result = MessageBox.Show(
                        $"Подтвердите {action} пользователя {user.Name}",
                        "Подтверждение",
                        MessageBoxButton.YesNo);

                    if (result == MessageBoxResult.Yes)
                    {
                        // Используем сохраненный ID администратора
                        var adminId = _adminUserId;

                        // ВАЖНО: Вызываем PL/SQL процедуру через пакет AdminOperations
                        await ExecuteToggleUserBlockProcedure(user.Id, adminId);

                        // Обновляем статус пользователя в UI коллекции
                        user.IsBlocked = !user.IsBlocked;

                        // Обновляем текст кнопки
                        var button = sender as Button;
                        if (button != null)
                        {
                            button.Content = user.IsBlocked ? "Разблокировать" : "Заблокировать";
                        }

                        // Принудительное обновление элемента
                        var collectionView = CollectionViewSource.GetDefaultView(Users);
                        collectionView.Refresh();

                        MessageBox.Show($"Пользователь {user.Name} успешно " +
                                       (user.IsBlocked ? "заблокирован!" : "разблокирован!"),
                                       "Успех");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}");
                }
            }
        }

        private async Task ExecuteToggleUserBlockProcedure(int targetUserId, int adminId)
        {
            try
            {
                using (var context = new AppDbContext())
                using (var command = context.Database.Connection.CreateCommand())
                {
                    // ВАЖНО: Вызываем процедуру из пакета AdminOperations
                    command.CommandText = @"
                BEGIN 
                    AdminOperations.ToggleUserBlock(
                        :target_user_id, 
                        :admin_user_id
                    ); 
                END;";

                    command.Parameters.Add(new OracleParameter("target_user_id", targetUserId));
                    command.Parameters.Add(new OracleParameter("admin_user_id", adminId));

                    if (command.Connection.State != System.Data.ConnectionState.Open)
                        await command.Connection.OpenAsync();

                    await command.ExecuteNonQueryAsync();
                }
            }
            catch (OracleException ex) when (ex.Number == 20021)
            {
                throw new Exception("Только администратор может блокировать пользователей");
            }
            catch (OracleException ex) when (ex.Number == 20022)
            {
                throw new Exception("Нельзя заблокировать самого себя");
            }
            catch (OracleException ex) when (ex.Number == 20023)
            {
                throw new Exception("Пользователь не найден");
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка блокировки пользователя: {ex.Message}", ex);
            }
        }

        private void AdminAccount_Button(object sender, RoutedEventArgs e)
        {
            if (AccountWindow.Instance != null) return;

            var currentUser = (Application.Current.MainWindow as MainWindow)?.CurrentUser;

            if (currentUser != null)
            {
                if (currentUser.Role == -1)
                {
                    // Получаем пользователя из DataContext кнопки
                    if (sender is Button button && button.DataContext is User selectedUser)
                    {
                        // Передаем выбранного пользователя в AccountWindow
                        AccountWindow accountWindow = new AccountWindow(selectedUser);
                        AccountWindow.Instance = accountWindow;
                        accountWindow.Show();
                    }
                }
                else
                {
                    MessageBox.Show("Только главный администратор может выполнять это действие!");
                }
            }
            else
            {
                MessageBox.Show("Вы не авторизованы!");
            }
        }

        // INotifyPropertyChanged implementation
        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}