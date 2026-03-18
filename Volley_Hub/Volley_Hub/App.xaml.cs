using Microsoft.Extensions.DependencyInjection;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls.Primitives;
using Volley_Hub.Commands;
using Volley_Hub.DB;
using Volley_Hub.Services;
using Volley_Hub.Views;

namespace Volley_Hub
{
    public partial class App : Application
    {
        private MinuteTimer _minuteTimer;
        private DateTime _lastNotificationCheck = DateTime.MinValue;
        private bool _isChecking = false;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Запуск таймера с логикой проверки каждые 60 секунд
            _minuteTimer = new MinuteTimer(async () =>
            {
                await CheckAndSendNotificationsAsync();
            });

            // Немедленная проверка при старте
            Task.Run(async () => await CheckAndSendNotificationsAsync());
        }

        private async Task CheckAndSendNotificationsAsync()
        {
            // Защита от параллельного выполнения
            if (_isChecking) return;

            _isChecking = true;

            try
            {
                // Защита от слишком частых вызовов
                if ((DateTime.Now - _lastNotificationCheck).TotalSeconds < 58)
                {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Пропускаем проверку - слишком часто");
                    return;
                }

                _lastNotificationCheck = DateTime.Now;

                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Запуск проверки уведомлений...");

                // 1. Проверяем соединение с БД
                if (await TestDatabaseConnectionAsync())
                {
                    // 2. Вызываем PL/SQL процедуру
                    await SendNotificationsViaProcedure();

                    // 3. Обновляем интерфейс
                    await Application.Current.Dispatcher.InvokeAsync(() =>
                    {
                        (Application.Current.MainWindow as MainWindow)?.RefreshAdverts();
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Ошибка: {ex.Message}");
            }
            finally
            {
                _isChecking = false;
            }
        }

        private async Task<bool> TestDatabaseConnectionAsync()
        {
            try
            {
                using (var connection = new OracleConnection(GetConnectionString()))
                {
                    await connection.OpenAsync();
                    return connection.State == ConnectionState.Open;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Ошибка соединения с БД: {ex.Message}");
                return false;
            }
        }

        private async Task SendNotificationsViaProcedure()
        {
            try
            {
                using (var connection = new OracleConnection(GetConnectionString()))
                {
                    await connection.OpenAsync();

                    using (var command = connection.CreateCommand())
                    {
                        // Вызываем PL/SQL процедуру
                        command.CommandText = @"
                            BEGIN 
                                VolleyHub_app.NotificationOperations.CheckAndSendReminderNotifications(); 
                            END;";

                        await command.ExecuteNonQueryAsync();
                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] PL/SQL процедура выполнена успешно");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Ошибка вызова PL/SQL процедуры: {ex.Message}");
            }
        }

        private string GetConnectionString()
        {
            return "DATA SOURCE=localhost:1521/VolleyHub_pdb;USER ID=VolleyHub_app;PASSWORD=2006;";
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _minuteTimer?.Dispose();
            base.OnExit(e);
        }

        public event Action<object, Theme> ThemeChanged;
        public event Action<object, Languagee> LanguageChanged;

        public void ChangeLanguage(Languagee language)
        {
            string langFile = language == Languagee.English
                ? "pack://application:,,,/Resources/Languages/English.xaml"
                : "pack://application:,,,/Resources/Languages/Russian.xaml";

            try
            {
                var newDict = new ResourceDictionary { Source = new Uri(langFile, UriKind.Absolute) };

                // Удаляем только языковые ресурсы
                var existingLang = Application.Current.Resources.MergedDictionaries
                    .Where(d => d.Source != null &&
                           d.Source.OriginalString.StartsWith("pack://application:,,,/Resources/Languages/"))
                    .ToList();

                foreach (var langDict in existingLang)
                {
                    Application.Current.Resources.MergedDictionaries.Remove(langDict);
                }

                Application.Current.Resources.MergedDictionaries.Add(newDict);

                LanguageChanged?.Invoke(this, language);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки локализации: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void ChangeTheme(Theme theme)
        {
            string themeFile = theme == Theme.Light
                ? "pack://application:,,,/Resources/Themes/LightTheme.xaml"
                : "pack://application:,,,/Resources/Themes/DarkTheme.xaml";

            var newThemeDict = new ResourceDictionary { Source = new Uri(themeFile, UriKind.Absolute) };

            // Удаляем только тематические ресурсы
            var existingThemes = Application.Current.Resources.MergedDictionaries
                .Where(d => d.Source != null &&
                       d.Source.OriginalString.StartsWith("pack://application:,,,/Resources/Themes/"))
                .ToList();

            foreach (var themeDict in existingThemes)
            {
                Application.Current.Resources.MergedDictionaries.Remove(themeDict);
            }

            Application.Current.Resources.MergedDictionaries.Add(newThemeDict);

            ThemeChanged?.Invoke(this, theme);
        }
    }
}