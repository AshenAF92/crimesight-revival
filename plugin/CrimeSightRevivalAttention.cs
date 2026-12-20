// CRIMESIGHT Revival - the game's taskbar button flashes when it needs you and is in the background.
//
// Rooms take a while to fill now, so people wait in another window. When the match countdown starts, a turn's
// command phase starts, the final deduction starts or the match ends, and the game isn't the active window, its
// taskbar button flashes (Windows' own FlashWindowEx) until it is brought to the front.
// Sound is left to the game's own "Sound When in Background" setting (no change / quieter / mute).
// Nothing flashes while a rejoin is catching up (the turns replay quickly) or while watching a match.
using System;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityEngine;

namespace CrimeSightRevival.Mods
{
    static class Attention
    {
        // the server's controls that ask something of the player (NetworkManager.EventControlCommand*)
        static readonly string[] Events =
            { "StartCountDown", "StartCommandPhase", "StartSelectionPhase", "StartResultPhase" };

        public static void Init(Harmony h)
        {
            var prefix = new HarmonyMethod(typeof(Attention).GetMethod(nameof(BeforeEvent),
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));
            foreach (var e in Events)
            {
                try
                {
                    var m = AccessTools.Method(typeof(NetworkManager), "EventControlCommand" + e);
                    if (m == null) { Plugin.L.LogWarning("[Attention] method not found: " + e); continue; }
                    h.Patch(m, prefix: prefix);
                }
                catch (Exception ex) { Plugin.L.LogWarning("[Attention] " + e + ": " + ex.Message); }
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct FlashInfo { public uint size; public IntPtr hwnd; public uint flags, count, timeout; }

        [DllImport("user32.dll")] static extern bool FlashWindowEx(ref FlashInfo info);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc proc, IntPtr param);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
        delegate bool EnumProc(IntPtr hwnd, IntPtr param);

        const uint FLASHW_ALL = 3, FLASHW_TIMERNOFG = 12;     // caption + taskbar, until the window comes to the front
        static IntPtr _window;
        static EnumProc _enum;                                // kept so the callback isn't collected mid-call

        static void BeforeEvent()
        {
            try
            {
                if (Application.isFocused || Rejoin.CatchingUp || Watch.Watching) return;
                var hwnd = Window();
                if (hwnd == IntPtr.Zero) return;
                var info = new FlashInfo { hwnd = hwnd, flags = FLASHW_ALL | FLASHW_TIMERNOFG };
                info.size = (uint)Marshal.SizeOf(info);
                FlashWindowEx(ref info);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Attention] " + e.Message); }
        }

        // the game's own visible top-level window
        static IntPtr Window()
        {
            if (_window != IntPtr.Zero) return _window;
            uint me = GetCurrentProcessId();
            _enum ??= (hwnd, _) =>
            {
                GetWindowThreadProcessId(hwnd, out var pid);
                if (pid != me || !IsWindowVisible(hwnd)) return true;
                _window = hwnd;
                return false;
            };
            EnumWindows(_enum, IntPtr.Zero);
            return _window;
        }
    }
}
