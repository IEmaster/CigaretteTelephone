using System.Diagnostics;
using HarmonyLib;

namespace CigaretteTelephone
{
    // Load-only measurements: no per-frame work and no save contents in logs.
    internal static class LoadingTimer
    {
        internal static long Begin(string phase)
        {
            UnityEngine.Debug.LogWarning("[电话订烟/加载诊断] begin " + phase);
            return Stopwatch.GetTimestamp();
        }
        internal static void End(string phase, long start)
        {
            double ms = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
            UnityEngine.Debug.LogWarning("[电话订烟/加载诊断] " + phase + " " + ms.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " ms");
        }
    }
    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.PreLoadStore))]
    internal static class PreloadTiming
    {
        [HarmonyPrefix] private static void Prefix(out long __state) { __state = LoadingTimer.Begin("save pre-read"); }
        [HarmonyPostfix] private static void Postfix(long __state) { LoadingTimer.End("save pre-read", __state); }
    }
    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.LoadGame))]
    internal static class LoadTiming
    {
        [HarmonyPrefix] private static void Prefix(out long __state) { __state = LoadingTimer.Begin("LoadGame total"); }
        [HarmonyPostfix] private static void Postfix(long __state) { LoadingTimer.End("LoadGame total", __state); }
    }
    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.DecodeSaveItem))]
    internal static class InventoryLoadTiming
    {
        [HarmonyPrefix] private static void Prefix(out long __state) { __state = Stopwatch.GetTimestamp(); }
        [HarmonyPostfix] private static void Postfix(string __0, long __state) { LoadingTimer.End("inventory decode (chars=" + (__0 == null ? 0 : __0.Length) + ")", __state); }
    }
    [HarmonyPatch(typeof(ModHook), "FireOnGameLoadedNormal")]
    internal static class NormalHookTiming
    {
        [HarmonyPrefix] private static void Prefix(out long __state) { __state = LoadingTimer.Begin("normal mod callbacks"); }
        [HarmonyPostfix] private static void Postfix(long __state) { LoadingTimer.End("normal mod callbacks", __state); }
    }
    [HarmonyPatch(typeof(ModHook), "FireOnGameLoadedLate")]
    internal static class LateHookTiming
    {
        [HarmonyPrefix] private static void Prefix(out long __state) { __state = LoadingTimer.Begin("late mod callbacks"); }
        [HarmonyPostfix] private static void Postfix(long __state) { LoadingTimer.End("late mod callbacks", __state); }
    }
    [HarmonyPatch(typeof(Shop), nameof(Shop.Loaded))]
    internal static class TobaccoCallbackTiming
    {
        [HarmonyPrefix] private static void Prefix(out long __state) { __state = Stopwatch.GetTimestamp(); }
        [HarmonyPostfix] private static void Postfix(long __state) { LoadingTimer.End("tobacco reward/contact callback", __state); }
    }
}
