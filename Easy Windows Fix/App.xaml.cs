using System.Configuration;
using System.Data;
using System.Windows;

namespace Easy_Windows_Fix
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public App()
        {
            this.DispatcherUnhandledException += App_DispatcherUnhandledException;
        }

        private void App_DispatcherUnhandledException(object? sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            try
            {
                var logDir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EasyWindowsFix", "logs");
                System.IO.Directory.CreateDirectory(logDir);
                var path = System.IO.Path.Combine(logDir, "crash_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".log");
                System.IO.File.WriteAllText(path, e.Exception.ToString(), System.Text.Encoding.UTF8);
            }
            catch { }

            MessageBox.Show("An unexpected error occurred:\n" + e.Exception.Message + "\nA crash log has been written to AppData.\n\nSee logs for details.", "Unhandled Error", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }
    }

}
