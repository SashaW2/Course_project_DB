using System.Windows;
using Volley_Hub.DB;
using System.Text.RegularExpressions;
using System.Windows.Input;
using System;
using Volley_Hub.Commands;
using System.Windows.Media.Imaging;

namespace Volley_Hub.Views
{
    public partial class AuthorizationWindow : Window
    {
        public static AuthorizationWindow Instance { get; set; }
        private bool isPasswordVisible = false;
        public AuthorizationCommand AuthCommand { get; }

        public AuthorizationWindow(MainWindow mainWindow)
        {
            InitializeComponent();
            AuthCommand = new AuthorizationCommand(() => this, mainWindow);
            DataContext = this;
            Instance = this;
            this.Closed += (s, e) => Instance = null;

            // Подписываемся на изменение темы
            ((App)Application.Current).ThemeChanged += OnThemeChanged;
            this.Closed += (s, e) =>
            {
                ((App)Application.Current).ThemeChanged -= OnThemeChanged;
                Instance = null;
            };

            LoadUserData();
        }

        private void OnThemeChanged(object sender, Theme newTheme)
        {
            UpdateEyeImage();
        }

        public void LoadUserData()
        {
            var mainWindow = Application.Current.MainWindow as MainWindow;

            if (mainWindow.CurrentUser != null && mainWindow.CurrentUser.Theme == Theme.Dark)
            {
                EyeImage.Source = new BitmapImage(new Uri("D:\\Университет\\3 курс\\1 семестр\\Базы данных\\Курсовой проект\\Images\\hide-white.png"));
            }
        }

        private void UpdateEyeImage()
        {
            var mainWindow = Application.Current.MainWindow as MainWindow;
            var theme = mainWindow?.CurrentUser?.Theme ?? Theme.Light;

            string imageName;
            if (isPasswordVisible)
            {
                imageName = theme == Theme.Dark ? "view-white.png" : "view.png";
            }
            else
            {
                imageName = theme == Theme.Dark ? "hide-white.png" : "hide.png";
            }

            EyeImage.Source = new BitmapImage(new Uri($"D:\\Университет\\3 курс\\1 семестр\\Базы данных\\Курсовой проект\\Images\\{imageName}"));
        }

        public string GetEmail() => EmailTextBox.Text.Trim();
        public string GetPassword() => isPasswordVisible ? PasswordTextBox.Text.Trim() : PasswordBox.Password.Trim();

        public void ShowError(string message)
        {
            MessageBox.Show(message,
                          "Ошибки валидации",
                          MessageBoxButton.OK,
                          MessageBoxImage.Error);
        }

        public void ShowSuccess(string message)
        {
            MessageBox.Show(message,
                          "Успех",
                          MessageBoxButton.OK,
                          MessageBoxImage.Information);
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => DragMove();

        private void CloseWindow(object sender, MouseButtonEventArgs e) => Close();

        private void TogglePasswordVisibility(object sender, RoutedEventArgs e)
        {
            isPasswordVisible = !isPasswordVisible;

            if (isPasswordVisible)
            {
                PasswordTextBox.Text = PasswordBox.Password;
                PasswordTextBox.Visibility = Visibility.Visible;
                PasswordBox.Visibility = Visibility.Collapsed;
            }
            else
            {
                PasswordBox.Password = PasswordTextBox.Text;
                PasswordBox.Visibility = Visibility.Visible;
                PasswordTextBox.Visibility = Visibility.Collapsed;
            }

            UpdateEyeImage(); // Обновляем иконку после изменения состояния
        }
    }
}