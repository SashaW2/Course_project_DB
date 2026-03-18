using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Volley_Hub.DB;
using System.Windows;
using Volley_Hub.Views;

namespace Volley_Hub.Commands
{
    public class AuthorizationCommand : RelayCommand<AuthorizationWindow>
    {
        private readonly UserRepository _userRepository;
        private readonly MainWindow _mainWindow;

        public AuthorizationCommand(Func<AuthorizationWindow> windowGetter, MainWindow mainWindow)
            : base(windowGetter)
        {
            _userRepository = new UserRepository(new AppDbContext());
            _mainWindow = mainWindow;
        }

        protected override async Task ExecuteAsync(AuthorizationWindow window, object parameter)
        {
            try
            {
                if (_mainWindow.DetailsFrame.Visibility == System.Windows.Visibility.Visible) _mainWindow.ReturnToMain();

                var (isValid, errors) = ValidateInputs(window);
                if (!isValid)
                {
                    ShowValidationErrors(window, errors);
                    return;
                }

                var user = await _userRepository.GetUserByEmailAsync(window.GetEmail());

                if (user == null)
                {
                    window.ShowError("Пользователь не найден");
                    return;
                }

                // Правильная проверка пароля
                bool isPasswordCorrect = BCrypt.Net.BCrypt.Verify(
                    window.GetPassword(),
                    user.Password
                );

                if (!isPasswordCorrect)
                {
                    window.ShowError("Неверный пароль");
                    return;
                }

                if (user.IsBlocked)
                {
                    MessageBox.Show("Вы были заблокированы!");
                    return;
                }

                _mainWindow.CurrentUser = user;

                // ВАЖНО: Проверяем роль пользователя из базы данных
                // Если Role = 0 (admin) или Role = -1 (super_admin), то устанавливаем IsAdmin = true
                _mainWindow.IsAdmin = user.Role == 0 || user.Role == -1;

                ((App)Application.Current).ChangeLanguage(user.Language);
                ((App)Application.Current).ChangeTheme(user.Theme);
                _mainWindow.RefreshAdverts();

                if (_mainWindow.IsAdmin)
                {
                    window.ShowSuccess("Добро пожаловать, Администратор!");
                }
                else
                {
                    window.ShowSuccess("Успешный вход!");
                }

                foreach (Window w in Application.Current.Windows)
                {
                    if (w != _mainWindow)
                    {
                        w.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                window.ShowError($"Ошибка авторизации:\n• {ex.Message}");
            }
        }

        private (bool isValid, List<string> errors) ValidateInputs(AuthorizationWindow window)
        {
            var errors = new List<string>();

            // Валидация email
            if (!Regex.IsMatch(window.GetEmail(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                errors.Add("Некорректный формат email");

            // Валидация пароля
            if (string.IsNullOrEmpty(window.GetPassword()))
                errors.Add("Введите пароль");

            return (errors.Count == 0, errors);
        }

        private void ShowValidationErrors(AuthorizationWindow window, List<string> errors)
        {
            var errorMessage = new StringBuilder("Ошибки:\n");
            foreach (var error in errors)
            {
                errorMessage.AppendLine($"• {error}");
            }
            window.ShowError(errorMessage.ToString());
        }
    }
}
