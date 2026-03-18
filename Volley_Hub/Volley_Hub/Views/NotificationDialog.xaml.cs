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
    /// Логика взаимодействия для NotificationDialog.xaml
    /// </summary>
    public partial class NotificationDialog : Window
    {
        public static readonly DependencyProperty DialogTitleProperty =
            DependencyProperty.Register(
                "DialogTitle",
                typeof(string),
                typeof(NotificationDialog),
                new PropertyMetadata("Введите текст"));

        public string DialogTitle
        {
            get => (string)GetValue(DialogTitleProperty);
            set => SetValue(DialogTitleProperty, value);
        }

        public string Message { get; private set; } = string.Empty;

        public NotificationDialog()
        {
            InitializeComponent();
            DataContext = this;
        }

        private void Send_Click(object sender, RoutedEventArgs e)
        {
            Message = MessageTextBox.Text.Trim();
            DialogResult = !string.IsNullOrEmpty(Message);
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            this.DragMove();
        }
    }
}