using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Volley_Hub.Commands;
using Volley_Hub.DB;
using Volley_Hub.Services;

namespace Volley_Hub.Views
{
    public partial class FiltersWindow : Window
    {
        public static FiltersWindow Instance { get; set; }
        private readonly FilterParameters _initialFilters;
        public TextBox StreetTextBox => streetTextBox;
        public DatePicker DatePickerControl => datePicker;
        public TextBox StartTimeTextBoxControl => startTimeTextBox;
        public TextBox EndTimeTextBoxControl => endTimeTextBox;
        public TextBox MinPriceTextBoxControl => minPriceTextBox;
        public TextBox MaxPriceTextBoxControl => maxPriceTextBox;
        public ToggleButton NearestLocationsToggleControl => nearestLocationsToggle;
        public StackPanel LevelButtonsPanel => levelButtons;
        public string UserAddress { get; set; }

        private bool _isProgrammaticCheck = false;

        public Action<IEnumerable<Advert>> FiltersApplied;

        public FiltersWindow(FilterParameters initialFilters = null)
        {
            InitializeComponent();
 
            _initialFilters = initialFilters ?? new FilterParameters();
            // Устанавливаем ссылку на экземпляр окна
            Instance = this;

            // Сбрасываем `Instance`, когда окно закрывается
            this.Closed += (s, e) => Instance = null;

            this.DataContext = this;

            InitializeFilters();
        }

        private void InitializeFilters()
        {
            _isProgrammaticCheck = true;

            // Установка даты
            if (_initialFilters.SelectedDate.HasValue)
            {
                datePicker.SelectedDate = _initialFilters.SelectedDate.Value;
            }

            streetTextBox.Text = _initialFilters.Street;

            // Установка уровней игры
            foreach (var level in _initialFilters.SelectedLevels)
            {
                var btn = levelButtons.Children
                    .OfType<ToggleButton>()
                    .FirstOrDefault(b => b.Content.ToString() == level.ToString().Replace("Plus", "+"));

                if (btn != null) btn.IsChecked = true;
            }

            // Установка времени и цены
            startTimeTextBox.Text = _initialFilters.StartTime?.ToString(@"hh\:mm") ?? "00:00";
            endTimeTextBox.Text = _initialFilters.EndTime?.ToString(@"hh\:mm") ?? "23:59";
            minPriceTextBox.Text = _initialFilters.MinPrice?.ToString() ?? "0";
            maxPriceTextBox.Text = _initialFilters.MaxPrice?.ToString() ?? "100";

            if (_initialFilters.UseNearestLocations)
            {
                nearestLocationsToggle.IsChecked = true;
                UserAddress = _initialFilters.UserLocation;
            }

            _isProgrammaticCheck = false;
        }

        public async void nearestLocationsToggle_Checked(object sender, RoutedEventArgs e)
        {
            if (_isProgrammaticCheck) return;

            if (Application.Current.MainWindow is MainWindow mainWindow
                && mainWindow.CurrentUser != null)
            {
                string title = mainWindow.CurrentUser.Language == Languagee.Russian ? "Укажите ваше местоположение" : "Specify your location";

                var dialog = new NotificationDialog
                {
                    DialogTitle = title,
                    MessageTextBox = { Text = UserAddress }
                };

                if (dialog.ShowDialog() != true)
                {
                    nearestLocationsToggle.IsChecked = false;
                    return;
                }

                var address = dialog.Message.Trim();
                if (string.IsNullOrWhiteSpace(address))
                {
                    MessageBox.Show("Адрес не может быть пустым");
                    return;
                }

                var result = await AddressValidator.ValidateAddressAsync(address);
                if (!result.IsValid)
                {
                    MessageBox.Show(result.ErrorMessage);
                    nearestLocationsToggle.IsChecked = false;
                    return;
                }

                nearestLocationsToggle.IsChecked = true;
                UserAddress = result.NormalizedAddress;
            }
        }

        public ICommand ApplyFilterCommand => new ApplyFilterCommand(() => this);

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            this.DragMove();
        }

        private void CloseWindow(object sender, MouseButtonEventArgs e)
        {
            this.Close();
        }

        private void ClearFilters_Click(object sender, RoutedEventArgs e)
        {
            if (Application.Current.MainWindow is MainWindow mainWindow
                && mainWindow.CurrentUser == null) 
            { 
                MessageBox.Show("Необходимо авторизоваться!");
                return;
            }

            // Сброс UI элементов
            streetTextBox.Text = null;
            datePicker.SelectedDate = null;
            startTimeTextBox.Text = "00:00";
            endTimeTextBox.Text = "23:59";
            minPriceTextBox.Text = "0";
            maxPriceTextBox.Text = "100";

            foreach (var btn in levelButtons.Children.OfType<ToggleButton>())
                btn.IsChecked = false;

            nearestLocationsToggle.IsChecked = false;

            // Сброс сохранённых фильтров
            if (Application.Current.MainWindow is MainWindow _mainWindow)
            {
                _mainWindow.CurrentUser.SavedFilters = null;
                _mainWindow.RefreshAdverts();
            }
        }
    }
}