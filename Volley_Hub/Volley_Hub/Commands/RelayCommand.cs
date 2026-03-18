using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Volley_Hub.Views;

namespace Volley_Hub.Commands
{
    public abstract class RelayCommand<TWindow> : ICommand where TWindow : Window
    {
        private readonly Func<TWindow> _windowGetter;
        private bool _isExecuting;

        public event EventHandler CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        protected RelayCommand(Func<TWindow> windowGetter)
        {
            _windowGetter = windowGetter ?? throw new ArgumentNullException(nameof(windowGetter));
        }

        public virtual bool CanExecute(object parameter)
        {
            return !_isExecuting && _windowGetter()?.IsLoaded == true;
        }

        public async void Execute(object parameter)
        {
            var window = _windowGetter();
            if (window == null || !CanExecute(parameter)) return;

            _isExecuting = true;
            CommandManager.InvalidateRequerySuggested();

            try
            {
                await ExecuteAsync(window, parameter);
            }
            catch (Exception ex)
            {
                HandleException(window, ex);
            }
            finally
            {
                _isExecuting = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }

        protected abstract Task ExecuteAsync(TWindow window, object parameter);

        protected virtual void HandleException(TWindow window, Exception ex)
        {
            window.Dispatcher.Invoke(() =>
                MessageBox.Show(window, ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error));
        }
    }
}
