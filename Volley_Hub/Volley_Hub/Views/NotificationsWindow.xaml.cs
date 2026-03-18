using System;
using System.Collections.Generic;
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
using Volley_Hub.DB;

namespace Volley_Hub.Views
{
    /// <summary>
    /// Логика взаимодействия для NotificationsWindow.xaml
    /// </summary>
    public partial class NotificationsWindow : Window
    {
        public static NotificationsWindow Instance { get; set; }
        private User _currentUser;

        public NotificationsWindow(User currentUser)
        {
            InitializeComponent();

            // Устанавливаем ссылку на экземпляр окна
            Instance = this;

            // Сбрасываем `Instance`, когда окно закрывается
            this.Closed += (s, e) => Instance = null;

            _currentUser = currentUser;
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            this.DragMove();
        }

        private void CloseWindow(object sender, MouseButtonEventArgs e)
        {
            this.Close();
        }
    }
}
