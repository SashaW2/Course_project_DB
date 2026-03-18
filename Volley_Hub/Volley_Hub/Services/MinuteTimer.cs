using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Timers;

namespace Volley_Hub.Services
{
    public class MinuteTimer : IDisposable
    {
        private readonly Timer _timer;
        private readonly Action _timerAction;

        public MinuteTimer(Action action)
        {
            _timerAction = action ?? throw new ArgumentNullException(nameof(action));

            _timer = new Timer(60000); // 1 минута = 60,000 мс
            _timer.Elapsed += OnTimedEvent;
            _timer.AutoReset = true;

            // Первое немедленное выполнение
            ExecuteImmediately();
            _timer.Start();
        }

        private void ExecuteImmediately()
        {
            try
            {
                _timer.Stop();
                _timerAction.Invoke();
            }
            finally
            {
                _timer.Start();
            }
        }

        private void OnTimedEvent(object sender, ElapsedEventArgs e)
        {
            try
            {
                _timer.Stop();
                _timerAction.Invoke();
            }
            catch
            {
                // Обработка ошибок
            }
            finally
            {
                _timer.Start();
            }
        }

        public void Dispose()
        {
            _timer?.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
