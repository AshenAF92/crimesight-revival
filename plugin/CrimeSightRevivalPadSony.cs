// CRIMESIGHT Revival - PlayStation controllers without Steam Input.
//
// Windows only offers Xbox pads through XInput. A DualShock 4 or a DualSense (USB or Bluetooth) is read here directly,
// from the reports it sends (HID), and given to CrimeSightRevivalPad.cs as an Xbox pad's state. Not while Steam Input
// or DS4Windows is at work: the same controller already comes through XInput.
//
// Everything happens on one thread of its own (finding it, reading, vibration): no Unity or game calls in this file.
// Also here: which of several pads is in use (PadTurn).
using System;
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

    static class PadSony
    {
        internal struct State { public ushort buttons; public byte lt, rt; public short lx, ly, rx, ry; }

        // XInput's button bits
        const ushort UP = 0x0001, DOWN = 0x0002, LEFT = 0x0004, RIGHT = 0x0008, START = 0x0010, BACK = 0x0020,
                     L3 = 0x0040, R3 = 0x0080, LB = 0x0100, RB = 0x0200, A = 0x1000, B = 0x2000, X = 0x4000, Y = 0x8000;
        static readonly ushort[] Hat = { UP, UP | RIGHT, RIGHT, RIGHT | DOWN, DOWN, DOWN | LEFT, LEFT, LEFT | UP };

        // ------------------------------------------------------------ for the game's thread
        /// <summary>Look for a PlayStation pad and read it: not while it already comes through XInput.</summary>
        internal static volatile bool Wanted;
        static readonly object _lock = new();
        static State _state;
        static bool _connected;
        static int _rumble, _rumbleSent;             // left motor << 8 | right motor
        static Thread _thread;

        internal static void Start(Action<string> log)
        {
            if (_thread != null) return;
            _thread = new Thread(() => Loop(log)) { IsBackground = true, Name = "CSR PlayStation pad" };
            _thread.Start();
        }

        internal static bool Read(out State s)
        {
            lock (_lock) { s = _state; return _connected && Wanted; }
        }

        internal static void Rumble(ushort left, ushort right) => Volatile.Write(ref _rumble, (left >> 8) << 8 | right >> 8);

        // ------------------------------------------------------------ the reading thread
        static void Loop(Action<string> log)
        {
            string failed = null;
            while (true)
            {
                try
                {
                    if (Wanted) foreach (var path in Paths()) if (ReadPad(path, log)) break;
                }
                catch (Exception e)
                {
                    if (failed != e.Message) log("PlayStation controller: " + (failed = e.Message));
                }
                Thread.Sleep(1000);
            }
        }

        /// <summary>Reads that controller until it goes, or isn't wanted any more. False if it can't be read.</summary>
        static bool ReadPad(string path, Action<string> log)
        {
            var up = path.ToUpperInvariant();
            bool dualSense = up.Contains("PID_0CE6") || up.Contains("PID&0CE6") || up.Contains("PID_0DF2") || up.Contains("PID&0DF2");
            bool bluetooth = up.Contains("{00001124-");
            // shared: Steam and other programs may have it open too
            var h = CreateFileW(path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (h == new IntPtr(-1)) return false;
            bool read = false;
            try
            {
                if (!Sizes(h, out int input, out int output, out int feature)) return false;
                var report = new byte[input];
                _rumbleSent = 0;
                Volatile.Write(ref _rumble, 0);
                bool canRumble = output > 0;
                byte seq = 0;
                bool? fine = null;                           // asked with the first vibration
                while (Wanted && ReadFile(h, report, report.Length, out int got, IntPtr.Zero))
                {
                    if (Parse(report, got, dualSense, bluetooth, out var s))
                    {
                        lock (_lock) { _state = s; _connected = true; }
                        if (!read) { read = true; log((dualSense ? "DualSense" : "DualShock 4") + " read directly (" + (bluetooth ? "Bluetooth" : "USB") + ")"); }
                    }
                    int want = Volatile.Read(ref _rumble);
                    if (want != _rumbleSent && canRumble)
                    {
                        fine ??= dualSense && FineRumble(h, feature, up);
                        var o = RumbleReport(output, dualSense, bluetooth, fine.Value, (byte)(want >> 8), (byte)want, seq++);
                        canRumble = WriteFile(h, o, o.Length, out _, IntPtr.Zero);
                        _rumbleSent = want;
                    }
                }
                if (_rumbleSent != 0 && canRumble)           // not left vibrating
                {
                    var o = RumbleReport(output, dualSense, bluetooth, fine == true, 0, 0, seq);
                    WriteFile(h, o, o.Length, out _, IntPtr.Zero);
                }
                return read;
            }
            finally
            {
                lock (_lock) { _connected = false; _state = default; }
                CloseHandle(h);
            }
        }

        /// <summary>A report as an Xbox pad's state. False if it's another kind of report.</summary>
        internal static bool Parse(byte[] r, int len, bool dualSense, bool bluetooth, out State s)
        {
            s = default;
            if (len < 10) return false;
            // where the left stick is (then the right one), the buttons (3 bytes) and the triggers (2)
            int stick, buttons, triggers;
            if (dualSense && !bluetooth && r[0] == 0x01) { stick = 1; buttons = 8; triggers = 5; }
            else if (dualSense && bluetooth && r[0] == 0x31) { stick = 2; buttons = 9; triggers = 6; }
            else if (!dualSense && bluetooth && r[0] == 0x11) { stick = 3; buttons = 7; triggers = 10; }
            else if (r[0] == 0x01) { stick = 1; buttons = 5; triggers = 8; }     // DualShock 4 by USB; both by Bluetooth at first
            else return false;
            if (len < Math.Max(buttons, triggers) + 2) return false;
            s.lx = AxisX(r[stick]); s.ly = AxisY(r[stick + 1]); s.rx = AxisX(r[stick + 2]); s.ry = AxisY(r[stick + 3]);
            s.lt = r[triggers]; s.rt = r[triggers + 1];
            int face = r[buttons], more = r[buttons + 1], b = (face & 15) < 8 ? Hat[face & 15] : 0;
            void Put(int bits, int bit, ushort to) { if ((bits & bit) != 0) b |= to; }
            Put(face, 0x10, X); Put(face, 0x20, A); Put(face, 0x40, B); Put(face, 0x80, Y);     // square, cross, circle, triangle
            Put(more, 0x01, LB); Put(more, 0x02, RB); Put(more, 0x10, BACK); Put(more, 0x20, START);
            Put(more, 0x40, L3); Put(more, 0x80, R3);
            s.buttons = (ushort)b;
            return true;
        }

        static short AxisX(byte v) => (short)(v * 257 - 32768);
        static short AxisY(byte v) => (short)(32767 - v * 257);          // theirs grows downwards, XInput's upwards

        /// <summary>The DualSense imitates an Xbox pad's motors in two ways: the first one is rougher and twice as
        /// strong; the finer one came with firmware 2.24 (0x0224; the Edge always has it).</summary>
        static bool FineRumble(IntPtr h, int feature, string path)
        {
            if (path.Contains("0DF2")) return true;
            var info = new byte[Math.Max(feature, 64)];
            info[0] = 0x20;                                              // firmware information
            return HidD_GetFeature(h, info, info.Length) && FineFirmware(info);
        }

        internal static bool FineFirmware(byte[] info) => (info[44] | info[45] << 8) >= 0x0224;

        /// <summary>The report that sets both motors (and nothing else: the lights stay as they are). fine: a DualSense
        /// with the newer way (FineRumble).</summary>
        internal static byte[] RumbleReport(int size, bool dualSense, bool bluetooth, bool fine, byte left, byte right, byte seq)
        {
            var o = new byte[Math.Max(size, bluetooth ? 78 : dualSense ? 48 : 32)];
            int at;                                                      // the flags; the motors come after them
            if (dualSense)
            {
                if (bluetooth) { o[0] = 0x31; o[1] = (byte)(seq << 4); o[2] = 0x10; at = 3; }
                else { o[0] = 0x02; at = 1; }
                o[at] = (byte)(fine ? 0x02 : 0x03);                      // motors instead of the sound-made vibration
                if (fine) o[at + 38] = 0x04;
                o[at + 2] = (byte)(fine ? right : right >> 1); o[at + 3] = (byte)(fine ? left : left >> 1);
            }
            else
            {
                if (bluetooth) { o[0] = 0x11; o[1] = 0xC0; at = 3; }
                else { o[0] = 0x05; at = 1; }
                o[at] = 0x01;
                o[at + 3] = right; o[at + 4] = left;
            }
            if (bluetooth)
            {
                uint crc = Crc(o, 74);
                for (int i = 0; i < 4; i++) o[74 + i] = (byte)(crc >> 8 * i);
            }
            return o;
        }

        // CRC-32 of the report as it goes over Bluetooth (with its 0xA2 header): without it the controller ignores it
        static uint Crc(byte[] data, int len)
        {
            uint c = 0xFFFFFFFF;
            void Add(byte v)
            {
                c ^= v;
                for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? c >> 1 ^ 0xEDB88320 : c >> 1;
            }
            Add(0xA2);
            for (int i = 0; i < len; i++) Add(data[i]);
            return ~c;
        }

        // ------------------------------------------------------------ Windows
        /// <summary>The connected DualShock 4 and DualSense controllers. Windows' device manager is asked: Steam's
        /// overlay changes the answers of the other ways of listing them.</summary>
        static string[] Paths()
        {
            var hid = new Guid("4D1E55B2-F16F-11CF-88CB-001111000030");
            if (CM_Get_Device_Interface_List_SizeW(out uint n, ref hid, null, 0) != 0 || n == 0) return Array.Empty<string>();
            var list = new char[n];
            if (CM_Get_Device_Interface_ListW(ref hid, null, list, n, 0) != 0) return Array.Empty<string>();
            return Array.FindAll(new string(list).Split('\0', StringSplitOptions.RemoveEmptyEntries), IsPad);
        }

        internal static bool IsPad(string path)
        {
            var up = path.ToUpperInvariant();
            foreach (var pid in new[] { "0CE6", "0DF2", "05C4", "09CC" })    // DualSense, Edge, DualShock 4 (both versions)
                if (up.Contains("VID_054C&PID_" + pid) || up.Contains("VID&0002054C_PID&" + pid)) return true;
            return false;
        }

        /// <summary>The size of its reports. False if it isn't the gamepad part of the controller.</summary>
        static bool Sizes(IntPtr h, out int input, out int output, out int feature)
        {
            input = output = feature = 0;
            if (!HidD_GetPreparsedData(h, out var data)) return false;
            try
            {
                var caps = new ushort[32];                               // HIDP_CAPS: usage, usage page, input, output...
                if (HidP_GetCaps(data, caps) != 0x00110000 || caps[1] != 1 || (caps[0] != 4 && caps[0] != 5)) return false;
                input = caps[2]; output = caps[3]; feature = caps[4];
                return input >= 10;
            }
            finally { HidD_FreePreparsedData(data); }
        }

        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out uint len, ref Guid type, string id, uint flags);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_ListW(ref Guid type, string id, [Out] char[] list, uint len, uint flags);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateFileW(string path, uint access, uint share, IntPtr security, uint how, uint flags, IntPtr template);
        [DllImport("kernel32.dll")] static extern bool ReadFile(IntPtr h, [Out] byte[] data, int size, out int got, IntPtr overlapped);
        [DllImport("kernel32.dll")] static extern bool WriteFile(IntPtr h, byte[] data, int size, out int sent, IntPtr overlapped);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(IntPtr h, out IntPtr data);
        [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr data);
        [DllImport("hid.dll")] static extern bool HidD_GetFeature(IntPtr h, [In, Out] byte[] data, int size);
        [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr data, [Out] ushort[] caps);
    }
}
