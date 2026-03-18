using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Validation;
using System.Linq;
using System.Text;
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
    public partial class AddAdvertisementWindow : Window
    {
        public static AddAdvertisementWindow Instance { get; set; }
        private readonly User _currentUser;
        private readonly Action _refreshCallback;

        private readonly AdvertRepository _advertRepository;

        private readonly Advert _existingAdvert;
        private readonly bool _isEditMode;

        public AddAdvertisementWindow(User currentUser, Action refreshCallback, Advert existingAdvert = null, AdvertRepository advertRepository = null)
        {
            InitializeComponent();

            DataContext = this;

            _advertRepository = advertRepository;

            _existingAdvert = existingAdvert;
            _isEditMode = existingAdvert != null;

            Instance = this;
            Closed += (s, e) => Instance = null;
            _currentUser = currentUser;
            _refreshCallback = refreshCallback;

            if (_isEditMode)
            {
                AddCommand = new EditAdvertisementCommand(
                    () => this,
                    _currentUser,
                    _refreshCallback,
                    _existingAdvert,
                    _advertRepository
                );
            }
            else
            {
                AddCommand = new AddAdvertisementCommand(
                    () => this,
                    _currentUser,
                    _refreshCallback
                );
            }

            InitializeUIForEditMode();
        }

        private void InitializeUIForEditMode()
        {
            if (!_isEditMode) return;

            // Меняем заголовок окна
            // Меняем текст кнопки
            if (_currentUser.Language == Languagee.English)
            {
                this.Title.Text = "Update advert";
                AddButton.Content = "Save changes";
            }
            else
            {
                this.Title.Text = "Обновить объявление";
                AddButton.Content = "Сохранить изменения";
            }

            // Заполняем поля данными
            Dispatcher.Invoke(() =>
            {
                AddressTextBox.Text = _existingAdvert.Address;
                DatePicker.SelectedDate = _existingAdvert.Date;
                StartTimeTextBox.Text = _existingAdvert.StartTime.ToString(@"HH\:mm");
                EndTimeTextBox.Text = _existingAdvert.EndTime.ToString(@"HH\:mm");
                CostTextBox.Text = _existingAdvert.Cost.ToString("0.##");
                PeopleCountTextBox.Text = _existingAdvert.PeopleCount.ToString();
                DescriptionTextBox.Text = _existingAdvert.Description;

                // Устанавливаем уровень игры
                switch (_existingAdvert.GameLevel)
                {
                    case GameLevel.D1:
                        D1Button.IsChecked = true;
                        break;
                    case GameLevel.D2:
                        D2Button.IsChecked = true;
                        break;
                    case GameLevel.D3:
                        D3Button.IsChecked = true;
                        break;
                    case GameLevel.D4:
                        D4Button.IsChecked = true;
                        break;
                    case GameLevel.D4Plus:
                        D4PlusButton.IsChecked = true;
                        break;
                }
            });
        }

        public ICommand AddCommand { get; }

        public string GetAddress() => AddressTextBox.Text.Trim();
        public DateTime? GetDate() => DatePicker.SelectedDate;
        public string GetStartTime() => StartTimeTextBox.Text.Trim();
        public string GetEndTime() => EndTimeTextBox.Text.Trim();
        public string GetCost() => CostTextBox.Text.Trim();
        public string GetPeopleCount() => PeopleCountTextBox.Text.Trim();
        public string GetDescription() => DescriptionTextBox.Text.Trim();

        public GameLevel? GetSelectedGameLevel()
        {
            if (D1Button.IsChecked == true) return GameLevel.D1;
            if (D2Button.IsChecked == true) return GameLevel.D2;
            if (D3Button.IsChecked == true) return GameLevel.D3;
            if (D4Button.IsChecked == true) return GameLevel.D4;
            if (D4PlusButton.IsChecked == true) return GameLevel.D4Plus;
            return null;
        }

        public void ShowError(string message)
        {
            MessageBox.Show(message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        public void ShowSuccess()
        {
            MessageBox.Show("Объявление успешно добавлено!", "Успех",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void CloseWindow(object sender, RoutedEventArgs e) => Close();

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => DragMove();

        private void LevelButton_Checked(object sender, RoutedEventArgs e)
        {
            foreach (var button in new[] { D1Button, D2Button, D3Button, D4Button, D4PlusButton })
            {
                if (button != sender && button.IsChecked == true)
                {
                    button.IsChecked = false;
                }
            }
        }

        public void UpdateAddress(string newAddress)
        {
            Dispatcher.Invoke(() => AddressTextBox.Text = newAddress);
        }
    }
}