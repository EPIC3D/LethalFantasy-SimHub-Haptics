using UnityEngine;

namespace SimHubTelemetry
{
    // Carried on a giantess' hands without the game's own pickup, so the regular lift
    // patches do not run. She may have grown many times by then, and so has every movement
    // of hers: it is measured against her size, so that being taken up feels the same as in
    // the menu. The scene cut filter stays off here: the mod only reports being carried
    // while the player really moves with her, and she can be very quick.
    internal static class HandleWithCareCarry
    {
        private const float LobbyScale = 0.8f;   // her usual size there, where the lift was tuned
        private const float HabitSeconds = 4f;
        private const float HabitRelief = 0.6f;
        private static readonly HumanBodyBones[] Hands = { HumanBodyBones.LeftHand, HumanBodyBones.RightHand };
        private static readonly InteractionHaptics.LiftMeter Meter = new InteractionHaptics.LiftMeter(dropCuts: false);
        private static Giantess _carrier;
        private static float _habit;
        private static double _nextLogAt;

        internal static void Begin()
        {
            Reset();
            _carrier = FindCarrier();
            Plugin.LogDebug("Carried by " + (_carrier != null
                ? _carrier.name + ", scale " + _carrier.scale.ToString("0.00") : "an unknown giantess") + ".");
            HapticMixer.ScheduleImpact("Taken onto her hand", HapticTuning.GrabIntensity, 350, 0f,
                1.0f, 0.9f, 0.7f, 0.5f, 0.4f);
        }

        // The player stands on her hand, so the player's own position is the hand's motion.
        internal static void Update(float dt)
        {
            float size = _carrier != null ? Mathf.Max(1f, _carrier.scale / LobbyScale) : 1f;
            Update(PlayerDriver.GetPlayerPosition(), dt, size);
        }

        internal static void Update(Vector3 position, float dt, float size)
        {
            float signal = Meter.Update(position, dt, size);
            float strength = Mathf.Abs(signal);

            // Being taken up or set down is felt in full. Walking about with the player
            // rocks them all the time, so the longer it goes on, the softer it gets.
            _habit = Mathf.Lerp(_habit, strength, 1f - Mathf.Exp(-dt / HabitSeconds));
            strength *= 1f - HabitRelief * _habit;
            HapticMixer.ReportLift(strength, signal >= 0f ? 1f : -1f);

            double now = Plugin.GetSessionTimeSeconds();
            if (strength > 0.05f && now >= _nextLogAt)
            {
                _nextLogAt = now + 1.0;
                Plugin.LogDebug("Carried lift: signal=" + signal.ToString("0.00") + ", felt=" +
                    strength.ToString("0.00") + ", size x" + size.ToString("0.0") + ".");
            }
        }

        internal static void End()
        {
            Reset();
            HapticMixer.ReportLift(0f, 0f);
        }

        internal static void Reset()
        {
            Meter.Reset();
            _carrier = null;
            _habit = 0f;
        }

        // Whoever has a hand closest to the player.
        private static Giantess FindCarrier()
        {
            Vector3 player = PlayerDriver.GetPlayerPosition();
            Giantess carrier = null;
            float nearest = float.MaxValue;
            foreach (Giantess giantess in UnityEngine.Object.FindObjectsOfType<Giantess>())
            {
                Animator animator = giantess.animator;
                if (animator == null || !animator.isHuman)
                    continue;
                foreach (HumanBodyBones bone in Hands)
                {
                    Transform hand = animator.GetBoneTransform(bone);
                    float distance = hand != null ? Vector3.Distance(hand.position, player) : float.MaxValue;
                    if (distance >= nearest)
                        continue;
                    nearest = distance;
                    carrier = giantess;
                }
            }
            return carrier;
        }
    }
}
