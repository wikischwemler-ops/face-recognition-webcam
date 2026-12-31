# Face detection and tracking

Windows program that detects and tracks faces in the webcam picture in real time. Every face keeps its number, and the eyes can be marked as well. Internal, USB and virtual cameras are noticed as soon as they are plugged in or removed.

![The whole window before the camera is switched on](docs/images/start.png)

## Key points

- Several faces at once, the largest one is in focus
- Resolution up to 1920 × 1080, mirroring, frames on and off
- The video stays smooth even when detection is slower

## Build and run

You need Windows 10 or 11 (x64) and the .NET 10 SDK.

```powershell
dotnet run -c Release
```

`build.cmd` creates an EXE in `publish\` that runs without an installed .NET.

Technology, troubleshooting and licenses: [manual (German)](docs/handbuch.md).
