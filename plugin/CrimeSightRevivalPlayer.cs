// CRIMESIGHT Revival - who you are for the server: your player ID and the name others see.
//
// The game takes both from Steam. With Steam closed it has no ID (every player without one would be the same player)
// and shows your Windows user name. The launcher leaves yours in csr_live/player.json, only used when Steam gives none.
using System;
using System.IO;
using System.Text.Json;
using HarmonyLib;

namespace CrimeSightRevival.Mods
{
    static class Player
    {
        class Data
        {
            public string platform_id { get; set; }
            public string name { get; set; }
        }

        public static void Init(Harmony h)
        {
            // where the game reads Steam's; and before signing in, in case Steam started before the plugin
            Patch(h, AccessTools.Method(typeof(SteamSystem), nameof(SteamSystem.Initialize)), postfix: nameof(Apply));
            Patch(h, AccessTools.Method(typeof(NetworkManager), nameof(NetworkManager.HasAccount)), prefix: nameof(Apply));
        }

        static void Patch(Harmony h, System.Reflection.MethodBase m, string prefix = null, string postfix = null)
        {
            try
            {
                if (m == null) { Plugin.L.LogWarning("[Player] method not found for " + (prefix ?? postfix)); return; }
                HarmonyMethod Hm(string n) => n == null ? null : new HarmonyMethod(AccessTools.Method(typeof(Player), n));
                h.Patch(m, prefix: Hm(prefix), postfix: Hm(postfix));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Player] " + m?.Name + ": " + e.Message); }
        }

        static void Apply()
        {
            try
            {
                var file = Path.Combine(LiveMods.LiveDir, "player.json");
                if (!File.Exists(file)) return;
                var p = JsonSerializer.Deserialize<Data>(File.ReadAllText(file));
                if (p == null) return;
                if (string.IsNullOrEmpty(ApiServer.PlatformId) && !string.IsNullOrEmpty(p.platform_id))
                {
                    ApiServer.PlatformId = p.platform_id;
                    Plugin.L.LogInfo("[Player] no Steam: playing with the launcher's account");
                }
                if (string.IsNullOrEmpty(SteamSystem.steamName) && !string.IsNullOrEmpty(p.name))
                    SteamSystem.steamName = p.name;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Player] " + e.Message); }
        }
    }
}
