using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using BCrypt.Net;
using Volley_Hub.DB;
using Volley_Hub.Views;

namespace Volley_Hub.Commands
{
    public class SaveCommand : RelayCommand<AccountWindow>
    {
        private readonly UserRepository _userRepository;

        public SaveCommand(Func<AccountWindow> windowGetter) : base(windowGetter)
        {
            _userRepository = new UserRepository(new AppDbContext());
        }

        protected override async Task ExecuteAsync(AccountWindow window, object parameter)
        {
            try
            {
                if (window.CurrentUser == null)
                {
                    window.ShowError("Ошибки:\n• Пользователь не найден");
                    return;
                }

                var (name, email, phone, currentPassword, newPassword, confirmPassword) = GetUserInput(window);

                var errors = new List<string>();
                errors.AddRange(ValidateUserData(name, email, phone));
                errors.AddRange(ValidatePasswords(currentPassword, newPassword, confirmPassword, window.CurrentUser.Password));
                errors.AddRange(await CheckEmailUniqueness(window, email));

                if (errors.Any())
                {
                    window.ShowError(FormatErrors(errors));
                    return;
                }

                // ВАЖНО: Сначала обновляем объект User
                UpdateUserData(window, name, email, phone, newPassword);

                // Затем сохраняем в БД
                await _userRepository.UpdateAsync(window.CurrentUser);

                window.ShowSuccess();
            }
            catch (Exception ex)
            {
                HandleException(window, ex);
            }
        }

        private void UpdateUserData(AccountWindow window, string name, string email,
            string phone, string newPassword)
        {
            // 1. Обновляем свойства пользователя
            window.CurrentUser.Name = name;
            window.CurrentUser.Email = email;
            window.CurrentUser.Phone = phone;
            window.CurrentUser.GameLevel = window.GetSelectedGameLevel();
            window.CurrentUser.Language = window.GetSelectedLanguage();
            window.CurrentUser.Theme = window.GetSelectedTheme();

            // 2. ВАЖНО: Если пароль меняется - обновляем, иначе оставляем старый
            if (!string.IsNullOrEmpty(newPassword))
            {
                window.CurrentUser.Password = BCrypt.Net.BCrypt.HashPassword(newPassword);
            }
            // Если пароль не меняется, НЕ трогаем поле Password!

            // 3. Обновляем UI
            window.SetUserData(name, email, phone,
                window.GetSelectedGameLevel(),
                window.GetSelectedLanguage(),
                window.GetSelectedTheme());
        }

        private (string name, string email, string phone, string currentPassword, string newPassword, string confirmPassword)
            GetUserInput(AccountWindow window)
        {
            return (
                window.GetName(),
                window.GetEmail(),
                window.GetPhone(),
                window.GetCurrentPassword(),
                window.GetNewPassword(),
                window.GetConfirmNewPassword()
            );
        }

        private List<string> ValidateUserData(string name, string email, string phone)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
                errors.Add("Имя должно содержать от 1 до 100 символов");

            if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$") || email.Length > 100)
                errors.Add("Некорректный формат email");

            if (!Regex.IsMatch(phone, @"^\+375 \d{2} \d{3}-\d{2}-\d{2}$"))
                errors.Add("Телефон должен быть в формате: +375 29 123-45-67");

            return errors;
        }

        private List<string> ValidatePasswords(string currentPassword, string newPassword,
            string confirmPassword, string storedHash)
        {
            var errors = new List<string>();

            // Проверка заполненности полей
            bool anyPasswordFieldFilled = !string.IsNullOrEmpty(currentPassword)
                                       || !string.IsNullOrEmpty(newPassword)
                                       || !string.IsNullOrEmpty(confirmPassword);

            bool allPasswordFieldsFilled = !string.IsNullOrEmpty(currentPassword)
                                        && !string.IsNullOrEmpty(newPassword)
                                        && !string.IsNullOrEmpty(confirmPassword);

            if (anyPasswordFieldFilled && !allPasswordFieldsFilled)
            {
                errors.Add("Все поля пароля должны быть заполнены для изменения");
                return errors; // Возвращаем сразу, остальные проверки не имеют смысла
            }

            // Если все поля пустые - пароль не меняем
            if (!anyPasswordFieldFilled) return errors;

            // Проверка текущего пароля
            if (!BCrypt.Net.BCrypt.Verify(currentPassword, storedHash))
                errors.Add("Неверный текущий пароль");

            // Валидация нового пароля
            if (newPassword.Length < 8)
                errors.Add("Новый пароль должен содержать минимум 8 символов");

            if (newPassword == currentPassword)
                errors.Add("Новый пароль должен отличаться от текущего");

            if (newPassword != confirmPassword)
                errors.Add("Новый пароль и подтверждение не совпадают");

            return errors;
        }

        private async Task<List<string>> CheckEmailUniqueness(AccountWindow window, string email)
        {
            var errors = new List<string>();

            if (email != window.CurrentUser.Email)
            {
                var existingUser = await _userRepository.GetUserByEmailAsync(email);
                if (existingUser != null)
                    errors.Add("Пользователь с таким email уже существует!");
            }

            return errors;
        }

        private string FormatErrors(List<string> errors)
        {
            return "Ошибки:\n• " + string.Join("\n• ", errors);
        }

        private void HandleException(AccountWindow window, Exception ex)
        {
            window.ShowError($"Критическая ошибка:\n• {ex.Message}\n\n" +
                           "Проверьте подключение к интернету и повторите попытку.");
        }
    }
}