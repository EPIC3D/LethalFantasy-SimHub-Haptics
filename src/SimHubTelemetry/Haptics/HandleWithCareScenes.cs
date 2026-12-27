using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SimHubTelemetry
{
    // Handle With Care 0.10.0 has no HapticSignals class yet. This reads its private scene
    // state by name and turns it into the same values and moments, so that both versions
    // feel the same. A name that is missing reads as zero: only that effect stays off.
    internal static class HandleWithCareScenes
    {
        private const string TypeName = "LFPoke.PokeRunner";
        private const float FullJolt = 3.5f;
        // The mod's highest bounce leaves her chest at 12 player heights per second.
        private const float TopBounceSpeedInPlayerHeights = 12f;
        // The shield pop that ends the warning crush shakes the view by 2, its presses by less.
        private const float ShieldPopJolt = 1.9f;
        // The mod plays the final bites louder (1.5) than the warning ones (1.3).
        private const float FinalBiteVolume = 1.4f;

        private static readonly Dictionary<string, FieldInfo> Fields = new Dictionary<string, FieldInfo>();
        private static object _kissTrap;
        private static object _runner;
        private static string _scene;
        private static bool _crushSeen;
        private static float _lastSqueezePulse;
        private static bool _lastDubNext;
        private static int _lastHeartFrame = -10;
        private static float _lastVerticalSpeed;

        // False when this version of the mod is not supported either.
        internal static bool TryBind(Assembly mod, Harmony harmony)
        {
            Type runner = mod.GetType(TypeName);
            if (runner == null)
                return false;

            var missing = new List<string>();
            FindFields(runner, missing);

            void After(MethodInfo target, string postfix, string name)
            {
                try
                {
                    if (target != null)
                    {
                        harmony.Patch(target, postfix: new HarmonyMethod(typeof(HandleWithCareScenes), postfix));
                        return;
                    }
                }
                catch (Exception ex)
                {
                    Plugin.Log?.LogWarning("Handle With Care " + name + " could not be patched: " + ex.Message);
                }
                missing.Add(name);
            }

            After(OnlyMethod(runner, "Update"), nameof(AfterUpdate), "Update");
            After(Method(runner, "StartCamJolt", typeof(float), typeof(bool)), nameof(AfterJolt), "StartCamJolt");
            After(Method(runner, "BounceBloop", typeof(float)), nameof(AfterBloop), "BounceBloop");
            After(Method(runner, "PlayGameSound", typeof(string), typeof(float)), nameof(AfterSound), "PlayGameSound");
            After(Method(runner, "PetRustle", typeof(float), typeof(float)), nameof(AfterRustle), "PetRustle");
            After(OnlyMethod(runner, "BounceArc"), nameof(AfterBounceArc), "BounceArc");
            After(OnlyMethod(runner, "ListenHeart"), nameof(AfterHeart), "ListenHeart");
            After(AccessTools.Method(typeof(PlayerDriver), "BreakShield"), nameof(AfterShieldBreak), "BreakShield");

            Plugin.Log?.LogInfo("Handle With Care has no signals in this version; its scenes are read directly.");
            if (missing.Count > 0)
                Plugin.Log?.LogWarning("Handle With Care scenes: not found in this version (their effects stay off): " +
                    string.Join(", ", missing.ToArray()) + ".");
            return true;
        }

        internal static void FindFields(Type runner, List<string> missing)
        {
            void Find(Type expected, params string[] names)
            {
                foreach (string name in names)
                {
                    FieldInfo field = runner.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    if (field != null && field.FieldType == expected)
                        Fields[name] = field;
                    else
                        missing.Add(name);
                }
            }

            Find(typeof(float), "_nestW", "_kneadW", "_kneadW2", "_kneadT", "_cageW", "_squeezePulse", "_hugW",
                "_kissPullU", "_blackout", "_zoom", "_bH", "_sleepK");
            Find(typeof(bool), "_nestOn", "_bStuckOn", "_eating", "_bCrush", "_bFinal", "_petNear", "_petLap",
                "_lapOn", "_bArc", "_hbDubNext");
            Find(typeof(Vector3), "_bVel");
            Find(typeof(AudioSource), "_growlSrc");

            FieldInfo kiss = runner.GetField("_kiss", BindingFlags.Instance | BindingFlags.NonPublic);
            if (kiss != null && kiss.FieldType.IsEnum && Enum.IsDefined(kiss.FieldType, "Trap"))
            {
                Fields["_kiss"] = kiss;
                _kissTrap = Enum.Parse(kiss.FieldType, "Trap");
            }
            else
                missing.Add("_kiss");
        }

        private static MethodInfo Method(Type type, string name, params Type[] arguments) =>
            type.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
                null, arguments, null);

        // Without overloads the name is enough, whatever arguments another version has.
        private static MethodInfo OnlyMethod(Type type, string name)
        {
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic |
                BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                if (method.Name == name)
                    return method;
            }
            return null;
        }

        private static float Number(object runner, string name) =>
            Fields.TryGetValue(name, out FieldInfo field) ? (float)field.GetValue(runner) : 0f;

        private static bool Flag(object runner, string name) =>
            Fields.TryGetValue(name, out FieldInfo field) && (bool)field.GetValue(runner);

        internal static void Reset()
        {
            _runner = null;
            _scene = null;
            _lastSqueezePulse = 0f;
            _lastHeartFrame = -10;
            _lastVerticalSpeed = 0f;
            // _crushSeen stays: the mod's flag can outlive the reload, and forgetting that the
            // crush has ended would start it again in the lobby.
        }

        // ---- Values

        private static void AfterUpdate(object __instance)
        {
            try
            {
                _runner = __instance;
                FollowScenes(__instance);

                // Her fist or her thighs: this jumps to 1 on every squeeze and fades.
                float pulse = Number(__instance, "_squeezePulse");
                if (pulse > _lastSqueezePulse + 0.1f)
                    HandleWithCareEffects.OnMoment("Squeeze", 1f, 0f);
                _lastSqueezePulse = pulse;

                HandleWithCareEffects.Update(ReadValues(__instance), Time.deltaTime);
            }
            catch (Exception ex)
            {
                HandleWithCareHaptics.LogOnce(ex);
            }
        }

        // The same sums as in the mod's own signals.
        internal static HandleWithCareValues ReadValues(object runner)
        {
            float hug = Mathf.Clamp01(Number(runner, "_hugW"));

            float both = Mathf.Max(0.7f * Number(runner, "_cageW"), Flag(runner, "_bStuckOn") ? 0.7f : 0f);
            if (_kissTrap != null && _kissTrap.Equals(Fields["_kiss"].GetValue(runner)))
                both = Mathf.Max(both, 0.3f + 0.6f * Mathf.Clamp01(Number(runner, "_kissPullU")));
            if (Flag(runner, "_eating"))
                both = Mathf.Max(both, 0.6f * Number(runner, "_zoom"), Number(runner, "_blackout"));

            float left = both, right = both;
            float nest = Flag(runner, "_nestOn") ? Mathf.Clamp01(Number(runner, "_nestW")) : 0f;
            if (nest > 0f)
            {
                float turn = 0.5f + 0.5f * Mathf.Sin(Number(runner, "_kneadT") * Mathf.PI * 2f * 0.8f);
                left = Mathf.Max(left, nest * Mathf.Max(0.5f, Number(runner, "_kneadW2") * (1f - turn)));
                right = Mathf.Max(right, nest * Mathf.Max(0.5f, Number(runner, "_kneadW") * turn));
            }

            return new HandleWithCareValues
            {
                HandOnYou = Flag(runner, "_petNear") ? 1f : 0f,
                InLap = hug > 0f || (Flag(runner, "_petLap") && Flag(runner, "_lapOn")) ? 1f : 0f,
                Hug = hug,
                PressLeft = Mathf.Clamp01(left),
                PressRight = Mathf.Clamp01(right),
                Growl = ReadGrowl(runner)
            };
        }

        // As loud as the player hears it.
        private static float ReadGrowl(object runner)
        {
            if (!Fields.TryGetValue("_growlSrc", out FieldInfo field) ||
                !(field.GetValue(runner) is AudioSource growl) || growl == null || !growl.isPlaying)
                return 0f;
            float distance = Vector3.Distance(PlayerDriver.GetCameraPosition(), growl.transform.position);
            return Mathf.Clamp01(growl.volume) *
                (1f - Mathf.InverseLerp(growl.minDistance, growl.maxDistance * 0.5f, distance));
        }

        // ---- Scenes with a begin and an end; here the mod only has flags for them.

        private static void Begin(string scene)
        {
            End();
            _scene = scene;
            HandleWithCareEffects.OnMoment(scene + "Begin", 1f, 0f);
        }

        private static void End()
        {
            if (_scene == null)
                return;
            string scene = _scene;
            _scene = null;
            HandleWithCareEffects.OnMoment(scene + "End", 1f, 0f);
        }

        private static void FollowScenes(object runner)
        {
            bool crush = Flag(runner, "_bCrush");
            if (crush && !_crushSeen)
                Begin(Flag(runner, "_bFinal") ? "CrushKill" : "CrushWarn");
            else if (_scene == "CrushKill" ? !crush || Number(runner, "_blackout") >= 1f : _scene == "CrushWarn" && !crush)
                End();
            _crushSeen = crush;

            if (_scene == "GulpKill" && !Flag(runner, "_eating"))
                End();
        }

        // Her shield pop in the dark opens the final bites; the warning has none.
        private static void AfterShieldBreak()
        {
            try
            {
                if (_runner != null && Flag(_runner, "_eating"))
                    Begin("GulpKill");
            }
            catch (Exception ex)
            {
                HandleWithCareHaptics.LogOnce(ex);
            }
        }

        // ---- Moments

        // Stamps, heel thuds, warnings and the crush all shake the view here.
        private static void AfterJolt(object __instance, float __0, bool __1)
        {
            try
            {
                FollowScenes(__instance);
                HandleWithCareEffects.OnMoment(__1 ? "Stamp" : "Jolt", __0 / FullJolt, 0f);
                if (_scene == "CrushWarn" && __0 > ShieldPopJolt)
                    End();
            }
            catch (Exception ex)
            {
                HandleWithCareHaptics.LogOnce(ex);
            }
        }

        // The sound of a landing, of wriggling while stuck, and of her pressing (1.5, 2.5, 3.5).
        private static void AfterBloop(object __instance, float __0)
        {
            try
            {
                FollowScenes(__instance);
                if (Flag(__instance, "_bCrush"))
                    HandleWithCareEffects.OnMoment("Press", (__0 - 0.5f) / 3f, 0f);
                else if (Flag(__instance, "_bStuckOn"))
                    HandleWithCareEffects.OnMoment("Wriggle", __0 / 2f, 0f);
            }
            catch (Exception ex)
            {
                HandleWithCareHaptics.LogOnce(ex);
            }
        }

        // In the dark only the sounds tell what happens.
        private static void AfterSound(object __instance, float __1)
        {
            try
            {
                if (Flag(__instance, "_eating") && Number(__instance, "_blackout") >= 1f)
                    HandleWithCareEffects.OnMoment("Bite",
                        _scene == "GulpKill" || __1 >= FinalBiteVolume ? 1f : 0.6f, 0f);
            }
            catch (Exception ex)
            {
                HandleWithCareHaptics.LogOnce(ex);
            }
        }

        // The rustling of her hand: one per stroke, in time with her fingers.
        private static void AfterRustle(object __instance, float __0)
        {
            try
            {
                HandleWithCareEffects.OnMoment("Stroke", __0 * (1f - 0.5f * Number(__instance, "_sleepK")), 0f);
            }
            catch (Exception ex)
            {
                HandleWithCareHaptics.LogOnce(ex);
            }
        }

        // Runs only while the heartbeat can be heard. The flag flips on every "lub" and "dub".
        private static void AfterHeart(object __instance, float __1)
        {
            try
            {
                bool dubNext = Flag(__instance, "_hbDubNext");
                bool beat = Time.frameCount - _lastHeartFrame <= 1 && dubNext != _lastDubNext;
                _lastHeartFrame = Time.frameCount;
                _lastDubNext = dubNext;
                if (beat)
                    HandleWithCareEffects.OnMoment(dubNext ? "HeartLub" : "HeartDub", __1, 0f);
            }
            catch (Exception ex)
            {
                HandleWithCareHaptics.LogOnce(ex);
            }
        }

        // The mod moves the player along its own arc: falling that turns into rising is a
        // bounce, falling that ends the arc is the final landing.
        private static void AfterBounceArc(object __instance)
        {
            try
            {
                bool active = Flag(__instance, "_bArc");
                float speed = active && Fields.TryGetValue("_bVel", out FieldInfo velocity)
                    ? ((Vector3)velocity.GetValue(__instance)).y : 0f;
                float previous = _lastVerticalSpeed;
                _lastVerticalSpeed = speed;
                if (previous < 0f && speed >= 0f)
                    HandleWithCareEffects.OnMoment(active ? "Bounce" : "BounceLand",
                        -previous / (Mathf.Max(0.001f, Number(__instance, "_bH")) * TopBounceSpeedInPlayerHeights), 0f);
            }
            catch (Exception ex)
            {
                HandleWithCareHaptics.LogOnce(ex);
            }
        }
    }
}
