using HarmonyLib;
using UnityEngine;

namespace SimHubTelemetry
{
    // The jump pads in the shrink house: a push from below when one throws the player up,
    // and the landing after it, as hard as the fall was. Other falls: see FallHaptics.
    [HarmonyPatch(typeof(PlayerJumpPad), "OnInteract")]
    internal static class JumpPadHaptics
    {
        private const double RepeatSeconds = 0.15;
        // Whoever holds on to a ledge up there does not land.
        private const double LongestFlightSeconds = 10.0;
        private static double _launchedAt = -100.0;
        private static float _launchSpeed;
        private static bool _inFlight;

        [HarmonyPostfix]
        private static void Postfix(PlayerDriver __0, bool __runOriginal)
        {
            if (__runOriginal && __0 != null && __0.controller != null)
                Launch(__0.controller.m_Velocity.y);
        }

        internal static void Launch(float speed)
        {
            double now = Plugin.GetSessionTimeSeconds();
            if (now - _launchedAt < RepeatSeconds)
                return;
            _launchedAt = now;
            _launchSpeed = Mathf.Max(0.1f, speed);
            _inFlight = true;
            // The pad throws at the first touch: strong at once, and long enough for every
            // motor to spin up.
            HapticMixer.ScheduleImpact("Jump pad", HapticTuning.JumpPadIntensity, 520, 0f, 1.0f, 1.0f, 0.9f, 0.7f);
        }

        // False when the player did not come from a jump pad.
        internal static bool Land(float verticalSpeed)
        {
            if (!_inFlight)
                return false;
            _inFlight = false;
            if (Plugin.GetSessionTimeSeconds() - _launchedAt > LongestFlightSeconds)
                return false;
            // Falling as far as the pad threw the player up counts as full.
            float hardness = Mathf.Clamp01(-verticalSpeed / _launchSpeed);
            HapticMixer.ScheduleImpact("Jump pad landing", HapticTuning.JumpPadIntensity * (0.35f + 0.6f * hardness),
                Mathf.RoundToInt(Mathf.Lerp(260f, 420f, hardness)), 0f, 1.0f, 0.9f, 0.6f, 0.4f);
            return true;
        }

        internal static void Reset()
        {
            _inFlight = false;
            _launchedAt = -100.0;
        }
    }

    // The game calls this the moment the player touches the ground, still at falling speed.
    [HarmonyPatch(typeof(PlayerSourceController), "PlayLandingSound")]
    internal static class JumpPadLandingHaptics
    {
        [HarmonyPostfix]
        private static void Postfix(PlayerSourceController __instance)
        {
            if (FallHaptics.IsLocal(__instance) && !JumpPadHaptics.Land(__instance.m_Velocity.y))
                FallHaptics.Land(FallHaptics.Hardness(__instance));
        }
    }
}
