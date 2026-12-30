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
            var on = new Hook(h, "Player", typeof(Player));
            // where the game reads Steam's; and before signing in, in case Steam started before the plugin
            on.On(typeof(SteamSystem), nameof(SteamSystem.Initialize), postfix: nameof(Apply));
            on.On(typeof(NetworkManager), nameof(NetworkManager.HasAccount), prefix: nameof(Apply));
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
