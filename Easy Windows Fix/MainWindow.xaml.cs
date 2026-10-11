using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Easy_Windows_Fix
{
    public partial class MainWindow : Window
    {
        private Process? _currentProcess;
        private CancellationTokenSource? _cts;
        private StreamWriter? _logWriter;
        private string? _logFilePath;
        private UserSettings _settings = new UserSettings();

        public MainWindow()
        {
            InitializeComponent();
        }

        private void OpenLogsButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EasyWindowsFix", "logs");
                if (!Directory.Exists(logDir)) Directory.CreateDirectory(logDir);
                var psi = new ProcessStartInfo("explorer.exe", '"' + logDir + '"') { UseShellExecute = true };
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to open logs folder: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            LoadUserSettings();
            TryLoadBackgroundImage();
            StartAccentAnimation();
            RefreshLogFiles();
        }

        private void LoadUserSettings()
        {
            try
            {
                var path = GetSettingsPath();
                if (File.Exists(path))
                {
                    var txt = File.ReadAllText(path);
                    var s = JsonSerializer.Deserialize<UserSettings>(txt);
                    if (s != null) _settings = s;
                }
            }
            catch { }
        }

        private void SaveUserSettings()
        {
            try
            {
                var path = GetSettingsPath();
                var txt = JsonSerializer.Serialize(_settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(path, txt, Encoding.UTF8);
            }
            catch { }
        }

        private string GetSettingsPath()
        {
            var cfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EasyWindowsFix");
            Directory.CreateDirectory(cfg);
            return Path.Combine(cfg, "settings.json");
        }

        private void TryLoadBackgroundImage()
        {
            try
            {
                // If user selected a background, prefer that
                if (!string.IsNullOrEmpty(_settings.BackgroundPath) && File.Exists(_settings.BackgroundPath))
                {
                    var img = new BitmapImage(new Uri(_settings.BackgroundPath, UriKind.Absolute));
                    this.Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill, Opacity = 0.22 };
                    return;
                }

                // Search for Backgroundimage.* in a Themes folder upwards from executable
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string? found = null;
                var dir = new DirectoryInfo(baseDir);
                for (int i = 0; i < 6 && dir != null; i++)
                {
                    var themes = Path.Combine(dir.FullName, "Themes");
                    if (Directory.Exists(themes))
                    {
                        var files = Directory.GetFiles(themes, "Backgroundimage.*");
                        if (files.Length > 0)
                        {
                            found = files[0];
                            break;
                        }
                    }
                    dir = dir.Parent;
                }

                if (!string.IsNullOrEmpty(found))
                {
                    var uri = new Uri(found, UriKind.Absolute);
                    var img = new BitmapImage(uri);
                    var brush = new ImageBrush(img) { Stretch = Stretch.UniformToFill, Opacity = 0.22 };
                    this.Background = brush;
                    return;
                }

                // Try embedded resources (pack URI)
                var exts = new[] { ".png", ".jpg", ".jpeg", ".bmp", ".gif" };
                foreach (var ext in exts)
                {
                    try
                    {
                        var packUri = new Uri($"pack://application:,,,/Themes/Backgroundimage{ext}", UriKind.Absolute);
                        var streamInfo = Application.GetResourceStream(packUri);
                        if (streamInfo != null)
                        {
                            var img = new BitmapImage();
                            img.BeginInit();
                            img.StreamSource = streamInfo.Stream;
                            img.CacheOption = BitmapCacheOption.OnLoad;
                            img.EndInit();
                            img.Freeze();
                            this.Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill, Opacity = 0.22 };
                            return;
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        private void StartAccentAnimation()
        {
            try
            {
                var accent = TryFindResource("AccentBrush") as SolidColorBrush;
                var alt = TryFindResource("AccentAltBrush") as SolidColorBrush;
                if (accent != null && alt != null)
                {
                    var anim = new ColorAnimation
                    {
                        From = accent.Color,
                        To = alt.Color,
                        Duration = TimeSpan.FromSeconds(3),
                        AutoReverse = true,
                        RepeatBehavior = RepeatBehavior.Forever
                    };
                    accent.BeginAnimation(SolidColorBrush.ColorProperty, anim);
                }
            }
            catch { }
        }

        private void RefreshLogFiles()
        {
            try
            {
                var logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EasyWindowsFix", "logs");
                if (!Directory.Exists(logDir)) Directory.CreateDirectory(logDir);
                var files = Directory.GetFiles(logDir).OrderByDescending(f => f).ToArray();
                LogFilesCombo.ItemsSource = files.Select(Path.GetFileName);
                if (files.Length > 0) LogFilesCombo.SelectedIndex = 0;
            }
            catch { }
        }

        private void RefreshLogsButton_Click(object sender, RoutedEventArgs e) => RefreshLogFiles();

        private void LoadLogButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var sel = LogFilesCombo.SelectedItem as string;
                if (string.IsNullOrEmpty(sel)) return;
                var logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EasyWindowsFix", "logs");
                var path = Path.Combine(logDir, sel);
                if (!File.Exists(path)) return;
                var lines = File.ReadAllLines(path);
                bool errorsOnly = FilterErrorsCheckBox.IsChecked == true;
                LogBox.Document.Blocks.Clear();
                foreach (var line in lines)
                {
                    if (errorsOnly)
                    {
                        if (!line.Contains("error", StringComparison.OrdinalIgnoreCase) && !line.Contains("fail", StringComparison.OrdinalIgnoreCase) && !line.Contains("Error")) continue;
                    }
                    var p = new Paragraph(new Run(line));
                    if (line.Contains("error", StringComparison.OrdinalIgnoreCase) || line.Contains("fail", StringComparison.OrdinalIgnoreCase)) p.Foreground = (Brush)FindResource("AccentAltBrush");
                    else p.Foreground = Brushes.LightGray;
                    LogBox.Document.Blocks.Add(p);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load log: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool IsRunningAsAdministrator()
        {
            try
            {
                using var identity = WindowsIdentity.GetCurrent();
                var principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        private void RelaunchAsAdministrator()
        {
            try
            {
                var exe = Assembly.GetEntryAssembly()?.Location ?? Process.GetCurrentProcess().MainModule!.FileName!;
                var psi = new ProcessStartInfo(exe)
                {
                    UseShellExecute = true,
                    Verb = "runas"
                };
                Process.Start(psi);
                Application.Current.Shutdown();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to restart as admin: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task RunShellCommandAsync(string command, CancellationToken ct)
        {
            var psi = new ProcessStartInfo("cmd.exe", "/c " + command)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            _currentProcess = new Process { StartInfo = psi, EnableRaisingEvents = true };

            _currentProcess.OutputDataReceived += (s, e) => { if (e.Data != null) AppendToOutput(e.Data, false); };
            _currentProcess.ErrorDataReceived += (s, e) => { if (e.Data != null) AppendToOutput(e.Data, true); };

            try
            {
                _currentProcess.Start();
                _currentProcess.BeginOutputReadLine();
                _currentProcess.BeginErrorReadLine();

                StatusText.Text = "Running...";
                RunProgressBar.Visibility = Visibility.Visible;

                try
                {
                    var logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EasyWindowsFix", "logs");
                    Directory.CreateDirectory(logDir);
                    _logFilePath = Path.Combine(logDir, $"run_{DateTime.Now:yyyyMMdd_HHmmss}.log");
                    _logWriter = new StreamWriter(new FileStream(_logFilePath, FileMode.Create, FileAccess.Write, FileShare.Read)) { AutoFlush = true };
                    _logWriter.WriteLine($"Command: {command}");
                    _logWriter.WriteLine($"Started: {DateTime.Now}");
                }
                catch { }

                using (ct.Register(() => { try { if (!_currentProcess!.HasExited) _currentProcess.Kill(); } catch { } }))
                {
                    await _currentProcess.WaitForExitAsync(ct);
                }

                ExitCodeText.Text = _currentProcess.ExitCode.ToString();
                AppendToOutput($"Process exited with code {_currentProcess.ExitCode}", false);
            }
            catch (OperationCanceledException)
            {
                AppendToOutput("Operation cancelled.", true);
                ExitCodeText.Text = "Canceled";
            }
            catch (Exception ex)
            {
                AppendToOutput("Error: " + ex.Message, true);
                ExitCodeText.Text = "Error";
            }
            finally
            {
                StatusText.Text = "Idle";
                RunProgressBar.Visibility = Visibility.Collapsed;
                try { if (_logWriter != null) { _logWriter.WriteLine($"Finished: {DateTime.Now}"); _logWriter.Dispose(); } } catch { }
                _logWriter = null;
                _currentProcess?.Dispose();
                _currentProcess = null;
                _cts = null;
            }
        }

        private void AppendToOutput(string text, bool isError)
        {
            Dispatcher.Invoke(() =>
            {
                var para = OutputBox.Document.Blocks.LastBlock as Paragraph;
                if (para == null)
                {
                    para = new Paragraph();
                    OutputBox.Document.Blocks.Add(para);
                }
                var run = new Run(text + Environment.NewLine) { Foreground = isError ? (Brush)FindResource("AccentAltBrush") : Brushes.LightGray };
                para.Inlines.Add(run);
                OutputBox.ScrollToEnd();
            });

            try { if (_logWriter != null) _logWriter.WriteLine(text); } catch { }
        }

        private async void SfcButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!IsRunningAsAdministrator())
                {
                    var rel = MessageBox.Show("This action requires Administrator privileges. Restart the app elevated?", "Require elevation", MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (rel == MessageBoxResult.Yes) { AppendToOutput("Restarting elevated to run SFC...", isError: false); RelaunchAsAdministrator(); return; }
                    AppendToOutput("SFC not started: Administrator privileges required.", isError: true);
                    return;
                }
                var ok = MessageBox.Show("This will run System File Checker which can modify system files. Continue?", "Confirm SFC", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (ok != MessageBoxResult.Yes) return;
                await RunCommandFromUIAsync("sfc /scannow");
            }
            catch (Exception ex)
            {
                AppendToOutput("Unhandled error starting SFC: " + ex.Message, isError: true);
            }
        }

        private async void DismButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!IsRunningAsAdministrator())
                {
                    var rel = MessageBox.Show("This action requires Administrator privileges. Restart the app elevated?", "Require elevation", MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (rel == MessageBoxResult.Yes) { AppendToOutput("Restarting elevated to run DISM...", isError: false); RelaunchAsAdministrator(); return; }
                    AppendToOutput("DISM not started: Administrator privileges required.", isError: true);
                    return;
                }
                var ok = MessageBox.Show("This will run DISM which can modify system images. Continue?", "Confirm DISM", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (ok != MessageBoxResult.Yes) return;
                await RunCommandFromUIAsync("dism /online /cleanup-image /checkhealth");
            }
            catch (Exception ex)
            {
                AppendToOutput("Unhandled error starting DISM: " + ex.Message, isError: true);
            }
        }

        private async void IpConfigButton_Click(object sender, RoutedEventArgs e)
        {
            await RunCommandFromUIAsync("ipconfig /all");
        }

        private async void RunButton_Click(object sender, RoutedEventArgs e)
        {
            var cmd = CommandTextBox.Text?.Trim();
            var args = ArgsTextBox.Text?.Trim();
            var full = string.IsNullOrWhiteSpace(args) ? cmd : cmd + " " + args;
            if (string.IsNullOrWhiteSpace(full)) return;
            await RunCommandFromUIAsync(full!);
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e) => _cts?.Cancel();

        private void UseProjectBackgroundButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var themes = Path.Combine(baseDir, "Themes");
                if (Directory.Exists(themes))
                {
                    var files = Directory.GetFiles(themes, "Backgroundimage.*");
                    if (files.Length > 0)
                    {
                        _settings.BackgroundPath = files[0];
                        SaveUserSettings();
                        TryLoadBackgroundImage();
                    }
                }
            }
            catch { }
        }

        private void ChooseBackgroundButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dlg = new OpenFileDialog();
                dlg.Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files|*.*";
                if (dlg.ShowDialog() == true)
                {
                    var src = dlg.FileName;
                    var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                    var themes = Path.Combine(baseDir, "Themes");
                    Directory.CreateDirectory(themes);
                    var destName = Path.Combine(themes, Path.GetFileName(src));
                    File.Copy(src, destName, true);
                    _settings.BackgroundPath = destName;
                    SaveUserSettings();
                    TryLoadBackgroundImage();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to set background: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ResetBackgroundButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _settings.BackgroundPath = null;
                SaveUserSettings();
                TryLoadBackgroundImage();
            }
            catch { }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dlg = new SaveFileDialog();
                dlg.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
                dlg.FileName = "EasyWindowsFix_Output.txt";
                if (dlg.ShowDialog() == true)
                {
                    var range = new TextRange(OutputBox.Document.ContentStart, OutputBox.Document.ContentEnd);
                    File.WriteAllText(dlg.FileName, range.Text, Encoding.UTF8);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Save failed: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task RunCommandFromUIAsync(string fullCommand)
        {
            if (_cts != null) return;
            OutputBox.Document.Blocks.Clear();
            ExitCodeText.Text = "N/A";
            _cts = new CancellationTokenSource();
            try
            {
                await RunShellCommandAsync(fullCommand, _cts.Token);
            }
            finally
            {
                _cts?.Dispose();
                _cts = null;
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }



        private void Window_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // Controleer of de LINKERmuisknop de actie heeft veroorzaakt
            if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
            {
                // Start het slepen van het venster
                this.DragMove();
            }
        }
    }

}
