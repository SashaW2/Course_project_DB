using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Volley_Hub.DB;
using Volley_Hub.Views;

namespace Volley_Hub.Commands
{
    public class DeleteAccountCommand : RelayCommand<AccountWindow>
    {
        private readonly UserRepository _userRepository;
        private readonly AdvertRepository _advertRepository;

        public DeleteAccountCommand(Func<AccountWindow> windowGetter) : base(windowGetter)
        {
            _userRepository = new UserRepository(new AppDbContext());
            _advertRepository = new AdvertRepository(new AppDbContext());
        }

        protected override async Task ExecuteAsync(AccountWindow window, object parameter)
        {
            try
            {
                var curUser = (Application.Current.MainWindow as MainWindow)?.CurrentUser;

                // Запрещаем админам себя удалять, кроме случая, когда главный админ удаляет админов
                if (window.CurrentUser.Role == -1 || window.CurrentUser.Role == 0)
                {
                    if (!(window.CurrentUser.Id != curUser?.Id && curUser.Role == -1))
                    {
                        MessageBox.Show("Администраторы не могут себя удалять!", "Ограничение",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }

                if (MessageBox.Show(window, "Удалить аккаунт и все данные?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

                await DeleteUserData(window);

                if (!(window.CurrentUser.Id != curUser?.Id && curUser.Role == -1))
                {
                    UpdateMainWindow();
                    ((App)Application.Current).ChangeLanguage(Languagee.Russian);
                    ((App)Application.Current).ChangeTheme(Theme.Light);
                }

                window.Close();
                MessageBox.Show("Аккаунт успешно удален");
            }
            catch (Exception ex)
            {
                HandleException(window, ex);
            }
        }

        private async Task DeleteUserData(AccountWindow window)
        {
            var adverts = await _advertRepository.GetByUserIdAsync(window.CurrentUser.Id);
            foreach (var advert in adverts)
            {
                await _advertRepository.DeleteAsync(advert.Id, window.CurrentUser.Id);
            }

            await _userRepository.DeleteAsync(window.CurrentUser.Id);
        }

        private void UpdateMainWindow()
        {
            if (Application.Current.MainWindow is MainWindow mainWindow)
            {
                mainWindow.CurrentUser = null;
                mainWindow.RefreshAdverts();
            }
        }
    }
}
