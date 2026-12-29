using HarmonyLib;
using UnityEngine;

namespace SimHubTelemetry
{
    // The player shrinking and growing back: a light tingle all over the body for as long as
    // the size really changes, running down the back while shrinking and up while growing.
    // Every change of size goes through this method, whatever causes it.
    [HarmonyPatch(typeof(PlayerDriver), "UpdatePlayerScale")]
    internal static class PlayerSizeHaptics
    {
        // Relative change per second that counts as full; the slow ends fade by themselves.
        private const float FullRate = 0.4f;
        private static int _player;
        private static float _lastSize = -1f;

        [HarmonyPostfix]
        private static void Postfix(PlayerDriver __instance)
        {
            if (__instance == PlayerDriver.LocalPlayer)
                Follow(__instance.GetInstanceID(), __instance.transform.localScale.y, Time.deltaTime);
        }

        internal static void Follow(int player, float size, float dt)
        {
            float last = player == _player ? _lastSize : -1f;
            _player = player;
            _lastSize = size;
            if (last <= 0f || size <= 0f || dt <= 0f || Mathf.Approximately(last, size))
                return;
            float change = Mathf.Log(size / last);
            HapticMixer.ReportTingle(Mathf.Clamp01(Mathf.Abs(change) / dt / FullRate), change > 0f);
        }

        internal static void Reset() => _lastSize = -1f;
    }

    // The magic that takes hold of the player before the shrink house shrinks them.
    [HarmonyPatch(typeof(PlayerSFX), "PlayShrinkParticlesSFX")]
    internal static class ShrinkMagicHaptics
    {
        [HarmonyPostfix]
        private static void Postfix() => HapticMixer.StartTingleBuildUp();
    }
}
