using System;
using System.ComponentModel;
using System.Windows;
using FaceTrackingApp.ViewModels;

namespace FaceTrackingApp
{
    public partial class MainWindow : Window
    {
        private readonly MainWindowViewModel _viewModel = new();

        public MainWindow()
        {
            InitializeComponent();
            // Mindestgröße gilt für den Inhalt und wächst oder schrumpft mit dessen Maßstab
            var (minWidth, minHeight) = (MinWidth, MinHeight);
            var fit = new ScreenFit(this, new DesignSize(Width, Height));
            fit.ZoomChanged += () =>
            {
                (MinWidth, MinHeight) = (minWidth * fit.Zoom, minHeight * fit.Zoom);
                UpdateSidePanelWidth(fit.ContentWidth);
            };
            SizeChanged += (_, _) => UpdateSidePanelWidth(fit.ContentWidth);
            DataContext = _viewModel;
            Loaded += OnLoaded;
            Closing += OnClosing;
        }

        // ------------------------------------------------------------------ Seitenleiste

        /// <summary>Seitenleiste bei schmalem Fenster verkleinern, damit für das Video genug Platz bleibt.</summary>
        private void UpdateSidePanelWidth(double w)
        {
            SidePanelColumn.Width = new GridLength(w < 900 ? 220 : w < 1150 ? 260 : 300);
        }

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
