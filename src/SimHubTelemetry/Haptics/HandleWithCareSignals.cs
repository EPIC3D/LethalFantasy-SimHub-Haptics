using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SimHubTelemetry
{
    // Reads the public HapticSignals class of the Handle With Care mod: values that it
    // writes every frame, and an event for single moments. The names are a contract
    // between the two mods and only basic types are used, so no reference is needed.
    internal static class HandleWithCareSignals
    {
        private const string TypeName = "LFPoke.HapticSignals";
        private const int KnownApiVersion = 1;

        private static FieldInfo _handOnYou, _inLap, _hug, _pressLeft, _pressRight, _growl, _carried;
        private static bool _isCarried;

        // False when this version of the mod has no such class.
        internal static bool TryBind(Assembly mod)
        {
            if (!Connect(mod))
                return false;
            FrameEnd.Create();
            return true;
        }

        internal static bool Connect(Assembly mod)
        {
            Type type = mod.GetType(TypeName);
            if (type == null)
                return false;

            var missing = new List<string>();
            FieldInfo Value(string name)
            {
                FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.Static);
                if (field != null && field.FieldType == typeof(float))
                    return field;
                missing.Add(name);
                return null;
            }

            _handOnYou = Value("HandOnYou");
            _inLap = Value("InLap");
            _hug = Value("Hug");
            _pressLeft = Value("PressLeft");
            _pressRight = Value("PressRight");
            _growl = Value("Growl");
            _carried = Value("Carried");

            EventInfo fired = type.GetEvent("Fired", BindingFlags.Public | BindingFlags.Static);
            if (fired != null && fired.EventHandlerType == typeof(Action<string, float, float>))
                fired.AddEventHandler(null, new Action<string, float, float>(OnFired));
            else
                missing.Add("Fired");

            object api = type.GetField("ApiVersion", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            Plugin.Log?.LogInfo("Handle With Care signals connected (API version " + (api ?? "unknown") + ").");
            if (!(api is int version) || version != KnownApiVersion)
                Plugin.Log?.LogWarning("Handle With Care signals: made for API version " + KnownApiVersion +
                    ", some effects may feel wrong.");
            if (missing.Count > 0)
                Plugin.Log?.LogWarning("Handle With Care signals: not found (their effects stay off): " +
                    string.Join(", ", missing.ToArray()) + ".");
            return true;
        }

        internal static void Reset()
        {
            _isCarried = false;
            HandleWithCareCarry.Reset();
        }

        private static float Read(FieldInfo field) => field != null ? (float)field.GetValue(null) : 0f;

        // The mod catches what a listener throws, but it would only say so once.
        private static void OnFired(string name, float strength, float side)
        {
            try
            {
                HandleWithCareEffects.OnMoment(name, strength, side);
            }
            catch (Exception ex)
            {
                HandleWithCareHaptics.LogOnce(ex);
            }
        }

        internal static void OnFrameEnd(float dt)
        {
            try
            {
                var now = new HandleWithCareValues
                {
                    HandOnYou = Read(_handOnYou),
                    InLap = Read(_inLap),
                    Hug = Read(_hug),
                    PressLeft = Read(_pressLeft),
                    PressRight = Read(_pressRight),
                    Growl = Read(_growl),
                    Carried = Read(_carried)
                };
                HandleWithCareEffects.Update(now, dt);
                UpdateCarried(now.Carried > 0.5f, dt);
            }
            catch (Exception ex)
            {
                HandleWithCareHaptics.LogOnce(ex);
            }
        }

        private static void UpdateCarried(bool carried, float dt)
        {
            if (carried != _isCarried)
            {
                _isCarried = carried;
                if (carried)
                    HandleWithCareCarry.Begin();
                else
                    HandleWithCareCarry.End();
            }
            if (carried)
                HandleWithCareCarry.Update(dt);
        }

        // Runs after everything has moved: by then the mod has written this frame's values
        // and has put the player where she carries them. The game destroys the BepInEx
        // manager object, so this needs a hidden object of its own.
        private sealed class FrameEnd : MonoBehaviour
        {
            internal static void Create()
            {
                var holder = new GameObject("SimHubTelemetry.HandleWithCare")
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                DontDestroyOnLoad(holder);
                holder.AddComponent<FrameEnd>();
            }

            private IEnumerator Start()
            {
                var endOfFrame = new WaitForEndOfFrame();
                while (true)
                {
                    yield return endOfFrame;
                    OnFrameEnd(Time.deltaTime);
                }
            }
        }
    }
}
