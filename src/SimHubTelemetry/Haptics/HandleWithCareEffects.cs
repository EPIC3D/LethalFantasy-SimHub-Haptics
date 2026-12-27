using System.Collections.Generic;
using UnityEngine;

namespace SimHubTelemetry
{
    // One frame of the mod's continuous values, 0..1 each, 0 while nothing of the kind happens.
    internal struct HandleWithCareValues
    {
        internal float HandOnYou;
        internal float InLap;
        internal float Hug;
        internal float PressLeft;
        internal float PressRight;
        internal float Growl;
        internal float Carried;
    }

    // What the Handle With Care scenes feel like. Most of them are only camera, sound and
    // picture, so there is no motion to measure: the mod says what happens and how strongly,
    // and motors, rhythm and strength are decided here.
    internal static class HandleWithCareEffects
    {
        internal static void Update(in HandleWithCareValues now, float dt)
        {
            LogChanges(now);
            UpdateTouch(now, dt);
            // A crush or being chewed owns the motors; the ordinary pressure would blur it.
            if (!UpdateCrush(dt) && !UpdateChew())
                UpdatePress(now, dt);
            if (now.Growl > 0f)
                HapticMixer.ReportGrowl(now.Growl);
        }

        // Single moments by name. Names that are not known here are ignored: the mod may
        // add some later.
        internal static void OnMoment(string name, float strength, float side)
        {
            if (name != "HeartLub" && name != "HeartDub")
                Plugin.LogDebug("Handle With Care moment: " + name + " " + strength.ToString("0.00") + ".");

            switch (name)
            {
                case "Stroke": Stroke(strength); break;
                case "HeartLub": Heartbeat(true, strength); break;
                case "HeartDub": Heartbeat(false, strength); break;
                case "Bounce": Bounce("Bounce", strength); break;
                case "BounceLand": Bounce("Bounce landing", strength); break;
                case "Wriggle": Wriggle(strength, side); break;
                case "Squeeze": Squeeze(strength); break;
                case "Stamp": Shake(true, strength); break;
                case "Jolt": Shake(false, strength); break;
                case "CrushWarnBegin": BeginCrush(false); break;
                case "CrushKillBegin": BeginCrush(true); break;
                case "Press": Press(strength); break;
                case "CrushWarnEnd":
                case "CrushKillEnd": EndCrush(); break;
                // The warning only turns dark at first. The final one starts with her
                // pressing down, before the first bite.
                case "GulpKillBegin": Bite(1f); break;
                case "Bite": Bite(strength); break;
                case "GulpWarnEnd":
                case "GulpKillEnd": EndChew(); break;
            }
        }

        internal static void Reset()
        {
            _strokeAt = -10.0;
            _touch = 0f;
            _lastLubAt = -10.0;
            _fastHeart = false;
            _lastWriggleAt = -10.0;
            _crushOn = false;
            _chewLevel = 0f;
            _loggedValues = 0;
        }

        // ---- Her hand on you, her lap, her hug

        private const double StrokeSeconds = 1.4;
        private const float HugBreathSeconds = 3.9f;
        private static double _strokeAt = -10.0;
        private static float _strokeStrength;
        private static float _strokeDirection = 1f;
        private static float _touch;
        private static float _breathPhase;

        private static void Stroke(float strength)
        {
            _strokeAt = Plugin.GetSessionTimeSeconds();
            // 0.45 and more while she is awake; her sleepy strokes are lighter.
            _strokeStrength = strength < 0.45f
                ? 0.75f * Mathf.Clamp01(strength / 0.45f)
                : Mathf.Lerp(0.75f, 1f, Mathf.InverseLerp(0.45f, 0.85f, strength));
            _strokeDirection = -_strokeDirection;
        }

        private static void UpdateTouch(in HandleWithCareValues now, float dt)
        {
            float hug = Mathf.Clamp01(now.Hug);
            bool lap = hug > 0f || now.InLap > 0.5f;
            float progress = Mathf.Clamp01((float)((Plugin.GetSessionTimeSeconds() - _strokeAt) / StrokeSeconds));

            // Quick to rise, slow to fade, gliding from one shoulder to the other.
            // A reported stroke is always felt: not every one comes from the hand that
            // HandOnYou stands for.
            float target = _strokeStrength * Mathf.Sin(Mathf.PI * Mathf.Pow(progress, 0.7f));
            float side = _strokeDirection * Mathf.Lerp(-1f, 1f, progress);

            _breathPhase = (_breathPhase + dt / HugBreathSeconds) % 1f;
            float swell = 0.5f - 0.5f * Mathf.Cos(_breathPhase * 2f * Mathf.PI);
            if (hug > 0f)
            {
                // Her arms hold still in the hug, so a slow caress goes with her breath.
                target = Mathf.Max(target * (1f - hug), hug * (0.2f + 0.7f * swell));
                side = Mathf.Lerp(side, Mathf.Sin(_breathPhase * 2f * Mathf.PI), hug);
            }

            _touch = Mathf.MoveTowards(_touch, target, dt * 5f);
            if (_touch > 0.02f)
                HapticMixer.ReportPet(_touch, side);
            if (lap)
                HapticMixer.ReportLapCaress(Mathf.Max(_touch, HapticTuning.LapIdleLevel * swell));
        }

        // ---- Heartbeat

        private const float MinimumHeartbeatCloseness = 0.25f;
        private const float ElevatedBeatsPerMinute = 80f;
        private static double _lastLubAt = -10.0;
        private static bool _fastHeart;

        private static void Heartbeat(bool lub, float closeness)
        {
            if (lub)
            {
                // Only the beats are reported: the time between two of them is her pace.
                double now = Plugin.GetSessionTimeSeconds();
                double interval = now - _lastLubAt;
                _lastLubAt = now;
                _fastHeart = interval > 0.2 && interval <= 60.0 / ElevatedBeatsPerMinute;
            }

            // In a real hug the game's own heartbeat is already felt.
            if (closeness >= MinimumHeartbeatCloseness && !HeartbeatHaptics.IsActive)
                HapticMixer.ScheduleHeartbeatPulse(lub, _fastHeart, true);
        }

        // ---- Single hits

        // Below this a jolt fades out towards nothing instead of keeping a noticeable minimum.
        private const float LightShake = 0.17f;
        private const float SmallestShake = 0.03f;
        private const double WriggleCooldownSeconds = 0.15;
        private static bool _nextWriggleOnLeft = true;
        private static double _lastWriggleAt = -10.0;

        private static bool BigSceneRunning => _crushOn || _chewLevel > 0f;

        // The flight itself is weightless and stays silent; only the landings are reported.
        private static void Bounce(string category, float hardness)
        {
            hardness = Mathf.Clamp01(hardness);
            HapticMixer.ScheduleImpact(category, HapticTuning.BounceIntensity * (0.35f + 0.65f * hardness),
                Mathf.RoundToInt(Mathf.Lerp(220f, 380f, hardness)), 0f, 1.0f, 0.8f, 0.5f, 0.3f);
        }

        // Every wriggle pushes from one side, then the other.
        private static void Wriggle(float strength, float side)
        {
            double now = Plugin.GetSessionTimeSeconds();
            if (BigSceneRunning || now - _lastWriggleAt < WriggleCooldownSeconds)
                return;
            _lastWriggleAt = now;
            if (side == 0f)
            {
                side = _nextWriggleOnLeft ? -1f : 1f;
                _nextWriggleOnLeft = !_nextWriggleOnLeft;
            }
            HapticMixer.ScheduleImpact("Wriggle", HapticTuning.SqueezeIntensity * (0.6f + 0.4f * Mathf.Clamp01(strength)),
                300, side, 0.5f, 0.9f, 1.0f, 0.9f);
        }

        private static void Squeeze(float strength)
        {
            if (!BigSceneRunning)
                HapticMixer.ScheduleImpact("Squeeze", HapticTuning.SqueezeIntensity * Mathf.Clamp01(strength),
                    380, 0f, 0.8f, 1.0f, 1.0f, 0.8f);
        }

        private static void Shake(bool stamp, float strength)
        {
            if (BigSceneRunning || strength < SmallestShake)
                return;
            float intensity = HapticTuning.JoltIntensity * (0.3f + 0.7f * Mathf.Clamp(strength, LightShake, 1f)) *
                Mathf.Clamp01(strength / LightShake);
            if (stamp)
                HapticMixer.ScheduleImpact("Handle With Care stamp", intensity, 480, 0f, 1.0f, 0.9f, 0.7f, 0.5f);
            else
                HapticMixer.ScheduleImpact("Handle With Care jolt", intensity, 320, 0f, 0.7f, 1.0f, 1.0f, 0.7f);
        }

        // ---- Crushed: the whole left and the whole right side in turn, from the first press
        // to the end. The final one runs at full strength.

        private const float CrushTurnSeconds = 0.7f;
        private const float WarningCrushLevel = 0.75f;
        // The mod always reports the end. Should that ever fail, the motors still stop.
        private const double CrushTimeoutSeconds = 15.0;
        private static bool _crushOn;
        private static bool _crushFinal;
        private static float _crushPress;
        private static float _crushPhase;
        private static double _crushAliveAt;
        private static double _crushEndedAt;

        private static void BeginCrush(bool final)
        {
            _crushOn = true;
            _crushFinal = final;
            _crushPress = 0f;
            _crushPhase = 0f;
            _crushAliveAt = Plugin.GetSessionTimeSeconds();
            _crushEndedAt = -1.0;
        }

        // In a crush each press is tighter than the one before and starts a new left-right
        // turn. On its own it is a single push, from very light to her full weight.
        private static void Press(float strength)
        {
            if (!_crushOn)
            {
                if (!BigSceneRunning)
                    HapticMixer.ScheduleImpact("Press", HapticTuning.SqueezeIntensity * (0.3f + 0.7f * Mathf.Clamp01(strength)),
                        400, 0f, 0.8f, 1.0f, 1.0f, 0.8f);
                return;
            }
            _crushPress = Mathf.Clamp01(strength);
            _crushPhase = 0f;
            _crushAliveAt = Plugin.GetSessionTimeSeconds();
        }

        private static void EndCrush()
        {
            if (_crushOn && _crushEndedAt < 0.0)
                _crushEndedAt = Plugin.GetSessionTimeSeconds();
        }

        private static bool UpdateCrush(float dt)
        {
            if (!_crushOn)
                return false;
            double now = Plugin.GetSessionTimeSeconds();
            if (now - _crushAliveAt > CrushTimeoutSeconds)
                EndCrush();

            float level = _crushFinal ? 1f : WarningCrushLevel * (0.8f + 0.2f * _crushPress);
            if (_crushEndedAt >= 0.0)
            {
                // The final one goes on for a moment in the dark.
                float hold = _crushFinal ? 0.5f : 0f;
                float fade = _crushFinal ? 0.5f : 0.8f;
                level *= 1f - Mathf.Clamp01(((float)(now - _crushEndedAt) - hold) / fade);
                if (level <= 0f)
                {
                    _crushOn = false;
                    return false;
                }
            }

            _crushPhase = (_crushPhase + dt / CrushTurnSeconds) % 1f;
            HapticMixer.ReportCrush(level, level, level, Turn(_crushPhase, 0, 2), Turn(_crushPhase, 1, 2));
            return true;
        }

        // ---- Chewed: seat and lower back, mid back, upper back, once around per bite.

        private const float ChewSeconds = 0.8f;
        private const float BiteSeconds = 0.9f;
        private const float FinalBiteSeconds = 1.7f;
        // Short, so that the upper back gets its full turn before the next bite.
        private const float ChewFadeSeconds = 0.15f;
        private static float _chewLevel;
        private static double _chewAt;
        private static double _chewEndedAt;

        private static void Bite(float strength)
        {
            _chewLevel = Mathf.Clamp01(strength);
            _chewAt = Plugin.GetSessionTimeSeconds();
            _chewEndedAt = -1.0;
        }

        private static void EndChew()
        {
            if (_chewLevel > 0f && _chewEndedAt < 0.0)
                _chewEndedAt = Plugin.GetSessionTimeSeconds();
        }

        private static bool UpdateChew()
        {
            if (_chewLevel <= 0f)
                return false;
            double now = Plugin.GetSessionTimeSeconds();
            float age = (float)(now - _chewAt);
            // Lasts until the next bite, which starts the wave again; the very last one of
            // the final scene goes on until the swallow.
            float remaining = (_chewLevel >= 1f ? FinalBiteSeconds : BiteSeconds) - age;
            if (_chewEndedAt >= 0.0)
                remaining = Mathf.Min(remaining, ChewFadeSeconds - (float)(now - _chewEndedAt));
            if (remaining <= 0f)
            {
                _chewLevel = 0f;
                return false;
            }

            float level = _chewLevel * Mathf.Clamp01(remaining / ChewFadeSeconds);
            float phase = age / ChewSeconds % 1f;
            HapticMixer.ReportCrush(level * Turn(phase, 0, 3), level * Turn(phase, 1, 3),
                level * Turn(phase, 2, 3), 1f, 1f);
            return true;
        }

        // How much it is this part's turn: full in its own share of the cycle, with a short
        // crossfade to its neighbours.
        private static float Turn(float phase, int index, int count)
        {
            float distance = Mathf.Abs(phase * count - (index + 0.5f));
            distance = Mathf.Min(distance, count - distance);
            return Mathf.Clamp01((0.65f - distance) / 0.3f);
        }

        // ---- Enclosed: a slow pressure that wanders between the left and the right side.

        private const float PressWanderSeconds = 3.2f;
        private const float PressWander = 0.65f;
        private const float HugPress = 0.6f;
        private static float _pressPhase;

        private static void UpdatePress(in HandleWithCareValues now, float dt)
        {
            _pressPhase = (_pressPhase + dt / PressWanderSeconds) % 1f;
            float sway = Mathf.Sin(_pressPhase * 2f * Mathf.PI);

            // Where the mod already tells the sides apart, its own rhythm is kept.
            float left = Mathf.Clamp01(now.PressLeft);
            float right = Mathf.Clamp01(now.PressRight);
            float strongest = Mathf.Max(left, right);
            float wander = strongest > 0f
                ? PressWander * (1f - Mathf.Abs(left - right) / strongest) : 0f;
            left *= 1f - wander * (0.5f - 0.5f * sway);
            right *= 1f - wander * (0.5f + 0.5f * sway);

            // Her arms close from both sides at once and move with her breath.
            float hug = Mathf.Clamp01(now.Hug) * HugPress * (0.75f + 0.25f * sway);
            left = Mathf.Max(left, hug);
            right = Mathf.Max(right, hug);
            if (left > 0.02f || right > 0.02f)
                HapticMixer.ReportPress(left, right);
        }

        // ---- Diagnostics: the mod does not log its continuous values.

        private static int _loggedValues;

        private static void LogChanges(in HandleWithCareValues now)
        {
            int active = (now.HandOnYou > 0f ? 1 : 0) | (now.InLap > 0f ? 2 : 0) |
                (now.Hug > 0f ? 4 : 0) | (now.PressLeft > 0.02f || now.PressRight > 0.02f ? 8 : 0) |
                (now.Growl > 0f ? 16 : 0) | (now.Carried > 0f ? 32 : 0);
            if (active == _loggedValues)
                return;
            _loggedValues = active;

            var names = new List<string>();
            foreach (string name in new[] { "hand on you", "lap", "hug", "pressure", "growl", "carried" })
            {
                if ((active & 1) != 0)
                    names.Add(name);
                active >>= 1;
            }
            Plugin.LogDebug("Handle With Care values: " +
                (names.Count > 0 ? string.Join(", ", names.ToArray()) : "none") + ".");
        }
    }
}
