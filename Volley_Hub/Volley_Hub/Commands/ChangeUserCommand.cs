using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Volley_Hub.Views;

namespace Volley_Hub.Commands
{
    public class ChangeUserCommand : RelayCommand<AccountWindow>
    {
        public ChangeUserCommand(Func<AccountWindow> windowGetter) : base(windowGetter) { }

        protected override async Task ExecuteAsync(AccountWindow window, object parameter)
        {
            try
            {
                if (Application.Current.MainWindow is MainWindow mainWindow)
                {
                    mainWindow.ChangeUser();
                    window.Close();
                }
            }
            catch (Exception ex)
            {
                HandleException(window, ex);
            }
        }
    }
}
