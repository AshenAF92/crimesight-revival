// CRIMESIGHT Revival - hooking into the game: running a method of ours before or after one of the game's.
using System;
using HarmonyLib;
using MethodBase = System.Reflection.MethodBase;

namespace CrimeSightRevival.Mods
{
    /// <summary>One feature's hooks: its log tag and the class that has its methods. One that can't be made is written in
    /// the log and the rest go on.</summary>
    sealed class Hook
    {
        readonly Harmony _h;
        readonly string _tag;
        readonly Type _mine;

        internal Hook(Harmony h, string tag, Type mine) { _h = h; _tag = tag; _mine = mine; }

        /// <summary>args: the types it takes, where several of the game's methods have that name.</summary>
        internal void On(Type type, string method, string prefix = null, string postfix = null, string finalizer = null, Type[] args = null)
        {
            string name = type.Name + "." + method;
            MethodBase m;
            try { m = AccessTools.DeclaredMethod(type, method, args) ?? AccessTools.Method(type, method, args); }
            catch (Exception e) { Plugin.L.LogWarning("[" + _tag + "] " + name + ": " + e.Message); return; }
            On(m, name, prefix, postfix, finalizer);
        }

        /// <summary>m: the game's method (null: written in the log as missing, by its name).</summary>
        internal void On(MethodBase m, string name, string prefix = null, string postfix = null, string finalizer = null)
        {
            if (m == null) { Plugin.L.LogWarning("[" + _tag + "] the game has no " + name); return; }
            try { _h.Patch(m, prefix: Mine(prefix), postfix: Mine(postfix), finalizer: Mine(finalizer)); }
            catch (Exception e) { Plugin.L.LogWarning("[" + _tag + "] " + name + ": " + e.Message); }
        }

        HarmonyMethod Mine(string name) => name == null ? null : new HarmonyMethod(_mine, name);
    }
}
