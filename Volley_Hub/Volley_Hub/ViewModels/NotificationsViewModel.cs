using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Volley_Hub.Commands;
using Volley_Hub.DB;
using Volley_Hub.Views;

namespace Volley_Hub.ViewModel
{
    public class NotificationsViewModel : INotifyPropertyChanged
    {
        private readonly INotificationRepository _notificationRepository;
        private readonly Func<MainWindow> _mainWindowGetter;
        public bool IsNotificationsEmpty => Notifications == null || !Notifications.Any();

        public NotificationsViewModel(
            INotificationRepository notificationRepository,
            Func<MainWindow> mainWindowGetter)
        {
            _notificationRepository = notificationRepository;
            _mainWindowGetter = mainWindowGetter;

            // Сначала создаем пустую коллекцию
            Notifications = new ObservableCollection<Notification>();

            // Инициализируем команду с обработкой ошибок
            DeleteNotificationCommand = new DeleteNotificationCommand(
                mainWindowGetter,
                async (notification) =>
                {
                    try
                    {
                        if (notification == null)
                        {
                            MessageBox.Show("Уведомление не найдено", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        // Получаем текущего пользователя
                        var mainWindow = _mainWindowGetter();
                        if (mainWindow?.CurrentUser == null)
                        {
                            MessageBox.Show("Пользователь не авторизован", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        // Передаем ID пользователя в метод удаления
                        await _notificationRepository.DeleteAsync(notification.Id, mainWindow.CurrentUser.Id);

                        // Удаляем из коллекции на UI потоке
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            var itemToRemove = Notifications.FirstOrDefault(n => n.Id == notification.Id);
                            if (itemToRemove != null)
                            {
                                Notifications.Remove(itemToRemove);
                                OnPropertyChanged(nameof(IsNotificationsEmpty));
                            }
                        });
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка удаления уведомления: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                });

            LoadNotifications();
        }

        private ObservableCollection<Notification> _notifications;
        public ObservableCollection<Notification> Notifications
        {
            get => _notifications;
            set
            {
                _notifications = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsNotificationsEmpty));
            }
        }

        private ICommand _deleteNotificationCommand;
        public ICommand DeleteNotificationCommand
        {
            get => _deleteNotificationCommand;
            set
            {
                _deleteNotificationCommand = value;
                OnPropertyChanged();
            }
        }

        private async void LoadNotifications()
        {
            var mainWindow = _mainWindowGetter();
            if (mainWindow?.CurrentUser == null) return;

            try
            {
                var notifications = await _notificationRepository.GetByUserIdAsync(mainWindow.CurrentUser.Id);

                // Обновляем коллекцию на UI потоке
                Application.Current.Dispatcher.Invoke(() =>
                {
                    Notifications = new ObservableCollection<Notification>(notifications);
                    OnPropertyChanged(nameof(IsNotificationsEmpty));
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки уведомлений: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}