using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace SeratoBuddy
{
    // Reads the Windows audio-session meter for Serato. Serato's history DB keeps
    // played=1 / end_time=-1 while a deck is paused, so the DB alone cannot tell pause from playback.
    public static class SeratoAudio
    {
        const int CLSCTX_ALL = 23;

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorComObject { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams,
                [MarshalAs(UnmanagedType.IUnknown)] out object instance);
        }

        [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionManager2
        {
            [PreserveSig] int GetAudioSessionControl(IntPtr audioSessionGuid, int streamFlags, out IntPtr sessionControl);
            [PreserveSig] int GetSimpleAudioVolume(IntPtr audioSessionGuid, int streamFlags, out IntPtr audioVolume);
            [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessionEnum);
        }

        [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionEnumerator
        {
            [PreserveSig] int GetCount(out int sessionCount);
            [PreserveSig] int GetSession(int sessionIndex, [MarshalAs(UnmanagedType.IUnknown)] out object session);
        }

        [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl2
        {
            [PreserveSig] int GetState(out int state);
            [PreserveSig] int GetDisplayName(out IntPtr name);
            [PreserveSig] int SetDisplayName(IntPtr name, IntPtr eventContext);
            [PreserveSig] int GetIconPath(out IntPtr path);
            [PreserveSig] int SetIconPath(IntPtr path, IntPtr eventContext);
            [PreserveSig] int GetGroupingParam(out Guid groupingId);
            [PreserveSig] int SetGroupingParam(ref Guid groupingId, IntPtr eventContext);
            [PreserveSig] int RegisterAudioSessionNotification(IntPtr notify);
            [PreserveSig] int UnregisterAudioSessionNotification(IntPtr notify);
            [PreserveSig] int GetSessionIdentifier(out IntPtr id);
            [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr id);
            [PreserveSig] int GetProcessId(out uint pid);
            [PreserveSig] int IsSystemSoundsSession();
            [PreserveSig] int SetDuckingPreference(int optOut);
        }

        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioMeterInformation
        {
            [PreserveSig] int GetPeakValue(out float peak);
        }

        // Returns the loudest render session belonging to Serato DJ Lite / Pro.
        // found=false means the metering API or the Serato session was unavailable.
        public static bool TryGetPeak(out float peak, out bool found)
        {
            float measured = 0f;
            bool detected = false;
            bool ok = false;
            // WinForms already owns the UI thread's COM apartment; query CoreAudio on a short-lived MTA thread.
            Thread worker = new Thread(delegate()
            {
                try { ok = TryGetPeakCore(out measured, out detected); }
                catch { ok = false; measured = 0f; detected = false; }
            });
            worker.IsBackground = true;
            worker.SetApartmentState(ApartmentState.MTA);
            worker.Start();
            if (!worker.Join(800)) { peak = 0f; found = false; return false; }
            peak = measured;
            found = detected;
            return ok;
        }

        private static bool TryGetPeakCore(out float peak, out bool found)
        {
            peak = 0f;
            found = false;
            IMMDeviceEnumerator enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorComObject());
            IMMDevice device;
            if (enumerator.GetDefaultAudioEndpoint(0, 1, out device) != 0 || device == null) return false;
            Guid iid = new Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F");
            object managerObj;
            if (device.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out managerObj) != 0 || managerObj == null) return false;
            IAudioSessionManager2 manager = (IAudioSessionManager2)managerObj;
            IAudioSessionEnumerator sessions;
            if (manager.GetSessionEnumerator(out sessions) != 0 || sessions == null) return false;
            int count;
            if (sessions.GetCount(out count) != 0) return false;
            for (int i = 0; i < count; i++)
            {
                object sessionObj;
                if (sessions.GetSession(i, out sessionObj) != 0 || sessionObj == null) continue;
                try
                {
                    IAudioSessionControl2 control = (IAudioSessionControl2)sessionObj;
                    IntPtr idPtr;
                    if (control.GetSessionIdentifier(out idPtr) != 0 || idPtr == IntPtr.Zero) continue;
                    string id = Marshal.PtrToStringUni(idPtr) ?? "";
                    Marshal.FreeCoTaskMem(idPtr);
                    // Example: ...|\Device\HarddiskVolume3\Program Files\Serato\Serato DJ Lite\Serato DJ Lite.exe%b{...}
                    if (id.IndexOf("serato", StringComparison.OrdinalIgnoreCase) < 0
                        || id.IndexOf("dj", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    int state;
                    if (control.GetState(out state) != 0 || state != 1) continue; // 1 = AudioSessionStateActive
                    found = true;
                    IAudioMeterInformation meter = (IAudioMeterInformation)sessionObj;
                    float value;
                    if (meter.GetPeakValue(out value) == 0 && value > peak) peak = value;
                }
                catch { }
            }
            return found;
        }
    }
}
