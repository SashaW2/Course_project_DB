using System;
using System.Threading.Tasks;
using System.Windows;
using Volley_Hub.DB;
using Volley_Hub.Views;

namespace Volley_Hub.Commands
{
    public class DeleteNotificationCommand : RelayCommand<MainWindow>
    {
        private readonly Func<Notification, Task> _deleteAction;

        public DeleteNotificationCommand(
            Func<MainWindow> windowGetter,
            Func<Notification, Task> deleteAction)
            : base(windowGetter)
        {
            _deleteAction = deleteAction;
        }

        protected override async Task ExecuteAsync(MainWindow window, object parameter)
        {
            try
            {
                // Вариант 1: параметр уже является Notification
                if (parameter is Notification notificationObject)
                {
                    await _deleteAction(notificationObject);
                    return;
                }

                // Вариант 2: параметр является ID (int)
                if (parameter is int notificationId)
                {
                    // Получаем Notification по ID
                    using (var context = new AppDbContext())
                    using (var repo = new NotificationRepository(context))
                    {
                        var notificationFromDb = await repo.GetByIdAsync(notificationId);
                        if (notificationFromDb != null)
                        {
                            await _deleteAction(notificationFromDb);
                        }
                        else
                        {
                            MessageBox.Show("Уведомление не найдено", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    return;
                }

                // Вариант 3: параметр является строкой с ID
                if (parameter is string idString && int.TryParse(idString, out int id))
                {
                    using (var context = new AppDbContext())
                    using (var repo = new NotificationRepository(context))
                    {
                        var notificationFromDb = await repo.GetByIdAsync(id);
                        if (notificationFromDb != null)
                        {
                            await _deleteAction(notificationFromDb);
                        }
                    }
                    return;
                }

                // Если ничего не подошло
                MessageBox.Show($"Не удалось определить уведомление для удаления. Тип параметра: {parameter?.GetType().Name}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении уведомления: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}