using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace FaceTrackingApp.Services
{
    /// <summary>
    /// Listet Kameras über Media Foundation (MFEnumDeviceSources) – in genau der Reihenfolge,
    /// die OpenCV beim Öffnen mit <c>VideoCaptureAPIs.MSMF</c> als Index verwendet.
    /// <para>
    /// Wichtig für Laptops: Viele eingebaute Kameras (MIPI / Intel IPU, Windows-Studio-Effekte)
    /// sind nur über Media Foundation erreichbar und tauchen in DirectShow gar nicht auf.
    /// </para>
    /// Die COM-Methoden werden direkt über die VTable aufgerufen – so braucht es keine
    /// vollständige Interface-Deklaration von IMFAttributes/IMFActivate.
    /// </summary>
    internal static unsafe class MediaFoundationCameras
    {
        public sealed record Device(int Index, string Name, string SymbolicLink);

        private const uint MF_VERSION = 0x00020070;
        private const uint MFSTARTUP_LITE = 0x1;
        private const uint COINIT_MULTITHREADED = 0x0;

        private static readonly Guid MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE = new("c60ac5fe-252a-478f-a0ef-bc8fa5f7cad3");
        private static readonly Guid MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE_VIDCAP_GUID = new("8ac3587a-4ae7-42d8-99e0-0a6013eef90f");
        private static readonly Guid MF_DEVSOURCE_ATTRIBUTE_FRIENDLY_NAME = new("60d0e559-52f8-4fa2-bbce-acdb34a8ec01");
        private static readonly Guid MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE_VIDCAP_SYMBOLIC_LINK = new("58f0aad8-22bf-4f8a-bb3d-d2c4978c6e2f");

        // VTable-Positionen: IUnknown (0–2), danach IMFAttributes in Deklarationsreihenfolge
        private const int SlotRelease = 2;
        private const int SlotGetAllocatedString = 13;
        private const int SlotSetGuid = 24;

        [DllImport("ole32.dll")]
        private static extern int CoInitializeEx(IntPtr reserved, uint coInit);

        [DllImport("ole32.dll")]
        private static extern void CoUninitialize();

        [DllImport("ole32.dll")]
        private static extern void CoTaskMemFree(IntPtr ptr);

        [DllImport("mfplat.dll")]
        private static extern int MFStartup(uint version, uint flags);

        [DllImport("mfplat.dll")]
        private static extern int MFShutdown();

        [DllImport("mfplat.dll")]
        private static extern int MFCreateAttributes(out IntPtr attributes, uint initialSize);

        [DllImport("mf.dll")]
        private static extern int MFEnumDeviceSources(IntPtr attributes, out IntPtr activateArray, out uint count);

        /// <summary>Liefert alle Videoaufnahmegeräte laut Media Foundation; bei Fehlern eine leere Liste.</summary>
        public static List<Device> Enumerate()
        {
            var list = new List<Device>();
            int coHr = CoInitializeEx(IntPtr.Zero, COINIT_MULTITHREADED);
            bool coOwned = coHr >= 0; // S_OK oder S_FALSE; RPC_E_CHANGED_MODE → Thread ist schon initialisiert

            bool mfStarted = false;
            IntPtr attributes = IntPtr.Zero;
            IntPtr array = IntPtr.Zero;
            uint count = 0;
            try
            {
                if (MFStartup(MF_VERSION, MFSTARTUP_LITE) < 0)
                    return list;
                mfStarted = true;

                if (MFCreateAttributes(out attributes, 1) < 0 || attributes == IntPtr.Zero)
                    return list;

                Guid key = MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE;
                Guid value = MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE_VIDCAP_GUID;
                var setGuid = (delegate* unmanaged[Stdcall]<IntPtr, Guid*, Guid*, int>)VTable(attributes, SlotSetGuid);
                if (setGuid(attributes, &key, &value) < 0)
                    return list;

                if (MFEnumDeviceSources(attributes, out array, out count) < 0 || array == IntPtr.Zero)
                    return list;

                for (int i = 0; i < count; i++)
                {
                    IntPtr activate = Marshal.ReadIntPtr(array, i * IntPtr.Size);
                    if (activate == IntPtr.Zero)
                        continue;
                    try
                    {
                        string name = GetString(activate, MF_DEVSOURCE_ATTRIBUTE_FRIENDLY_NAME) ?? $"Kamera {i}";
                        string link = GetString(activate, MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE_VIDCAP_SYMBOLIC_LINK) ?? string.Empty;
                        list.Add(new Device(i, name, link));
                    }
                    finally
                    {
                        Release(activate);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Media-Foundation-Enumeration fehlgeschlagen: {ex.Message}");
            }
            finally
            {
                if (array != IntPtr.Zero) CoTaskMemFree(array);
                if (attributes != IntPtr.Zero) Release(attributes);
                if (mfStarted) MFShutdown();
                if (coOwned) CoUninitialize();
            }
            return list;
        }

        private static IntPtr VTable(IntPtr comObject, int slot)
        {
            IntPtr vtable = Marshal.ReadIntPtr(comObject);
            return Marshal.ReadIntPtr(vtable, slot * IntPtr.Size);
        }

        private static void Release(IntPtr comObject)
        {
            var release = (delegate* unmanaged[Stdcall]<IntPtr, uint>)VTable(comObject, SlotRelease);
            release(comObject);
        }

        private static string? GetString(IntPtr attributes, Guid key)
        {
            var getAllocated = (delegate* unmanaged[Stdcall]<IntPtr, Guid*, IntPtr*, uint*, int>)VTable(attributes, SlotGetAllocatedString);
            IntPtr text = IntPtr.Zero;
            uint length = 0;
            if (getAllocated(attributes, &key, &text, &length) < 0 || text == IntPtr.Zero)
                return null;
            try
            {
                return Marshal.PtrToStringUni(text, (int)length);
            }
            finally
            {
                CoTaskMemFree(text);
            }
        }
    }
}
