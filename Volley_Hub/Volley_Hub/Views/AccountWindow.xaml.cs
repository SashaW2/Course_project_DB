using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Volley_Hub.DB;
using System.Text.RegularExpressions;
using Volley_Hub.Commands;

namespace Volley_Hub.Views
{
    public partial class AccountWindow : Window
    {
        public static AccountWindow Instance { get; set; }
        private readonly UserRepository _userRepository;
        private User _currentUser;
        private bool _isCurrentPasswordVisible = false;
        private bool _isNewPasswordVisible = false;
        private bool _isConfirmNewPasswordVisible = false;

        public AccountWindow(User user)
        {
            InitializeComponent();
            Instance = this;
            Closed += (s, e) => Instance = null;

            _userRepository = new UserRepository(new AppDbContext());
            _currentUser = user;

            // Инициализация команд с лямбдой для получения окна
            SaveCommand = new SaveCommand(() => this);
            DeleteAccountCommand = new DeleteAccountCommand(() => this);
            ChangeUserCommand = new ChangeUserCommand(() => this);

            DataContext = this;
            LoadUserData();
        }

        public User CurrentUser => _currentUser;
        public UserRepository UserRepository => _userRepository;

        public ICommand SaveCommand { get; }
        public ICommand ChangeUserCommand { get; }
        public ICommand DeleteAccountCommand { get; }

        private void LoadUserData()
        {
            NameTextBox.Text = _currentUser.Name;
            EmailTextBox.Text = _currentUser.Email;
            PhoneTextBox.Text = _currentUser.Phone;

            switch (_currentUser.GameLevel)
            {
                case GameLevel.D1: D1Button.IsChecked = true; break;
                case GameLevel.D2: D2Button.IsChecked = true; break;
                case GameLevel.D3: D3Button.IsChecked = true; break;
                case GameLevel.D4: D4Button.IsChecked = true; break;
                case GameLevel.D4Plus: D4PlusButton.IsChecked = true; break;
            }

            // Загрузка языка
            switch (_currentUser.Language)
            {
                case Languagee.Russian: RussianButton.IsChecked = true; break;
                case Languagee.English: EnglishButton.IsChecked = true; break;
            }

            // Загрузка темы
            switch (_currentUser.Theme)
            {
                case Theme.Light: LightThemeButton.IsChecked = true; break;

                case Theme.Dark:
                    DarkThemeButton.IsChecked = true;
                    CurrentEyeImage.Source = new BitmapImage(new Uri("D:\\Университет\\3 курс\\1 семестр\\Базы данных\\Курсовой проект\\Images\\hide-white.png"));
                    NewEyeImage.Source = new BitmapImage(new Uri("D:\\Университет\\3 курс\\1 семестр\\Базы данных\\Курсовой проект\\Images\\hide-white.png"));
                    ConfirmEyeImage.Source = new BitmapImage(new Uri("D:\\Университет\\3 курс\\1 семестр\\Базы данных\\Курсовой проект\\Images\\hide-white.png"));
                    break;
            }
        }

        public string GetName() => NameTextBox.Text.Trim();
        public string GetEmail() => EmailTextBox.Text.Trim();
        public string GetPhone() => PhoneTextBox.Text.Trim();
        public string GetCurrentPassword() =>
            _isCurrentPasswordVisible ?
            CurrentPasswordTextBox.Text.Trim() :
            CurrentPasswordBox.Password.Trim();

        public string GetNewPassword() =>
            _isNewPasswordVisible ?
            NewPasswordTextBox.Text.Trim() :
            NewPasswordBox.Password.Trim();

        public string GetConfirmNewPassword() =>
            _isConfirmNewPasswordVisible ?
            ConfirmPasswordTextBox.Text.Trim() :
            ConfirmPasswordBox.Password.Trim();
        public GameLevel GetSelectedGameLevel()
        {
            if (D1Button.IsChecked == true) return GameLevel.D1;
            if (D2Button.IsChecked == true) return GameLevel.D2;
            if (D3Button.IsChecked == true) return GameLevel.D3;
            if (D4Button.IsChecked == true) return GameLevel.D4;
            return GameLevel.D4Plus;
        }
        public Languagee GetSelectedLanguage()
        {
            if (EnglishButton.IsChecked == true) return Languagee.English;
            return Languagee.Russian;
        }
        public Theme GetSelectedTheme()
        {
            if (DarkThemeButton.IsChecked == true) return Theme.Dark;
            return Theme.Light;
        }

        public void SetUserData(string name, string email, string phone, GameLevel level, Languagee language, Theme theme)
        {
            _currentUser.Name = name;
            _currentUser.Email = email;
            _currentUser.Phone = phone;
            _currentUser.GameLevel = level;
            _currentUser.Language = language;
            _currentUser.Theme = theme;
        }

        public void ShowError(string message) => MessageBox.Show(message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        public void ShowSuccess()
        {
            MessageBox.Show("Данные успешно сохранены!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // Обработчики событий UI
        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => DragMove();
        private void CloseWindow(object sender, MouseButtonEventArgs e) => Close();

        private void LevelButton_Checked(object sender, RoutedEventArgs e)
        {
            var current = (ToggleButton)sender;
            foreach (var button in new[] { D1Button, D2Button, D3Button, D4Button, D4PlusButton })
                if (button != current) button.IsChecked = false;
        }

        private void TogglePasswordVisibility(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;
            var passwordBox = FindPasswordBox(button);
            var textBox = FindTextBox(button);
            var eyeImage = FindEyeImage(button);

            // Определяем, какое поле меняем
            bool isCurrent = button.Name == "ToggleCurrentPassword";
            bool isNew = button.Name == "ToggleNewPassword";
            bool isConfirm = button.Name == "ToggleConfirmPassword";

            if (passwordBox.Visibility == Visibility.Visible)
            {
                // Переключаем на TextBox
                textBox.Text = passwordBox.Password;
                textBox.Visibility = Visibility.Visible;
                passwordBox.Visibility = Visibility.Collapsed;

                // Обновляем состояние видимости
                if (isCurrent) _isCurrentPasswordVisible = true;
                if (isNew) _isNewPasswordVisible = true;
                if (isConfirm) _isConfirmNewPasswordVisible = true;

                // Меняем иконку
                UpdateEyeImage(eyeImage, true);
            }
            else
            {
                // Переключаем на PasswordBox
                passwordBox.Password = textBox.Text;
                passwordBox.Visibility = Visibility.Visible;
                textBox.Visibility = Visibility.Collapsed;

                // Обновляем состояние видимости
                if (isCurrent) _isCurrentPasswordVisible = false;
                if (isNew) _isNewPasswordVisible = false;
                if (isConfirm) _isConfirmNewPasswordVisible = false;

                // Меняем иконку
                UpdateEyeImage(eyeImage, false);
            }
        }

        private void UpdateEyeImage(Image eyeImage, bool isVisible)
        {
            var theme = _currentUser.Theme;
            string basePath = "D:\\Университет\\3 курс\\1 семестр\\Базы данных\\Курсовой проект\\Images\\";
            string themePart = theme == Theme.Dark ? "-white" : "";
            string state = isVisible ? "view" : "hide";

            eyeImage.Source = new BitmapImage(
                new Uri($"{basePath}{state}{themePart}.png")
            );
        }

        private PasswordBox FindPasswordBox(Button button)
        {
            switch (button.Name)
            {
                case "ToggleCurrentPassword":
                    return CurrentPasswordBox;
                case "ToggleNewPassword":
                    return NewPasswordBox;
                case "ToggleConfirmPassword":
                    return ConfirmPasswordBox;
                default:
                    throw new ArgumentException("Unknown password toggle button");
            }
        }

        private TextBox FindTextBox(Button button)
        {
            switch (button.Name)
            {
                case "ToggleCurrentPassword":
                    return CurrentPasswordTextBox;
                case "ToggleNewPassword":
                    return NewPasswordTextBox;
                case "ToggleConfirmPassword":
                    return ConfirmPasswordTextBox;
                default:
                    throw new ArgumentException("Unknown password toggle button");
            }
        }

        private Image FindEyeImage(Button button)
        {
            switch (button.Name)
            {
                case "ToggleCurrentPassword":
                    return CurrentEyeImage;
                case "ToggleNewPassword":
                    return NewEyeImage;
                case "ToggleConfirmPassword":
                    return ConfirmEyeImage;
                default:
                    throw new ArgumentException("Unknown password toggle button");
            }
        }

        private void LanguageButton_Checked(object sender, RoutedEventArgs e)
        {
            var current = (ToggleButton)sender;
            foreach (var button in new[] { EnglishButton, RussianButton })
                if (button != current) button.IsChecked = false;

            Languagee selectedLanguage = EnglishButton.IsChecked == true ? Languagee.English : Languagee.Russian;
            ((App)Application.Current).ChangeLanguage(selectedLanguage);

            // Обновляем настройки пользователя
            _currentUser.Language = selectedLanguage;
        }


        private void ThemeButton_Checked(object sender, RoutedEventArgs e)
        {
            var current = (ToggleButton)sender;
            foreach (var button in new[] { LightThemeButton, DarkThemeButton })
                if (button != current) button.IsChecked = false;

            Theme selectedTheme = LightThemeButton.IsChecked == true ? Theme.Light : Theme.Dark;
            string themeSuffix = selectedTheme == Theme.Dark ? "-white" : "";

            // Обновляем иконки для всех полей
            UpdateEyeImageState(CurrentEyeImage, _isCurrentPasswordVisible, themeSuffix);
            UpdateEyeImageState(NewEyeImage, _isNewPasswordVisible, themeSuffix);
            UpdateEyeImageState(ConfirmEyeImage, _isConfirmNewPasswordVisible, themeSuffix);

            // Сохраняем настройки
            _currentUser.Theme = selectedTheme;

            ((App)Application.Current).ChangeTheme(selectedTheme);
        }

        private void UpdateEyeImageState(Image eyeImage, bool isPasswordVisible, string themeSuffix)
        {
            string imageState = isPasswordVisible ? "view" : "hide";
            string imagePath = $"D:\\Университет\\3 курс\\1 семестр\\Базы данных\\Курсовой проект\\Images\\{imageState}{themeSuffix}.png";

            eyeImage.Source = new BitmapImage(new Uri(imagePath));
        }
    }
}