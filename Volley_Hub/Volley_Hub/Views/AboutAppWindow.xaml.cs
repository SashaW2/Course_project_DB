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

namespace Volley_Hub.Views
{
    /// <summary>
    /// Логика взаимодействия для AboutAppWindow.xaml
    /// </summary>
    public partial class AboutAppWindow : Window
    {
        public static AboutAppWindow Instance { get; set; }

        public AboutAppWindow()
        {
            InitializeComponent();

            // Устанавливаем ссылку на экземпляр окна
            Instance = this;

            // Сбрасываем `Instance`, когда окно закрывается
            this.Closed += (s, e) => Instance = null;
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
