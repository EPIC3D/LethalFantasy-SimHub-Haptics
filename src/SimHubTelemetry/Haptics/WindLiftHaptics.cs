using HarmonyLib;
using UnityEngine;

namespace SimHubTelemetry
{
    // The whirlwinds that carry the player up: a wave runs up the back, again and again, for
    // as long as the wind lifts. The push of a giantess' step uses the same receiver but
    // another kind of zone, and is left out.
    [HarmonyPatch(typeof(PlayerWindZoneReceiver), "ApplyVelocity")]
    internal static class WindLiftHaptics
    {
        [HarmonyPostfix]
        private static void Postfix(PlayerWindZoneReceiver __instance, (Vector3, bool) __result)
        {
            if (!__result.Item2 || __instance.player != PlayerDriver.LocalPlayer)
                return;
            foreach (PlayerWindZone zone in __instance.zones.Keys)
            {
                if (!(zone is PlayerWindZoneSimple))
                    continue;
                HapticMixer.ReportWind();
                return;
            }
        }
    }
}
