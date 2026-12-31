using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace FaceTrackingApp;

/// <summary>
/// Hält ein Fenster ganz auf dem Bildschirm: beim Öffnen, nach dem Verschieben auf einen anderen Bildschirm und wenn
/// sich Auflösung, Skalierung oder Taskleiste ändern. Der Inhalt wird passend zum Bildschirm vergrößert oder verkleinert.
/// </summary>
public sealed class ScreenFit
{
    private const int DisplayChange = 0x007E, SettingChange = 0x001A, DpiChanged = 0x02E0, ExitSizeMove = 0x0232;

    private readonly Window _window;
    private readonly DesignSize _design;
    private IntPtr _handle;
    private IntPtr _monitor;
    private bool _pending;

    /// <summary>Im Konstruktor des Fensters nach InitializeComponent anlegen.</summary>
    public ScreenFit(Window window, DesignSize design)
    {
        _window = window;
        _design = design;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.SourceInitialized += (_, _) => Open();
        window.StateChanged += (_, _) => FitLater();
    }

    /// <summary>Aktueller Maßstab des Inhalts.</summary>
    public double Zoom { get; private set; } = 1;

    /// <summary>Fensterbreite in Einheiten des Inhalts, für Umbrüche bei schmalem Fenster.</summary>
    public double ContentWidth => _window.ActualWidth / Zoom;

    public event Action? ZoomChanged;

    private double Scale => GetDpiForWindow(_handle) / 96.0;

    private void Open()
    {
        _handle = new WindowInteropHelper(_window).Handle;
        HwndSource.FromHwnd(_handle)!.AddHook(Hook);
        _monitor = StartMonitor();
        var work = Work(_monitor);
        // Erst auf den Zielbildschirm setzen, dann gilt dessen Skalierung.
        SetWindowPos(_handle, IntPtr.Zero, work.X, work.Y, 0, 0, 0x0015);
        ApplyZoom();
        Place(WindowFit.Start(work, Scale, _design));
    }

    private IntPtr StartMonitor()
    {
        GetCursorPos(out var point);
        return MonitorFromPoint(point, 2);
    }

    private void ApplyZoom()
    {
        var zoom = WindowFit.Zoom(Work(_monitor), Scale, _design);
        if (zoom == Zoom)
            return;
        Zoom = zoom;
        SetZoom(_window, zoom);
        ZoomChanged?.Invoke();
    }

    private IntPtr Hook(IntPtr hwnd, int message, IntPtr w, IntPtr l, ref bool handled)
    {
        if (message is DisplayChange or SettingChange or DpiChanged)
            FitLater();
        else if (message == ExitSizeMove && MonitorFromWindow(_handle, 2) != _monitor)
            FitLater();
        return IntPtr.Zero;
    }

    /// <summary>Windows schickt mehrere Meldungen und verschiebt Fenster auch selbst: erst danach eingreifen.</summary>
    private void FitLater()
    {
        if (_pending || _handle == IntPtr.Zero)
            return;
        _pending = true;
        _window.Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            _pending = false;
            // Nicht stören, solange das Fenster noch mit der Maus gezogen wird (danach kommt ExitSizeMove).
            if ((GetAsyncKeyState(1) & 0x8000) != 0 && _window.WindowState == WindowState.Normal && MonitorFromWindow(_handle, 2) != _monitor)
                return;
            Fit();
        });
    }

    private void Fit()
    {
        if (!IsWindow(_handle) || _window.WindowState == WindowState.Minimized)
            return;
        _monitor = MonitorFromWindow(_handle, 2);
        ApplyZoom();
        if (_window.WindowState != WindowState.Normal)
            return;
        var now = Rect(_handle);
        var inside = WindowFit.Inside(now, Work(_monitor));
        if (inside != now)
            Place(inside);
    }

    private static void SetZoom(Window window, double zoom)
    {
        ((FrameworkElement)window.Content).LayoutTransform = new ScaleTransform(zoom, zoom);
    }

    private static PixelRect Rect(IntPtr handle)
    {
        GetWindowRect(handle, out var r);
        return new PixelRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
    }

    private void Place(PixelRect r) => SetWindowPos(_handle, IntPtr.Zero, r.X, r.Y, r.Width, r.Height, 0x0014);

    private static PixelRect Work(IntPtr monitor)
    {
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        GetMonitorInfo(monitor, ref info);
        var w = info.Work;
        return new PixelRect(w.Left, w.Top, w.Right - w.Left, w.Bottom - w.Top);
    }

    private struct NativePoint { public int X, Y; }
    private struct NativeRect { public int Left, Top, Right, Bottom; }
    private struct MonitorInfo { public int Size; public NativeRect Monitor, Work; public int Flags; }

    [DllImport("user32.dll")] private static extern bool GetCursorPos(out NativePoint point);
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(NativePoint point, int flags);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, int flags);
    [DllImport("user32.dll")] private static extern int GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
}
