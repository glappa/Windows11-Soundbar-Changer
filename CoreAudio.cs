using System.Runtime.InteropServices;

namespace Windows11SoundbarChanger;

/// <summary>
/// Der schmale Draht zur Windows-Audiozentrale (Core Audio / WASAPI).
/// Nur die Handvoll COM-Aufrufe, die eine Lautstaerkeanzeige braucht:
/// Pegel lesen, Pegel setzen, stumm schalten, in Windows-Schritten
/// hoch/runter. Absichtlich ohne NuGet-Paket -- so laesst sich das
/// Programm ohne Internet bauen.
/// </summary>
internal static class CoreAudio
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr collection);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IMMNotificationClient client);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyKey
    {
        public Guid FormatId;
        public int PropertyId;
    }

    [ComImport, Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMNotificationClient
    {
        [PreserveSig] int OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string id, int state);
        [PreserveSig] int OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int OnDefaultDeviceChanged(int dataFlow, int role, [MarshalAs(UnmanagedType.LPWStr)] string? id);
        [PreserveSig] int OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string id, PropertyKey key);
    }

    /// <summary>Windows meldet hier, wenn ein anderes Ausgabegeraet gewaehlt
    /// wird. Der Anruf kommt auf einem fremden Thread -- also nur vormerken.</summary>
    private sealed class DeviceWatcher : IMMNotificationClient
    {
        public int OnDefaultDeviceChanged(int dataFlow, int role, string? id)
        {
            if (dataFlow == Render && role == Multimedia) _stale = true;
            return 0;
        }

        public int OnDeviceStateChanged(string id, int state) => 0;
        public int OnDeviceAdded(string id) => 0;
        public int OnDeviceRemoved(string id) => 0;
        public int OnPropertyValueChanged(string id, PropertyKey key) => 0;
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams,
                                   [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        [PreserveSig] int OpenPropertyStore(int access, out IntPtr store);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }

    /* Reihenfolge = Reihenfolge in der COM-Tabelle. Auch die Methoden, die
       hier niemand ruft, muessen stehen bleiben, sonst zeigen die spaeteren
       Eintraege ins Leere. */
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int GetChannelCount(out uint count);
        [PreserveSig] int SetMasterVolumeLevel(float levelDb, ref Guid eventContext);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid eventContext);
        [PreserveSig] int GetMasterVolumeLevel(out float levelDb);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint channel, float levelDb, ref Guid eventContext);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid eventContext);
        [PreserveSig] int GetChannelVolumeLevel(uint channel, out float levelDb);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid eventContext);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        [PreserveSig] int GetVolumeStepInfo(out uint step, out uint stepCount);
        [PreserveSig] int VolumeStepUp(ref Guid eventContext);
        [PreserveSig] int VolumeStepDown(ref Guid eventContext);
    }

    private const int Render = 0;        // eRender = Wiedergabe
    private const int Multimedia = 1;    // eMultimedia

    private static readonly DeviceWatcher Watcher = new();   // festhalten, sonst raeumt der GC ihn weg
    private static volatile bool _stale;

    private static IMMDeviceEnumerator? _enumerator;
    private static IAudioEndpointVolume? _endpoint;
    private static string? _endpointId;
    private static Guid _ctx = Guid.Empty;

    /// <summary>Kennung des Geraets, das zuletzt angesprochen wurde. Aendert sie
    /// sich, wurde in Windows ein anderes Ausgabegeraet gewaehlt.</summary>
    public static string? DeviceId => _endpointId;

    /// <summary>Lautstaerkeregler des Geraets, das JETZT in Windows als Ausgabe
    /// gewaehlt ist. Der Regler eines abgewaehlten Geraets funktioniert naemlich
    /// klaglos weiter -- wer ihn behaelt, verstellt nach dem Wechsel vom
    /// Kopfhoerer zum Headset still das falsche Geraet.</summary>
    private static IAudioEndpointVolume Endpoint
    {
        get
        {
            if (_endpoint != null && !_stale) return _endpoint;

            if (_enumerator == null)
            {
                var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                Check(enumerator.RegisterEndpointNotificationCallback(Watcher));
                _enumerator = enumerator;
            }

            // Erst zuruecksetzen, dann fragen: wechselt das Geraet genau
            // dazwischen, wird beim naechsten Zugriff noch einmal geholt.
            _stale = false;
            _endpoint = null;
            Check(_enumerator.GetDefaultAudioEndpoint(Render, Multimedia, out var device));
            Check(device.GetId(out var id));
            var iid = typeof(IAudioEndpointVolume).GUID;
            Check(device.Activate(ref iid, 23 /* CLSCTX_ALL */, IntPtr.Zero, out var obj));
            _endpointId = id;
            _endpoint = (IAudioEndpointVolume)obj;
            return _endpoint;
        }
    }

    private static void Check(int hr) => Marshal.ThrowExceptionForHR(hr);

    /// <summary>Ist das Geraet abgezogen oder der Windows-Audiodienst neu
    /// gestartet, ist der alte Zeiger tot -- dann einfach neu holen statt
    /// abstuerzen.</summary>
    private static T Retry<T>(Func<IAudioEndpointVolume, T> action)
    {
        try
        {
            return action(Endpoint);
        }
        catch (Exception)
        {
            _enumerator = null;
            _endpoint = null;
            return action(Endpoint);
        }
    }

    /// <summary>Pegel 0..1 des Standard-Wiedergabegeraets.</summary>
    public static float GetVolume() => Retry(e =>
    {
        Check(e.GetMasterVolumeLevelScalar(out var v));
        return v;
    });

    public static void SetVolume(float value) => Retry<object?>(e =>
    {
        Check(e.SetMasterVolumeLevelScalar(Math.Clamp(value, 0f, 1f), ref _ctx));
        return null;
    });

    public static bool GetMute() => Retry(e =>
    {
        Check(e.GetMute(out var m));
        return m;
    });

    public static void SetMute(bool mute) => Retry<object?>(e =>
    {
        Check(e.SetMute(mute, ref _ctx));
        return null;
    });

    public static void ToggleMute() => SetMute(!GetMute());

    /// <summary>Ein Schritt hoch -- genau die Schrittweite, die Windows
    /// selbst benutzt (in der Regel 2 %).</summary>
    public static void StepUp() => Retry<object?>(e =>
    {
        Check(e.VolumeStepUp(ref _ctx));
        return null;
    });

    public static void StepDown() => Retry<object?>(e =>
    {
        Check(e.VolumeStepDown(ref _ctx));
        return null;
    });
}
