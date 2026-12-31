using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using FaceTrackingApp.ViewModels;

namespace FaceTrackingApp
{
    public partial class MainWindow : Window
    {
        private readonly MainWindowViewModel _viewModel = new();

        public MainWindow()
        {
            InitializeComponent();
            DataContext = _viewModel;
            SourceInitialized += (_, _) => FitToScreen();
            SizeChanged += (_, _) => UpdateSidePanelWidth();
            Loaded += OnLoaded;
            Closing += OnClosing;
        }

        // ------------------------------------------------------------------ Fenstergröße

        /// <summary>
        /// Passt Größe und Position an den Arbeitsbereich des Bildschirms an, auf dem das Fenster startet
        /// (ohne Taskleiste, mit Windows-Skalierung). Auf kleinen Laptop-Displays wird maximiert.
        /// </summary>
        private void FitToScreen()
        {
            Rect area = GetWorkAreaInDips();

            MinWidth = Math.Min(MinWidth, area.Width);
            MinHeight = Math.Min(MinHeight, area.Height);

            if (area.Width < 1280 || area.Height < 760)
            {
                // Kleines Display (z. B. 1366×768 oder 1920×1080 mit 150 % Skalierung): ganze Fläche nutzen
                Width = Math.Min(Width, area.Width);
                Height = Math.Min(Height, area.Height);
                Left = area.Left;
                Top = area.Top;
                WindowState = WindowState.Maximized;
                return;
            }

            Width = Math.Min(Width, area.Width * 0.92);
            Height = Math.Min(Height, area.Height * 0.92);
            Left = area.Left + (area.Width - Width) / 2;
            Top = area.Top + (area.Height - Height) / 2;
        }

        /// <summary>Seitenleiste bei schmalem Fenster verkleinern, damit für das Video genug Platz bleibt.</summary>
        private void UpdateSidePanelWidth()
        {
            double w = ActualWidth;
            SidePanelColumn.Width = new GridLength(w < 900 ? 220 : w < 1150 ? 260 : 300);
        }

        private Rect GetWorkAreaInDips()
        {
            try
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
                var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
                if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info))
                {
                    var dpi = VisualTreeHelper.GetDpi(this);
                    var r = info.rcWork;
                    return new Rect(
                        r.Left / dpi.DpiScaleX,
                        r.Top / dpi.DpiScaleY,
                        (r.Right - r.Left) / dpi.DpiScaleX,
                        (r.Bottom - r.Top) / dpi.DpiScaleY);
                }
            }
            catch
            {
                // Fallback unten
            }
            return SystemParameters.WorkArea; // Hauptbildschirm
        }

        private const uint MONITOR_DEFAULTTONEAREST = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await _viewModel.InitializeAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Initialisierung fehlgeschlagen", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnClosing(object? sender, CancelEventArgs e)
        {
            // Kamera und Threads sauber freigeben, damit die Kamera sofort für andere Apps frei ist
            _viewModel.Dispose();
        }
    }
}
