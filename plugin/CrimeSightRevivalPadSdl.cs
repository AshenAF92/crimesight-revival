// CRIMESIGHT Revival - reading the controllers.
//
// SDL (SDL3.dll, beside the plugin; https://libsdl.org, zlib license) reads them all: Xbox, PlayStation, Switch and many
// others, with or without Steam Input. Each one is given to CrimeSightRevivalPad.cs the same way, with its buttons where
// an Xbox pad has them.
//
// Everything happens on one thread of its own (finding them, reading, vibration), as finding one takes a while: no Unity
// or game calls in this file. Also here: which of several pads is in use (PadTurn).
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace CrimeSightRevival.Mods
{
    /// <summary>Which of several pads is in use: the last one touched. Resting on one (or a stick that drifts) doesn't
    /// take it back from the other: it has to be let go and touched again.</summary>
    sealed class PadTurn
    {
        readonly bool[] _there, _held;
        int _touched = -1;
        internal int Used { get; private set; } = -1;
        internal PadTurn(int pads) { _there = new bool[pads]; _held = new bool[pads]; }

        internal void See(int pad, bool there, bool held)
        {
            held &= there;
            if (held && !_held[pad]) _touched = pad;
            _there[pad] = there; _held[pad] = held;
        }

        /// <summary>The one in use, after seeing them all; -1: none is connected.</summary>
        internal int Choose()
        {
            if (_touched >= 0) { Used = _touched; _touched = -1; }
            if (Used < 0 || !_there[Used]) Used = Array.IndexOf(_there, true);
            return Used;
        }
    }

    static class PadSdl
    {
        internal const int Max = 8;                  // pads at the same time

        internal struct State { public ushort buttons; public byte lt, rt; public short lx, ly, rx, ry; }
        internal struct Device
        {
            public uint id;                          // SDL's number for it, never used twice; 0: no pad here
            public string name, style;               // style: whose icons (xbox, ps or sw)
            public int xinput;                       // its XInput slot (an Xbox pad, or one made up by Steam Input...); or -1
            public State state;
        }

        // the buttons as bits (XInput's), in SDL's order: 0 is the bottom one of the four (A, cross, Switch's B)
        static readonly ushort[] Bits = { 0x1000, 0x2000, 0x4000, 0x8000, 0x0020, 0, 0x0010, 0x0040, 0x0080, 0x0100, 0x0200,
                                          0x0001, 0x0002, 0x0004, 0x0008 };

        // ------------------------------------------------------------ for the game's thread
        /// <summary>Steam says it already gives the game a PlayStation pad: it isn't read directly too.</summary>
        internal static volatile bool SteamSony;
        /// <summary>Some XInput pad is made up (Steam Input, DS4Windows...): its icons are Guess, if Steam says nothing.</summary>
        internal static volatile bool MadeUp;
        internal static volatile string Guess = "xbox";
        static readonly Device[] _shown = new Device[Max];
        static long _rumble;                         // pad's id << 32 | left motor << 16 | right motor
        static Thread _thread;

        internal static void Start(Action<string> log)
        {
            if (_thread != null) return;
            _thread = new Thread(() => Run(log)) { IsBackground = true, Name = "CSR pads" };
            _thread.Start();
        }

        internal static void Read(Device[] to) { lock (_shown) Array.Copy(_shown, to, Max); }

        internal static void Rumble(uint id, ushort left, ushort right) =>
            Volatile.Write(ref _rumble, (long)id << 32 | (long)left << 16 | right);

        // ------------------------------------------------------------ the reading thread
        static readonly Device[] _pads = new Device[Max];
        static readonly IntPtr[] _open = new IntPtr[Max];

        static void Run(Action<string> log)
        {
            try
            {
                NativeLibrary.SetDllImportResolver(typeof(PadSdl).Assembly, (name, asm, path) => name != Dll ? IntPtr.Zero
                    : NativeLibrary.Load(Path.Combine(Path.GetDirectoryName(asm.Location), Dll + ".dll")));
                // without this SDL leaves out Steam's pads when Steam didn't open the game itself (the launcher does)
                Environment.SetEnvironmentVariable("SDL_GAMECONTROLLER_ALLOW_STEAM_VIRTUAL_GAMEPAD", "1");
                // Xbox pads through XInput only: Steam's overlay hides them from the other ways
                foreach (var way in new[] { "RAWINPUT", "WGI", "GAMEINPUT", "HIDAPI_XBOX" }) SDL_SetHint("SDL_JOYSTICK_" + way, "0");
                SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS", "1");      // the window is the game's, not SDL's
                if (!SDL_InitSubSystem(GAMEPAD)) { log("SDL: " + Marshal.PtrToStringUTF8(SDL_GetError())); return; }
                SDL_SetJoystickEventsEnabled(false);                           // the state is asked for, nobody reads the events
                SDL_SetGamepadEventsEnabled(false);
            }
            catch (Exception e) { log("SDL not available, no controllers: " + e.Message); return; }

            long next = 0, sent = 0;
            string failed = null;
            while (true)
            {
                bool any = false;
                try
                {
                    SDL_UpdateGamepads();
                    if (Environment.TickCount64 >= next) { Find(log); next = Environment.TickCount64 + 1000; }
                    for (int i = 0; i < Max; i++)
                    {
                        if (_open[i] == IntPtr.Zero) continue;
                        if (SDL_GamepadConnected(_open[i])) { _pads[i].state = StateOf(_open[i]); any = true; }
                        else Close(i);
                    }
                    lock (_shown) Array.Copy(_pads, _shown, Max);
                    long want = Volatile.Read(ref _rumble);
                    if (want != sent)
                    {
                        if (want >> 32 != sent >> 32) Vibrate(sent >> 32 << 32);      // the one before isn't left vibrating
                        Vibrate(want);
                        sent = want;
                    }
                }
                catch (Exception e) { if (failed != e.Message) log("controllers: " + (failed = e.Message)); }
                SDL_Delay(any ? 4u : 50u);
            }
        }

        static void Vibrate(long r)
        {
            int i = Array.FindIndex(_pads, p => p.id != 0 && p.id == (uint)(r >> 32));
            if (i >= 0) SDL_RumbleGamepad(_open[i], (ushort)(r >> 16), (ushort)r, 5000);
        }

        /// <summary>Opens the pads just connected. The ones read directly, only if every XInput pad is a real Xbox pad:
        /// Steam Input and DS4Windows make one up for them, and each button would count twice.</summary>
        static void Find(Action<string> log)
        {
            IntPtr list = SDL_GetGamepads(out int n);
            if (list == IntPtr.Zero) return;
            var ids = new int[n];
            Marshal.Copy(list, ids, 0, n);
            SDL_free(list);

            var paths = Array.ConvertAll(ids, id => Marshal.PtrToStringUTF8(SDL_GetGamepadPathForID((uint)id)) ?? "");
            int slots = Array.FindAll(paths, p => Slot(p) >= 0).Length;
            MadeUp = slots > 0 && slots > PadDevices.RealXbox(log);
            Guess = MadeUp ? PadDevices.Style(log) : "xbox";     // each time: a pad just plugged in isn't in every list yet
            for (int k = 0; k < n; k++)
            {
                uint id = (uint)ids[k];
                int at = Array.FindIndex(_pads, p => p.id == id), slot = Slot(paths[k]);
                bool read = slot >= 0 || !MadeUp && !SteamSony && !paths[k].Contains("IG_", StringComparison.OrdinalIgnoreCase);
                if (!read) { if (at >= 0) Close(at); continue; }  // (IG_: an Xbox pad, already there through XInput)
                if (at >= 0 || (at = Array.IndexOf(_open, IntPtr.Zero)) < 0) continue;
                var pad = SDL_OpenGamepad(id);
                if (pad == IntPtr.Zero) continue;
                int type = SDL_GetRealGamepadType(pad);
                _open[at] = pad;
                _pads[at] = new Device { id = id, xinput = slot, style = StyleOf(type), name = Marshal.PtrToStringUTF8(SDL_GetGamepadName(pad)) ?? "?" };
                log("connected: " + _pads[at].name + (slot >= 0 ? ", XInput slot " + slot : ", read directly") + ", type " + type);
            }
        }

        static void Close(int i)
        {
            SDL_CloseGamepad(_open[i]);
            _open[i] = IntPtr.Zero;
            _pads[i] = default;
        }

        static int Slot(string path) => path.StartsWith("XInput#") && int.TryParse(path.AsSpan(7), out int s) ? s : -1;

        internal static string StyleOf(int type) => type switch
        {
            4 or 5 or 6 => "ps",                     // PS3, PS4, PS5
            >= 7 and <= 11 => "sw",                  // Pro Controller, Joy-Cons (left, right, both), GameCube
            _ => "xbox",
        };

        static State StateOf(IntPtr pad)
        {
            var s = new State
            {
                lx = SDL_GetGamepadAxis(pad, 0), ly = (short)~SDL_GetGamepadAxis(pad, 1),      // SDL's grow downwards
                rx = SDL_GetGamepadAxis(pad, 2), ry = (short)~SDL_GetGamepadAxis(pad, 3),
                lt = (byte)(SDL_GetGamepadAxis(pad, 4) >> 7), rt = (byte)(SDL_GetGamepadAxis(pad, 5) >> 7),
            };
            for (int b = 0; b < Bits.Length; b++) if (Bits[b] != 0 && SDL_GetGamepadButton(pad, b)) s.buttons |= Bits[b];
            return s;
        }

        // ------------------------------------------------------------ SDL
        const string Dll = "SDL3";
        const uint GAMEPAD = 0x2000;
        [DllImport(Dll)] [return: MarshalAs(UnmanagedType.U1)] static extern bool SDL_SetHint([MarshalAs(UnmanagedType.LPUTF8Str)] string name, [MarshalAs(UnmanagedType.LPUTF8Str)] string value);
        [DllImport(Dll)] [return: MarshalAs(UnmanagedType.U1)] static extern bool SDL_InitSubSystem(uint what);
        [DllImport(Dll)] static extern IntPtr SDL_GetError();
        [DllImport(Dll)] static extern void SDL_SetJoystickEventsEnabled([MarshalAs(UnmanagedType.U1)] bool on);
        [DllImport(Dll)] static extern void SDL_SetGamepadEventsEnabled([MarshalAs(UnmanagedType.U1)] bool on);
        [DllImport(Dll)] static extern void SDL_UpdateGamepads();
        [DllImport(Dll)] static extern IntPtr SDL_GetGamepads(out int count);
        [DllImport(Dll)] static extern IntPtr SDL_GetGamepadPathForID(uint id);
        [DllImport(Dll)] static extern IntPtr SDL_OpenGamepad(uint id);
        [DllImport(Dll)] static extern void SDL_CloseGamepad(IntPtr pad);
        [DllImport(Dll)] [return: MarshalAs(UnmanagedType.U1)] static extern bool SDL_GamepadConnected(IntPtr pad);
        [DllImport(Dll)] static extern IntPtr SDL_GetGamepadName(IntPtr pad);
        [DllImport(Dll)] static extern int SDL_GetRealGamepadType(IntPtr pad);
        [DllImport(Dll)] static extern short SDL_GetGamepadAxis(IntPtr pad, int axis);
        [DllImport(Dll)] [return: MarshalAs(UnmanagedType.U1)] static extern bool SDL_GetGamepadButton(IntPtr pad, int button);
        [DllImport(Dll)] [return: MarshalAs(UnmanagedType.U1)] static extern bool SDL_RumbleGamepad(IntPtr pad, ushort low, ushort high, uint ms);
        [DllImport(Dll)] static extern void SDL_free(IntPtr p);
        [DllImport(Dll)] static extern void SDL_Delay(uint ms);
    }

    /// <summary>The controllers in Windows' device manager. Programs like Steam Input and DS4Windows make up an Xbox pad for
    /// another controller; the real one is still listed here, even when it is hidden from everything else. Makers: Sony
    /// 054C, Nintendo 057E.</summary>
    static class PadDevices
    {
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_ID_List_SizeW(out uint len, string filter, uint flags);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_ID_ListW(string filter, [Out] char[] ids, uint len, uint flags);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out uint node, string id, uint flags);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_DevNode_Registry_PropertyW(uint node, uint prop, IntPtr type, [Out] char[] data, ref uint bytes, uint flags);
        [DllImport("cfgmgr32.dll")] static extern int CM_Get_Parent(out uint parent, uint node, uint flags);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_IDW(uint node, [Out] char[] id, uint len, uint flags);
        const uint CONNECTED_HID = 0x101;            // CM_GETIDLIST_FILTER_ENUMERATOR (the "HID" ones) | _PRESENT
        const uint HARDWARE_IDS = 2;                 // CM_DRP_HARDWAREID

        /// <summary>The icons for a made-up pad: a PlayStation's or a Switch's if one is connected.</summary>
        internal static string Style(Action<string> log)
        {
            try
            {
                bool nintendo = false;
                foreach (var id in HidDevices())
                {
                    var name = id.ToUpperInvariant();
                    bool sony = name.Contains("VID_054C") || name.Contains("054C_PID");       // USB and Bluetooth (VID&0002054C_PID)
                    if (!sony && !name.Contains("VID_057E") && !name.Contains("057E_PID")) continue;
                    if (!IsGamepad(id)) continue;            // a Sony headset, a controller's touchpad...
                    if (sony) return "ps";
                    nintendo = true;
                }
                return nintendo ? "sw" : "xbox";
            }
            catch (Exception e) { ListFailed(e, log); return "xbox"; }
        }

        static string[] HidDevices()
        {
            if (CM_Get_Device_ID_List_SizeW(out uint n, "HID", CONNECTED_HID) != 0 || n == 0) return Array.Empty<string>();
            var ids = new char[n];
            if (CM_Get_Device_ID_ListW("HID", ids, n, CONNECTED_HID) != 0) return Array.Empty<string>();
            return new string(ids).Split('\0', StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>How many Xbox pads are really connected: Windows marks them with "IG_", and the made-up ones of
        /// DS4Windows and the like hang from a device that isn't hardware ("ROOT\", other than the PC itself). Steam's
        /// aren't in the list.</summary>
        internal static int RealXbox(Action<string> log)
        {
            int n = 0;
            try
            {
                foreach (var id in HidDevices())
                {
                    if (!id.ToUpperInvariant().Contains("IG_") || CM_Locate_DevNodeW(out uint node, id, 0) != 0) continue;
                    bool real = true;
                    var name = new char[512];
                    while (real && CM_Get_Parent(out node, node, 0) == 0 && CM_Get_Device_IDW(node, name, (uint)name.Length, 0) == 0)
                        real = !MadeUp(new string(name));
                    if (real) n++;
                }
            }
            catch (Exception e) { ListFailed(e, log); }
            return n;
        }

        static bool _listFailed;
        static void ListFailed(Exception e, Action<string> log)
        {
            if (_listFailed) return;
            _listFailed = true;
            log("connected controllers not available: " + e.Message);
        }

        static bool MadeUp(string device) => device.StartsWith("ROOT\\", StringComparison.OrdinalIgnoreCase)
                                             && !device.StartsWith("ROOT\\ACPI_HAL\\", StringComparison.OrdinalIgnoreCase);

        /// <summary>Windows lists that device as a joystick (HID usage 1:4) or a gamepad (1:5).</summary>
        static bool IsGamepad(string id)
        {
            if (CM_Locate_DevNodeW(out uint node, id, 0) != 0) return false;
            var data = new char[2048];
            uint bytes = (uint)data.Length * 2;
            if (CM_Get_DevNode_Registry_PropertyW(node, HARDWARE_IDS, IntPtr.Zero, data, ref bytes, 0) != 0) return false;
            var hw = new string(data, 0, (int)bytes / 2).ToUpperInvariant();
            return hw.Contains("UP:0001_U:0004") || hw.Contains("UP:0001_U:0005");
        }
    }
}
