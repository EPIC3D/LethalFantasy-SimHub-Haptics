using BepInEx.Bootstrap;
using HarmonyLib;
using System;
using System.Reflection;

namespace SimHubTelemetry
{
    // Optional support for the "Handle With Care" mod. Its scenes do not run the game's own
    // interaction behaviours, so the regular patches never see them.
    //
    // There is no compile-time reference: everything is looked up by name after start-up,
    // and without the mod nothing is added here.
    //
    //   HandleWithCareSignals   what the mod reports itself (its HapticSignals class)
    //   HandleWithCareScenes    the same, read from the private state of 0.10.0
    //   HandleWithCareEffects   what it feels like, no matter where it comes from
    internal static class HandleWithCareHaptics
    {
        internal const string ModGuid = "com.epicopy.lfpoke";
        private static bool _errorLogged;

        internal static void TryBind(Harmony harmony)
        {
            try
            {
                if (!Chainloader.PluginInfos.TryGetValue(ModGuid, out var info) || info.Instance == null)
                {
                    Plugin.LogDebug("Handle With Care is not installed; its optional haptics stay off.");
                    return;
                }

                // Look for the class, never for the version number. Only one source may be
                // active, otherwise everything would be felt twice.
                Assembly mod = info.Instance.GetType().Assembly;
                if (!HandleWithCareSignals.TryBind(mod) && !HandleWithCareScenes.TryBind(mod, harmony))
                    Plugin.Log?.LogWarning("Handle With Care " + info.Metadata.Version +
                        " was found, but this version is not supported; its haptics stay off.");
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("Handle With Care support could not be set up; everything else keeps working: " + ex);
            }
        }

        // An exception must never travel into the game's or the mod's own update.
        internal static void LogOnce(Exception ex)
        {
            if (_errorLogged)
                return;
            _errorLogged = true;
            Plugin.Log?.LogWarning("Handle With Care haptics error (logged once): " + ex);
        }

        internal static void Reset()
        {
            HandleWithCareSignals.Reset();
            HandleWithCareScenes.Reset();
            HandleWithCareEffects.Reset();
        }
    }
}
