using System;
using System.Windows;
using System.Windows.Threading;

namespace FaceTrackingApp
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            // Muss vor dem ersten OpenCV-Aufruf gesetzt sein: ohne diese Einstellung braucht das
            // Öffnen einer Kamera über Media Foundation teils 10–30 Sekunden.
            Environment.SetEnvironmentVariable("OPENCV_VIDEOIO_MSMF_ENABLE_HW_TRANSFORMS", "0");

            DispatcherUnhandledException += OnDispatcherUnhandledException;
            base.OnStartup(e);
        }

        private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show(e.Exception.Message, "Unerwarteter Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }
    }
}
