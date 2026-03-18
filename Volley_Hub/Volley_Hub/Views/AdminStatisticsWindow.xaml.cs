using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Volley_Hub.DB;

namespace Volley_Hub.Views
{
    public partial class AdminStatisticsWindow : Window, INotifyPropertyChanged
    {
        private readonly AdvertRepository _advertRepo = new AdvertRepository(new AppDbContext());
        private readonly UserRepository _userRepo = new UserRepository(new AppDbContext());

        public static AdminStatisticsWindow Instance { get; set; }

        public string MostPopularAddress { get; set; }
        public string MostPopularLevel { get; set; }
        public string AverageCost { get; set; }
        public int AdsLastMonth { get; set; }
        public int TotalUsers { get; set; }
        public int BlockedUsers { get; set; }

        public AdminStatisticsWindow()
        {
            InitializeComponent();
            LoadData();

            // Устанавливаем ссылку на экземпляр окна
            Instance = this;

            // Сбрасываем `Instance`, когда окно закрывается
            this.Closed += (s, e) => Instance = null;

            DataContext = this;
        }

        private async void LoadData()
        {
            try
            {
                // Самая популярная площадка
                var addresses = await _advertRepo.GetAllAsync();
                MostPopularAddress = addresses
                    .GroupBy(a => a.Address)
                    .OrderByDescending(g => g.Count())
                    .FirstOrDefault()?.Key ?? "Нет данных";

                // Самый популярный уровень
                MostPopularLevel = addresses
                    .GroupBy(a => a.GameLevel)
                    .OrderByDescending(g => g.Count())
                    .Select(g => g.Key.ToString())
                    .FirstOrDefault() ?? "Нет данных";


                // Средняя стоимость
                var averageCostValue = addresses.Any() ? addresses.Average(a => a.Cost) : 0;
                AverageCost = $"{averageCostValue:0.00} руб.";


                // Объявления за месяц
                AdsLastMonth = addresses.Count(a => a.CreatedDate >= DateTime.Now.AddMonths(-1));

                // Пользователи
                var users = await _userRepo.GetAllAsync();
                var usrs = users.Where(user => user.Role != -1 && user.Role != 0);
                TotalUsers = usrs.Count();
                BlockedUsers = usrs.Count(u => u.IsBlocked);

                OnPropertyChanged(nameof(MostPopularAddress));
                OnPropertyChanged(nameof(MostPopularLevel));
                OnPropertyChanged(nameof(AverageCost));
                OnPropertyChanged(nameof(AdsLastMonth));
                OnPropertyChanged(nameof(TotalUsers));
                OnPropertyChanged(nameof(BlockedUsers));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}");
            }
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }

        private void CloseWindow(object sender, MouseButtonEventArgs e)
        {
            Close();
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}