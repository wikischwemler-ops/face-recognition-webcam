using System;

namespace FaceTrackingApp;

/// <summary>Rechteck in Bildschirmpunkten.</summary>
public readonly record struct PixelRect(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;
}

/// <summary>Größe, für die ein Fenster gestaltet wurde, in geräteunabhängigen Einheiten.</summary>
public readonly record struct DesignSize(double Width, double Height);

/// <summary>Berechnet Fenstergröße und Maßstab, damit ein Fenster immer ganz auf dem Bildschirm liegt.</summary>
public static class WindowFit
{
    public const double MinZoom = 0.75, MaxZoom = 1.4;

    /// <summary>Anteil der nutzbaren Fläche, den ein Fenster höchstens belegt: rundum bleibt ein Rand sichtbar.</summary>
    private const double Share = 0.94;

    /// <summary>Maßstab des Inhalts: im Verhältnis zum Bildschirm, begrenzt, damit Text lesbar bleibt.</summary>
    /// <param name="work">Bildschirm ohne Taskleiste, in Bildschirmpunkten</param>
    /// <param name="dpiScale">Windows-Skalierung, 1.5 = 150 %</param>
    public static double Zoom(PixelRect work, double dpiScale, DesignSize design)
    {
        var fit = Math.Min(work.Width / dpiScale / design.Width, work.Height / dpiScale / design.Height) * Share;
        // Große Bildschirme wachsen nur halb so schnell mit: Sie sollen auch mehr Inhalt zeigen, nicht nur größere Schrift.
        if (fit > 1)
            fit = 1 + (fit - 1) / 2;
        return Math.Round(Math.Clamp(fit, MinZoom, MaxZoom), 2);
    }

    /// <summary>Startrechteck: mittig, mit Rand auf allen Seiten.</summary>
    public static PixelRect Start(PixelRect work, double dpiScale, DesignSize design)
    {
        var zoom = Zoom(work, dpiScale, design);
        var w = (int)Math.Min(design.Width * zoom * dpiScale, work.Width * Share);
        var h = (int)Math.Min(design.Height * zoom * dpiScale, work.Height * Share);
        return new PixelRect(work.X + (work.Width - w) / 2, work.Y + (work.Height - h) / 2, w, h);
    }

    /// <summary>Verkleinert und verschiebt ein Fenster nur so weit, dass es ganz in der Fläche liegt.</summary>
    public static PixelRect Inside(PixelRect window, PixelRect work)
    {
        int w = Math.Min(window.Width, work.Width), h = Math.Min(window.Height, work.Height);
        return new PixelRect(Math.Clamp(window.X, work.X, work.Right - w), Math.Clamp(window.Y, work.Y, work.Bottom - h), w, h);
    }
}
