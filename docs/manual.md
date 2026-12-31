# Face detection and tracking (WPF, .NET 10)

Full manual. Short version: [README.md](../README.md)

Real-time face detection with multi-face tracking for Windows 10/11. Cameras are read directly from the
Device Manager (internal, external/USB, virtual), plugging and unplugging is noticed live.

![Start view before the camera is switched on](images/start.png)

*Start view before the camera is switched on*

## Requirements

- Windows 10 (1809+) or Windows 11, **x64**
- Visual Studio 2026 (workload ".NET desktop development") **or** .NET 10 SDK
- Webcam (internal or USB)

## Build and run

```powershell
cd D:\workspace\wikischwemler-github\face-recognition-webcam
dotnet build -c Release
dotnet run -c Release
```

Or open `FaceTrackingApp.sln` in Visual Studio → F5.

Standalone EXE (without an installed .NET): run `build.cmd`, the result is in `publish\`.

The first build also downloads the **YuNet** model (~230 KB, OpenCV Zoo) to `Assets\`,
and the eye cascade `haarcascade_eye.xml` (~340 KB) for stage 2.
Without internet, the included ResNet-SSD model is used automatically (switch off: `-p:DownloadYuNet=false`).

> After moving from .NET 6/8: **clean the solution** once, or delete the folders `bin\` and `obj\`.

## Functions

| Area | Implementation |
|---|---|
| Camera choice | All enabled cameras according to the Device Manager, with their real name and the label **Intern / Extern (USB) / Virtuell**; the list updates automatically when cameras are plugged in or removed |
| Detection | YuNet (DNN) → ResNet-SSD (DNN) → Haar cascade as a fallback, with a confidence value |
| Eyes (stage 2) | Haar eye cascade in the upper face area, one eye per half of the face; with YuNet its eye landmarks serve as a fallback. Face yellow, eyes green, can be switched off with "Augen" (eyes) |
| Tracking | Stable IDs, smoothing against jitter, short hold during dropouts; largest face = focus (orange, crosshair) |
| Display | `WriteableBitmap` is updated at the screen rate, overlays as WPF vector graphics |
| Options | Resolution 640×480 / 1280×720 / 1920×1080, mirroring, frames on/off |

## Architecture – why it runs smoothly

```
Camera thread ──► latest frame (double buffer, no backlog)
                        │                     │
        UI (CompositionTarget.Rendering)   Detection thread
        copies frame → WriteableBitmap      scales down → DNN → tracker
                        │                     │
                        └──── Overlay frames ◄┘
```

- No `Dispatcher.Invoke` from background threads → no blocking or deadlocks when stopping
- Detection runs decoupled: if it is slower than the camera, the video still stays at full FPS
- Camera opened through DirectShow with MJPG → 720p/1080p at 30 FPS even with USB 2 cameras

## Project structure

```
App.xaml(.cs)                     Fluent dark theme, global error handling
MainWindow.xaml(.cs)              Interface
Models/Models.cs                  CameraInfo, BoxF, detection/tracking data
ScreenFit.cs, WindowFit.cs        Window always entirely on the screen, content scaled to fit
Services/CameraEnumerator.cs      Camera list (DirectShow, Media Foundation, Windows.Devices.Enumeration), hot plug
Services/MediaFoundationCameras.cs  Cameras that only Media Foundation knows (many built-in laptop cameras)
Services/CameraService.cs         Capture thread, double buffer
Services/FaceDetectionService.cs  Detectors (YuNet/SSD/Haar) + detection thread
Services/FaceTracker.cs           Multi-face tracking with IDs and smoothing
ViewModels/                       MVVM (MainWindowViewModel, FaceOverlay)
Assets/                           Models (copied to the output directory)
```

## Troubleshooting

- **The camera cannot be opened:** close other apps (Teams, Zoom, Camera app); Windows Settings › Privacy › Camera › "Let desktop apps access your camera".
- **A camera is missing in the list:** check in the Device Manager under "Cameras" or "Imaging devices" whether it is enabled; then click ⟳. All devices found are listed in `%LOCALAPPDATA%\FaceTrackingApp\kameras.txt`.
- **The detector shows "ResNet-SSD" instead of "YuNet":** the build had no internet – just build again.

## Licenses

- OpenCvSharp / OpenCV: Apache 2.0
- YuNet (OpenCV Zoo): MIT · ResNet-SSD face model and Haar cascade: OpenCV license (BSD/Apache)

## Branch names

New branches are called `prefix/name`, for example `fix/window-size`. The check runs locally before every push;
switch it on once per clone with `tools\git_hooks_einrichten.bat`.
