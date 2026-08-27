using System.Runtime.InteropServices;

namespace Windows11SoundbarChanger;

/// <summary>
/// Faengt die drei Lautstaerketasten ab, BEVOR Windows sie sieht -- nur so
/// bleibt die eigene Anzeige allein auf dem Schirm: die graue Windows-Leiste
/// erscheint naemlich genau dann, wenn die Shell die Taste bekommt.
/// Alle anderen Tasten laufen unveraendert durch; geschluckt werden nur
/// 0xAD/0xAE/0xAF und -- falls eingestellt -- das Kuerzel zum Theme-Wechsel.
/// </summary>
internal sealed class VolumeKeyHook : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;

    public const int VK_VOLUME_MUTE = 0xAD;
    public const int VK_VOLUME_DOWN = 0xAE;
    public const int VK_VOLUME_UP = 0xAF;

    private const int VK_SHIFT = 0x10;
    private const int VK_CONTROL = 0x11;
    private const int VK_MENU = 0x12;   // Alt

    private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookExW(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandleW(string? lpModuleName);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    private readonly HookProc _proc;   // Referenz halten, sonst raeumt der GC sie weg
    private IntPtr _hook;

    private readonly int _cycleVk;
    private readonly bool _needCtrl, _needAlt, _needShift;

    /// <summary>Wird bei gedrueckter Lautstaerketaste gefeuert (VK-Code).</summary>
    public event Action<int>? KeyPressed;
    /// <summary>Wird beim eingestellten Theme-Kuerzel gefeuert.</summary>
    public event Action? CycleTheme;

    public VolumeKeyHook(string cycleHotkey = "")
    {
        ParseHotkey(cycleHotkey, out _cycleVk, out _needCtrl, out _needAlt, out _needShift);

        _proc = Callback;
        _hook = SetWindowsHookExW(WH_KEYBOARD_LL, _proc, GetModuleHandleW(null), 0);
        if (_hook == IntPtr.Zero)
            throw new InvalidOperationException("Tastenhaken liess sich nicht setzen (Fehler " + Marshal.GetLastWin32Error() + ").");
    }

    /// <summary>"Ctrl+Alt+B" -> Tastencode plus noetige Zusatztasten. Leer = aus.</summary>
    private static void ParseHotkey(string text, out int vk, out bool ctrl, out bool alt, out bool shift)
    {
        vk = 0; ctrl = alt = shift = false;
        if (string.IsNullOrWhiteSpace(text)) return;

        foreach (string raw in text.Split('+', StringSplitOptions.RemoveEmptyEntries))
        {
            string part = raw.Trim();
            switch (part.ToLowerInvariant())
            {
                case "ctrl": case "strg": case "control": ctrl = true; continue;
                case "alt": alt = true; continue;
                case "shift": case "umschalt": shift = true; continue;
            }

            if (part.Length == 1 && char.IsLetter(part[0])) vk = char.ToUpperInvariant(part[0]);
            else if (part.Length == 1 && char.IsDigit(part[0])) vk = part[0];
            else if (part.Length >= 2 && (part[0] is 'F' or 'f') && int.TryParse(part[1..], out int f) && f is >= 1 and <= 12)
                vk = 0x70 + f - 1;
        }
    }

    private static bool Down(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    private IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var data = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            int vk = (int)data.vkCode;
            int msg = (int)wParam;
            bool down = msg is WM_KEYDOWN or WM_SYSKEYDOWN;

            if (vk is VK_VOLUME_MUTE or VK_VOLUME_DOWN or VK_VOLUME_UP)
            {
                if (down) KeyPressed?.Invoke(vk);
                return 1;   // geschluckt -- Windows zeigt seine eigene Leiste nicht
            }

            if (_cycleVk != 0 && vk == _cycleVk
                && (!_needCtrl || Down(VK_CONTROL))
                && (!_needAlt || Down(VK_MENU))
                && (!_needShift || Down(VK_SHIFT)))
            {
                if (down) CycleTheme?.Invoke();
                return 1;
            }
        }
        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }
}
