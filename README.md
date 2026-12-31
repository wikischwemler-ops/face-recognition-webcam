# Gesichtserkennung & Verfolgung

Windows-Programm, das Gesichter im Bild der Webcam in Echtzeit erkennt und verfolgt. Jedes Gesicht behält seine Nummer, auf Wunsch werden auch die Augen markiert. Interne, USB- und virtuelle Kameras werden beim An- und Abstecken sofort erkannt.

![Das ganze Fenster vor dem Einschalten der Kamera](docs/images/start.png)

## Kurz gesagt

- Mehrere Gesichter gleichzeitig, das größte steht im Fokus
- Auflösung bis 1920 × 1080, Spiegeln, Rahmen ein und aus
- Das Video bleibt flüssig, auch wenn die Erkennung langsamer ist

## Bauen und starten

Nötig sind Windows 10 oder 11 (x64) und das .NET 10 SDK.

```powershell
dotnet run -c Release
```

`build.cmd` erzeugt in `publish\` eine EXE, die ohne installiertes .NET läuft.

Technik, Fehlerbehebung und Lizenzen: [Handbuch](docs/handbuch.md).
