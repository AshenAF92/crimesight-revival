// CRIMESIGHT Revival - your own music, or the game's in other moments.
//
// The launcher leaves in csr_live/music the songs picked in Mods > Music, turned into what the game's sound engine (Wwise)
// plays (the game's own pieces are played from its files), a small bank with our own version of each piece that changes,
// and music.json, which says which ones (music.py). The bank is loaded next to the game's and its events are asked for
// instead of the originals: everything else about the music (when it starts, its fades, its volume) is still the game's.
// Only you hear it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using HarmonyLib;
using UnityEngine;

namespace CrimeSightRevival.Mods
{
    static class Music
    {
        public sealed class Index
        {
            public string bank { get; set; }
            public string[] events { get; set; }
        }

        static string Dir => Path.Combine(LiveMods.LiveDir, "music");
        static readonly HashSet<string> _ours = new();      // the game's events that play ours
        static string _bank = "";
        static uint _bankId;
        static bool _folderAdded;
        static DateTime _seen;
        static float _next;

        public static void Init(Harmony h)
        {
            var on = new Hook(h, "Music", typeof(Music));
            on.On(typeof(AkSoundEngine), nameof(AkSoundEngine.PostEvent), prefix: nameof(BeforePostEvent),
                args: new[] { typeof(string), typeof(GameObject) });
        }

        /// <summary>The event that is really asked for when the game asks for that one.</summary>
        internal static string Named(string ev) => ev != null && _ours.Contains(ev) ? _bank + "_" + ev : ev;

        static void BeforePostEvent(ref string __0) => __0 = Named(__0);

        // every few seconds: if the launcher changed the songs, they change here too, also the one that is playing
        public static void Frame()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 2f;
            var file = Path.Combine(Dir, "music.json");
            var when = File.Exists(file) ? File.GetLastWriteTimeUtc(file) : default;
            if (when == _seen || !AkSoundEngine.IsInitialized()) return;
            var ix = when == default ? new Index() : JsonSerializer.Deserialize<Index>(File.ReadAllText(file));
            _seen = when;
            if ((ix.bank ?? "") == _bank) return;
            string playing = AudioManager.Instance == null ? null : AudioManager.PlayingBgmName;      // without the "Play_"
            if (!string.IsNullOrEmpty(playing)) AudioManager.StopBGM();    // with the names it started with
            Unload();
            if (!string.IsNullOrEmpty(ix.bank)) Load(ix);
            if (!string.IsNullOrEmpty(playing)) AudioManager.PlayBGM("Play_" + playing);
        }

        static void Load(Index ix)
        {
            if (!_folderAdded)
            {
                var r = AkSoundEngine.AddBasePath(Dir + Path.DirectorySeparatorChar);
                if (r != AKRESULT.AK_Success) { Plugin.L.LogWarning("[Music] folder: " + r); return; }
                _folderAdded = true;
            }
            var data = File.ReadAllBytes(Path.Combine(Dir, ix.bank + ".bnk"));
            var room = Marshal.AllocHGlobal(data.Length + 16);
            try
            {
                var at = new IntPtr((room.ToInt64() + 15) & ~15L);      // the engine wants it at a multiple of 16
                Marshal.Copy(data, 0, at, data.Length);
                var r = AkSoundEngine.LoadBankMemoryCopy(at, (uint)data.Length, out _bankId);
                if (r != AKRESULT.AK_Success) { Plugin.L.LogWarning("[Music] bank: " + r); return; }
            }
            finally { Marshal.FreeHGlobal(room); }
            _bank = ix.bank;
            _ours.UnionWith(ix.events ?? Array.Empty<string>());
            Plugin.L.LogInfo("[Music] changed: " + _ours.Count + " events");
        }

        static void Unload()
        {
            if (_bank == "") return;
            AkSoundEngine.UnloadBank(_bankId, IntPtr.Zero);
            _ours.Clear();
            _bank = "";
        }
    }
}
