using HarmonyLib;

namespace SimHubTelemetry
{
    // The ESC pause menu opens and closes through PauseMenu.SetCanvas, which also
    // sets Time.timeScale to 0 / 1. While it is open the motors are held at zero
    // and haptic time is frozen; on resume everything continues where it stopped.
    [HarmonyPatch(typeof(PauseMenu), "SetCanvas")]
    internal static class PauseHaptics
    {
        [HarmonyPostfix]
        private static void Postfix(bool state)
        {
            Plugin.SetPaused(state);
        }
    }
}
