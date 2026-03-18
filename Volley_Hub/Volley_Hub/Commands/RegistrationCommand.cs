using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Volley_Hub.DB;
using Volley_Hub.Views;
using BCrypt.Net;

namespace Volley_Hub.Commands
{
    public class RegistrationCommand : RelayCommand<RegistrationWindow>
    {
        private readonly UserRepository _userRepository;

        public RegistrationCommand(Func<RegistrationWindow> windowGetter)
            : base(windowGetter)
        {
            _userRepository = new UserRepository(new AppDbContext());
        }

        protected override async Task ExecuteAsync(RegistrationWindow window, object parameter)
        {
            try
            {
                var (isValid, errors) = ValidateInputs(window);
                if (!isValid)
                {
                    var errorMessage = new StringBuilder("Ошибки:\n");
                    foreach (var error in errors)
                    {
                        errorMessage.AppendLine($"• {error}");
                    }
                    window.ShowError(errorMessage.ToString());
                    return;
                }

                if (await _userRepository.GetUserByEmailAsync(window.GetEmail()) != null)
                {
                    window.ShowError("Ошибки:\n• Пользователь с таким email уже существует!");
                    return;
                }

                var newUser = CreateUser(window);
                await _userRepository.AddAsync(newUser);

                window.ShowSuccess();
                window.Close();
            }
            catch (Exception ex)
            {
                window.ShowError($"Ошибка: {ex.Message}");
            }
        }

        private (bool isValid, List<string> errors) ValidateInputs(RegistrationWindow window)
        {
            var errors = new List<string>();

            // Валидация имени
            if (string.IsNullOrWhiteSpace(window.GetName()) || window.GetName().Length > 100)
                errors.Add("Имя должно содержать от 1 до 100 символов");

            // Валидация email
            if (!Regex.IsMatch(window.GetEmail(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$") || window.GetEmail().Length > 100)
                errors.Add("Некорректный формат email");

            // Валидация телефона
            if (!Regex.IsMatch(window.GetPhone(), @"^\+375 \d{2} \d{3}-\d{2}-\d{2}$"))
                errors.Add("Телефон должен быть в формате: +375 29 123-45-67");

            // Валидация уровня игры
            if (window.GetSelectedGameLevel() == null)
                errors.Add("Выберите уровень игры");

            // Валидация пароля
            if (window.GetPassword().Length < 8)
                errors.Add("Пароль должен содержать минимум 8 символов");

            if (window.GetPassword() != window.GetConfirmPassword())
                errors.Add("Пароли не совпадают");

            return (errors.Count == 0, errors);
        }

        private User CreateUser(RegistrationWindow window)
        {
            return new User
            {
                Name = window.GetName(),
                Email = window.GetEmail(),
                Phone = window.GetPhone(),
                GameLevel = window.GetSelectedGameLevel().Value,
                Password = BCrypt.Net.BCrypt.HashPassword(window.GetPassword()),
                Language = Languagee.Russian,
                Theme = Theme.Light
            };
        }
    }
}
