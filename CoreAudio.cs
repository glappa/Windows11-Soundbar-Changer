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
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams,
                                   [MarshalAs(UnmanagedType.IUnknown)] out object iface);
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

    private static IAudioEndpointVolume? _endpoint;
    private static Guid _ctx = Guid.Empty;

    private static IAudioEndpointVolume Endpoint
    {
        get
        {
            if (_endpoint != null) return _endpoint;
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            // 0 = eRender (Wiedergabe), 1 = eMultimedia
            Marshal.ThrowExceptionForHR(enumerator.GetDefaultAudioEndpoint(0, 1, out var device));
            var iid = typeof(IAudioEndpointVolume).GUID;
            Marshal.ThrowExceptionForHR(device.Activate(ref iid, 23 /* CLSCTX_ALL */, IntPtr.Zero, out var obj));
            _endpoint = (IAudioEndpointVolume)obj;
            return _endpoint;
        }
    }

    /// <summary>Nach einem Geraetewechsel (Kopfhoerer raus) ist der alte
    /// Zeiger tot -- dann einfach neu holen statt abstuerzen.</summary>
    private static T Retry<T>(Func<IAudioEndpointVolume, T> action)
    {
        try
        {
            return action(Endpoint);
        }
        catch (Exception)
        {
            _endpoint = null;
            return action(Endpoint);
        }
    }

    /// <summary>Pegel 0..1 des Standard-Wiedergabegeraets.</summary>
    public static float GetVolume() => Retry(e =>
    {
        e.GetMasterVolumeLevelScalar(out var v);
        return v;
    });

    public static void SetVolume(float value) => Retry<object?>(e =>
    {
        e.SetMasterVolumeLevelScalar(Math.Clamp(value, 0f, 1f), ref _ctx);
        return null;
    });

    public static bool GetMute() => Retry(e =>
    {
        e.GetMute(out var m);
        return m;
    });

    public static void SetMute(bool mute) => Retry<object?>(e =>
    {
        e.SetMute(mute, ref _ctx);
        return null;
    });

    public static void ToggleMute() => SetMute(!GetMute());

    /// <summary>Ein Schritt hoch -- genau die Schrittweite, die Windows
    /// selbst benutzt (in der Regel 2 %).</summary>
    public static void StepUp() => Retry<object?>(e =>
    {
        e.VolumeStepUp(ref _ctx);
        return null;
    });

    public static void StepDown() => Retry<object?>(e =>
    {
        e.VolumeStepDown(ref _ctx);
        return null;
    });
}
