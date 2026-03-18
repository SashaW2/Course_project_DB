using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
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
    /// Логика взаимодействия для RegistrationWindow.xaml
    /// </summary>
    public partial class RegistrationWindow : Window
    {
        public static RegistrationWindow Instance { get; set; }
        private bool isPasswordVisible = false;
        private bool isConfirmPasswordVisible = false; 
        private readonly UserRepository _userRepository;
        public ICommand RegisterCommand { get; }

        public RegistrationWindow()
        {
            InitializeComponent();

            // Устанавливаем ссылку на экземпляр окна
            Instance = this;

            // Сбрасываем `Instance`, когда окно закрывается
            this.Closed += (s, e) => Instance = null;

            _userRepository = new UserRepository(new AppDbContext());

            RegisterCommand = new RegistrationCommand(() => this);
            DataContext = this;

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
                ConfirmEyeImage.Source = new BitmapImage(new Uri("D:\\Университет\\3 курс\\1 семестр\\Базы данных\\Курсовой проект\\Images\\hide.png"));
            }
        }

        private void UpdateEyeImage()
        {
            var mainWindow = Application.Current.MainWindow as MainWindow;
            var theme = mainWindow?.CurrentUser?.Theme ?? Theme.Light;

            string imageNamePassword;
            string imageNameConfirmPassword;

            if (isPasswordVisible)
            {
                imageNamePassword = theme == Theme.Dark ? "view-white.png" : "view.png";
            }
            else
            {
                imageNamePassword = theme == Theme.Dark ? "hide-white.png" : "hide.png";
            }

            if(isConfirmPasswordVisible)
            {
                imageNameConfirmPassword = theme == Theme.Dark ? "view-white.png" : "view.png";
            }
            else
            {
                imageNameConfirmPassword = theme == Theme.Dark ? "hide-white.png" : "hide.png";
            }

            EyeImage.Source = new BitmapImage(new Uri($"D:\\Университет\\3 курс\\1 семестр\\Базы данных\\Курсовой проект\\Images\\{imageNamePassword}"));
            ConfirmEyeImage.Source = new BitmapImage(new Uri($"D:\\Университет\\3 курс\\1 семестр\\Базы данных\\Курсовой проект\\Images\\{imageNameConfirmPassword}"));
        }

        private void TogglePasswordVisibility(object sender, RoutedEventArgs e)
        {
            isPasswordVisible = !isPasswordVisible;

            if (isPasswordVisible)
            {
                // Показываем пароль
                PasswordTextBox.Text = PasswordBox.Password;
                PasswordTextBox.Visibility = Visibility.Visible;
                PasswordBox.Visibility = Visibility.Collapsed;
            }
            else
            {
                // Скрываем пароль
                PasswordBox.Password = PasswordTextBox.Text;
                PasswordBox.Visibility = Visibility.Visible;
                PasswordTextBox.Visibility = Visibility.Collapsed;
            }

            UpdateEyeImage(); // Обновляем иконку после изменения состояния
        }

        private void ToggleConfirmPasswordVisibility(object sender, RoutedEventArgs e)
        {
            isConfirmPasswordVisible = !isConfirmPasswordVisible;

            if (isConfirmPasswordVisible)
            {
                // Показываем подтверждение пароля
                ConfirmPasswordTextBox.Text = ConfirmPasswordBox.Password;
                ConfirmPasswordTextBox.Visibility = Visibility.Visible;
                ConfirmPasswordBox.Visibility = Visibility.Collapsed;
            }
            else
            {
                // Скрываем подтверждение пароля
                ConfirmPasswordBox.Password = ConfirmPasswordTextBox.Text;
                ConfirmPasswordBox.Visibility = Visibility.Visible;
                ConfirmPasswordTextBox.Visibility = Visibility.Collapsed;
            }

            UpdateEyeImage(); // Обновляем иконку после изменения состояния
        }

        private void LevelButton_Checked(object sender, RoutedEventArgs e)
        {
            // Сбрасываем выбор всех других кнопок
            foreach (var button in new[] { D1Button, D2Button, D3Button, D4Button, D4PlusButton })
            {
                if (button != sender)
                {
                    button.IsChecked = false;
                }
            }
        }

        private void CloseWindow(object sender, MouseButtonEventArgs e)
        {
            this.Close();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            this.DragMove();
        }

        // Методы для получения данных
        public string GetName() => NameTextBox.Text.Trim();
        public string GetEmail() => EmailTextBox.Text.Trim();
        public string GetPhone() => PhoneTextBox.Text.Trim();
        public string GetPassword() => isPasswordVisible ? PasswordTextBox.Text : PasswordBox.Password;
        public string GetConfirmPassword() => isConfirmPasswordVisible ? ConfirmPasswordTextBox.Text : ConfirmPasswordBox.Password;
        public GameLevel? GetSelectedGameLevel()
        {
            if (D1Button.IsChecked == true) return GameLevel.D1;
            if (D2Button.IsChecked == true) return GameLevel.D2;
            if (D3Button.IsChecked == true) return GameLevel.D3;
            if (D4Button.IsChecked == true) return GameLevel.D4;
            if (D4PlusButton.IsChecked == true) return GameLevel.D4Plus;
            return null;
        }

        // Методы для отображения ошибок
        public void ShowErrors(IEnumerable<string> errors)
        {
            MessageBox.Show(string.Join("\n\n", errors), "Ошибки валидации",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }

        public void ShowError(string message)
        {
            MessageBox.Show(message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        public void ShowSuccess()
        {
            MessageBox.Show("Регистрация прошла успешно!", "Успех",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
