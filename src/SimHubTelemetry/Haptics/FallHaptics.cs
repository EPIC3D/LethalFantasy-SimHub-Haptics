using HarmonyLib;
using UnityEngine;

namespace SimHubTelemetry
{
    // Falling: air rushing past, faster falls stronger, and the landing. Speeds are compared
    // with the player's own jump, because gravity and jumps change with their size: a hop on
    // flat ground lands at about the speed it started with. At normal size hops stay silent;
    // a shrunk player feels them lightly.
    [HarmonyPatch(typeof(PlayerSourceController), "UpdateMovement")]
    internal static class FallHaptics
    {
        private const float SmallSize = 0.5f;

        [HarmonyPostfix]
        private static void Postfix(PlayerSourceController __instance)
        {
            if (__instance.m_Grounded || !IsLocal(__instance))
                return;
            float hardness = Hardness(__instance);
            if (hardness > 0f)
                HapticMixer.ReportFall(hardness);
        }

        internal static bool IsLocal(PlayerSourceController controller) =>
            controller.playerDriver != null && controller.playerDriver == PlayerDriver.LocalPlayer;

        internal static float Hardness(PlayerSourceController controller) =>
            Hardness(-controller.m_Velocity.y, controller.GetJumpSpeed,
                controller.playerDriver.transform.localScale.y < SmallSize);

        // 0 = no fall worth feeling, 1 = as hard as it gets.
        internal static float Hardness(float fallSpeed, float jumpSpeed, bool small)
        {
            float jumps = fallSpeed / Mathf.Max(0.1f, jumpSpeed);
            return small ? Mathf.InverseLerp(0.8f, 2.6f, jumps) : Mathf.InverseLerp(1.15f, 3.5f, jumps);
        }

        internal static void Land(float hardness)
        {
            if (hardness > 0f)
                HapticMixer.ScheduleImpact("Landing", HapticTuning.FallIntensity * (0.3f + 0.7f * hardness),
                    Mathf.RoundToInt(Mathf.Lerp(240f, 460f, hardness)), 0f, 1.0f, 0.9f, 0.6f, 0.4f);
        }
    }
}
