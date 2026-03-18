using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Volley_Hub.DB;
using Volley_Hub.Services;

namespace Volley_Hub.Views
{
    public partial class AdvertCard : UserControl
    {
        public AdvertCard()
        {
            InitializeComponent();
            Loaded += AdvertCard_Loaded;
            Unloaded += AdvertCard_Unloaded;
        }

        private void AdvertCard_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateButtonsVisibility();

            // Загружаем актуальный счетчик при загрузке карточки
            RefreshParticipantsCount();

            // Подписываемся на изменения свойств Advert
            if (DataContext is Advert advert)
            {
                advert.PropertyChanged += Advert_PropertyChanged;

                // Подписываемся на изменения коллекции участников
                if (advert.Participants != null)
                {
                    var collection = advert.Participants as INotifyCollectionChanged;
                    if (collection != null)
                    {
                        collection.CollectionChanged += Participants_CollectionChanged;
                    }
                }
            }
        }

        private void AdvertCard_Unloaded(object sender, RoutedEventArgs e)
        {
            // Отписываемся от событий при выгрузке
            if (DataContext is Advert advert)
            {
                advert.PropertyChanged -= Advert_PropertyChanged;

                if (advert.Participants != null)
                {
                    var collection = advert.Participants as INotifyCollectionChanged;
                    if (collection != null)
                    {
                        collection.CollectionChanged -= Participants_CollectionChanged;
                    }
                }
            }
        }

        private void Advert_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            // Обновляем UI при изменении свойств Advert
            if (e.PropertyName == nameof(Advert.ParticipantsCount) ||
                e.PropertyName == nameof(Advert.Participants))
            {
                Dispatcher.Invoke(() =>
                {
                    UpdateButtonsVisibility();
                });
            }
        }

        private void Participants_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            // Обновляем UI при изменении коллекции участников
            Dispatcher.Invoke(() =>
            {
                UpdateButtonsVisibility();

                // Обновляем счетчик участников
                if (DataContext is Advert advert)
                {
                    advert.UpdateParticipantsCount();
                }
            });
        }

        public async void UpdateButtonsVisibility()
        {
            // НЕ блокируем UI поток - используем асинхронный подход
            if (!(DataContext is Advert advert))
            {
                return;
            }

            try
            {
                // Получаем главное окно безопасно
                await Application.Current.Dispatcher.InvokeAsync(async () =>
                {
                    var mainWindow = Application.Current.MainWindow as MainWindow;
                    if (mainWindow?.CurrentUser == null || mainWindow?.CurrentUser.Role == -1 || mainWindow?.CurrentUser.Role == 0)
                    {
                        // Неавторизованный пользователь видит только кнопку записи
                        SignUpButton.Visibility = Visibility.Visible;
                        SignUpButton.Content = FindResource("SignUp");
                        UnsubscribeButton.Visibility = Visibility.Collapsed;
                        CreatorButtons.Visibility = Visibility.Collapsed;
                        return;
                    }

                    bool isCreator = advert.UserId == mainWindow.CurrentUser.Id;
                    bool isAdmin = mainWindow.IsAdmin;

                    // Используем существующее значение счетчика
                    int participantsCount = advert.ParticipantsCount;
                    bool isFull = participantsCount >= advert.PeopleCount;

                    // ВАЖНО: Создатель или администратор ВСЕГДА видят кнопки редактирования и удаления
                    CreatorButtons.Visibility = (isCreator || isAdmin) ? Visibility.Visible : Visibility.Collapsed;

                    // Проверяем статус записи пользователя на объявление
                    try
                    {
                        using (var context = new AppDbContext())
                        using (var repo = new AdvertParticipantRepository(context))
                        {
                            bool isParticipant = await repo.IsUserParticipantAsync(advert.Id, mainWindow.CurrentUser.Id);

                            // Логика для кнопок записи/отписки
                            if (isParticipant)
                            {
                                // Пользователь уже записан
                                UnsubscribeButton.Visibility = Visibility.Visible;
                                UnsubscribeButton.Content = FindResource("Unsubscribe");
                                SignUpButton.Visibility = Visibility.Collapsed;
                            }
                            else
                            {
                                // Пользователь не записан
                                UnsubscribeButton.Visibility = Visibility.Collapsed;
                                SignUpButton.Visibility = Visibility.Visible;

                                // Определяем текст кнопки в зависимости от свободных мест
                                if (isFull)
                                {
                                    // Все места заняты - показываем "Подписаться"
                                    SignUpButton.Content = FindResource("Subscribe");
                                }
                                else
                                {
                                    // Есть свободные места - показываем "Записаться"
                                    SignUpButton.Content = FindResource("SignUp");
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Ошибка проверки участника: {ex.Message}");
                        // В случае ошибки показываем кнопку записи по умолчанию
                        UnsubscribeButton.Visibility = Visibility.Collapsed;
                        SignUpButton.Visibility = Visibility.Visible;
                        SignUpButton.Content = FindResource("SignUp");
                    }
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка в UpdateButtonsVisibility: {ex.Message}");
            }
        }

        public async Task RefreshAdvertData()
        {
            if (!(DataContext is Advert advert)) return;

            try
            {
                using (var context = new AppDbContext())
                using (var repo = new AdvertParticipantRepository(context))
                {
                    var count = await repo.GetParticipantsCountByAdvertIdAsync(advert.Id);

                    await Dispatcher.InvokeAsync(() =>
                    {
                        advert.SetParticipantsCount(count);
                        advert.OnPropertyChanged(nameof(Advert.ParticipantsCount));
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка обновления advert {advert?.Id}: {ex.Message}");
            }
        }

        public async void RefreshParticipantsCount()
        {
            if (DataContext is Advert advert)
            {
                try
                {
                    using (var context = new AppDbContext())
                    using (var repo = new AdvertParticipantRepository(context))
                    {
                        var count = await repo.GetParticipantsCountByAdvertIdAsync(advert.Id);

                        // Обновляем UI
                        await Dispatcher.InvokeAsync(() =>
                        {
                            advert.ParticipantsCount = count;
                        });
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Ошибка обновления счетчика в карточке: {ex.Message}");
                }
            }
        }

        private void SignUpButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is Advert advert &&
                Application.Current.MainWindow is MainWindow mainWindow)
            {
                if (mainWindow.CurrentUser == null)
                {
                    MessageBox.Show("Необходимо авторизоваться!");
                    return;
                }

                if (mainWindow.CurrentUser.Role == -1)
                {
                    MessageBox.Show("Главный администратор не может записываться на объявления!");
                    return;
                }

                mainWindow.ShowDetailsPage(advert);
            }
        }

        private void UnsubscribeButton_Click(object sender, RoutedEventArgs e)
        {
            SignUpButton_Click(sender, e);
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is Advert advert)
            {
                var mainWindow = Application.Current.MainWindow as MainWindow;
                if (mainWindow == null) return;

                // Проверяем, является ли пользователь создателем объявления
                if (advert.UserId != mainWindow.CurrentUser.Id)
                {
                    MessageBox.Show("Вы не являетесь создателем этого объявления!",
                                  "Ошибка",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Error);
                    return;
                }

                // Создаем полную дату и время начала события
                DateTime eventDateTime = advert.EventDate.Date.Add(advert.StartTime.TimeOfDay);

                // Вычисляем оставшееся время
                TimeSpan timeLeft = eventDateTime - DateTime.Now;

                if (timeLeft.TotalHours <= 2)
                {
                    MessageBox.Show("Редактирование запрещено! Нельзя изменять объявление менее чем за 2 часа до начала игры.",
                                  "Ошибка",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Warning);
                    return;
                }

                // Создаем новый репозиторий для окна редактирования
                using (var context = new AppDbContext())
                {
                    var advertRepository = new AdvertRepository(context);

                    var editWindow = new AddAdvertisementWindow(
                        currentUser: mainWindow.CurrentUser,
                        refreshCallback: mainWindow.RefreshAdverts,
                        advert,
                        advertRepository
                    );
                    editWindow.Show();
                }
            }
        }

        private async void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is Advert advert)
            {
                // Получаем главное окно и текущего пользователя
                var mainWindow = Application.Current.MainWindow as MainWindow;
                if (mainWindow?.CurrentUser == null)
                {
                    MessageBox.Show("Необходимо авторизоваться!", "Ошибка",
                                  MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Создаем полную дату и время начала события
                DateTime eventDateTime = advert.EventDate.Date.Add(advert.StartTime.TimeOfDay);

                // Вычисляем оставшееся время
                TimeSpan timeLeft = eventDateTime - DateTime.Now;

                if (timeLeft.TotalHours <= 2)
                {
                    MessageBox.Show("Удаление запрещено! Нельзя удалить объявление менее чем за 2 часа до начала игры.",
                                  "Ошибка",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Warning);
                    return;
                }

                // Проверяем, является ли пользователь создателем объявления
                bool isCreator = advert.UserId == mainWindow.CurrentUser.Id;

                if (!isCreator)
                {
                    // Проверяем, является ли пользователь администратором
                    using (var context = new AppDbContext())
                    {
                        var userRepository = new UserRepository(context);
                        bool isAdmin = await userRepository.IsUserAdminAsync(mainWindow.CurrentUser.Id);

                        if (!isAdmin)
                        {
                            MessageBox.Show("Вы не являетесь создателем этого объявления!",
                                          "Ошибка",
                                          MessageBoxButton.OK,
                                          MessageBoxImage.Error);
                            return;
                        }
                    }
                }

                // ЗАПРОС ПОДТВЕРЖДЕНИЯ УДАЛЕНИЯ
                var result = MessageBox.Show("Вы действительно хотите удалить это объявление?", "Подтверждение удаления",
                                            MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes) return;

                try
                {
                    Debug.WriteLine($"Попытка удаления объявления ID={advert.Id}, адрес: {advert.Address}");
                    Debug.WriteLine($"Текущий пользователь ID: {mainWindow.CurrentUser.Id}");

                    using (var context = new AppDbContext())
                    {
                        Debug.WriteLine("Создан контекст БД");

                        var advertRepository = new AdvertRepository(context);
                        Debug.WriteLine("Создан репозиторий");

                        // Удаляем объявление через существующий метод DeleteAsync
                        await advertRepository.DeleteAsync(advert.Id, mainWindow.CurrentUser.Id);
                        Debug.WriteLine("DeleteAsync завершен");
                    }

                    // Обновляем интерфейс
                    mainWindow?.RefreshAdverts();

                    MessageBox.Show("Объявление успешно удалено!", "Успех",
                                  MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    var errorDetails = new StringBuilder();
                    errorDetails.AppendLine($"Ошибка при удалении: {ex.Message}");

                    Exception current = ex;
                    int depth = 0;
                    while (current.InnerException != null && depth < 5)
                    {
                        current = current.InnerException;
                        errorDetails.AppendLine($"\nВнутренняя ошибка (уровень {depth + 1}): {current.Message}");
                        errorDetails.AppendLine($"Тип: {current.GetType().FullName}");
                        depth++;
                    }

                    errorDetails.AppendLine($"\nStackTrace:");
                    errorDetails.AppendLine(ex.StackTrace);

                    Debug.WriteLine(errorDetails.ToString());

                    MessageBox.Show(errorDetails.ToString(), "Ошибка удаления",
                                  MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}