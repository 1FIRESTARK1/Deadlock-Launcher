using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace DeadlockLauncher
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            // Ловим все необработанные исключения
            AppDomain.CurrentDomain.UnhandledException += (s, ex) =>
            {
                LogCrash("UnhandledException", ex.ExceptionObject?.ToString());
            };

            DispatcherUnhandledException += (s, ex) =>
            {
                LogCrash("DispatcherUnhandledException", ex.Exception?.ToString());
                ex.Handled = true;
            };

            base.OnStartup(e);
        }

        private static void LogCrash(string type, string? message)
        {
            try
            {
                string logPath = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "crash_log.txt");

                File.WriteAllText(logPath,
                    $"[{DateTime.Now}] {type}\n\n{message}\n");

                MessageBox.Show(
                    $"Произошла ошибка:\n\n{message}",
                    "Deadlock Launcher — Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch { /* ignored */ }
        }
    }
}
