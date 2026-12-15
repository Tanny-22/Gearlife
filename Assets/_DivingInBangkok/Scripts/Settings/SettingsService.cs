using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

namespace DivingInBangkok
{
    public static class SettingsService
    {
        [Serializable]
        public sealed class Data
        {
            [Serializable]
            public sealed class Binding
            {
                public string action;
                public string path;
            }

            public float master = 1f;
            public float vehicle = .72f;
            public float environment = .55f;
            public float ui = .75f;
            public float music = .65f;
            public bool musicMuted;
            public bool hudHidden;
            public bool turnInstructions = true;
            public bool drivingHints = true;
            public int width, height;
            public int windowMode = -1;
            public bool vSync;
            public int fps = -1;
            public int quality = -1;
            public int pcPreset = 1;
            public float renderScale = -1f;
            public float shadowDistance = -1f;
            public int textureLimit;
            public bool ambientOcclusion = true;
            public float mouse = 1f;
            public float steering = 1f;
            public float smoothing = 1f;
            public List<Binding> bindings = new List<Binding>();
        }

        private const string PrefKey = "DivingInBangkok.Settings.v1";
        private static Data data;
        public static event Action BindingsChanged;
        public static Data Current => data ??= Load();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            data = null;
            BindingsChanged = null;
        }

        private static Data Load()
        {
            string json = PlayerPrefs.GetString(PrefKey, "");
            if (string.IsNullOrEmpty(json)) return new Data();
            try
            {
                var saved = new Data();
                JsonUtility.FromJsonOverwrite(json, saved);
                if (saved != null && saved.bindings != null) return saved;
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("Saved taxi settings were unreadable; using defaults.");
            }
            return new Data();
        }

        public static void Save(bool flush = false)
        {
            PlayerPrefs.SetString(PrefKey, JsonUtility.ToJson(Current));
            if (flush) PlayerPrefs.Save();
        }

        public static Data CopyCurrent() => JsonUtility.FromJson<Data>(JsonUtility.ToJson(Current));

        public static void Commit(Data pending)
        {
            data = pending;
            Save(true);
            BindingsChanged?.Invoke();
        }

        public static void RestoreDefaults()
        {
            data = new Data();
            Save(true);
            BindingsChanged?.Invoke();
        }

        public static string EffectivePath(InputAction action, Data options = null)
        {
            options ??= Current;
            foreach (var binding in options.bindings)
                if (binding != null && binding.action == action.name && !string.IsNullOrEmpty(binding.path))
                    return binding.path;
            string defaultPath = action.bindings[0].path;
            if (action.name == "Toggle HUD" && HasSavedBinding(options, defaultPath))
            {
                var fallbackPaths = new[] { "<Keyboard>/f10", "<Keyboard>/f11", "<Keyboard>/f12", "<Keyboard>/home", "<Keyboard>/end" };
                foreach (string path in fallbackPaths)
                    if (!HasSavedBinding(options, path)) return path;
            }
            if (action.name == "ToggleDriverInfo" && HasSavedBinding(options, defaultPath))
            {
                foreach (string key in new[] { "f9", "f8", "f7", "f6", "f5", "f4", "f3", "f2", "f1",
                    "insert", "delete", "pageUp", "pageDown", "backquote", "minus", "equals", "comma", "period",
                    "slash", "apostrophe", "semicolon", "leftBracket", "rightBracket", "backslash", "backspace" })
                {
                    string path = "<Keyboard>/" + key;
                    if (!HasSavedBinding(options, path)) return path;
                }
            }
            if (action.name == "Toggle GPS / Music" && HasSavedBinding(options, defaultPath))
                foreach (string path in new[] { "<Keyboard>/c", "<Keyboard>/l", "<Keyboard>/n", "<Keyboard>/o" })
                    if (!HasSavedBinding(options, path)) return path;
            return defaultPath;
        }


        private static bool HasSavedBinding(Data options, string path) =>
            options.bindings.Exists(binding => binding != null &&
                string.Equals(path, binding.path, StringComparison.OrdinalIgnoreCase));

        public static string KeyLabel(InputAction action, Data options = null) =>
            InputControlPath.ToHumanReadableString(EffectivePath(action, options),
                InputControlPath.HumanReadableStringOptions.OmitDevice);

        public static void ApplyBinding(InputAction action)
        {
            string path = EffectivePath(action);
            if (path == action.bindings[0].path)
                action.RemoveBindingOverride(0);
            else
                action.ApplyBindingOverride(0, path);
        }

        public static bool TryRebind(Data options, SettingsConfig config, string actionName, string path, out string message)
        {
            InputAction target = config.FindAction(actionName);
            if (target == null || string.IsNullOrEmpty(path) ||
                !path.StartsWith("<Keyboard>/", StringComparison.OrdinalIgnoreCase))
            {
                message = "Choose a keyboard key.";
                return false;
            }

            if (string.Equals(path, "<Keyboard>/enter", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(path, "<Keyboard>/numpadEnter", StringComparison.OrdinalIgnoreCase))
            {
                message = "Enter is reserved for menu navigation.";
                return false;
            }

            foreach (InputAction action in config.Actions())
            {
                if (action.name != actionName &&
                    string.Equals(path, EffectivePath(action, options), StringComparison.OrdinalIgnoreCase))
                {
                    message = $"{KeyLabel(action, options)} is already assigned to {action.name}.";
                    return false;
                }
            }

            options.bindings.RemoveAll(binding => binding != null && binding.action == actionName);
            if (!string.Equals(path, target.bindings[0].path, StringComparison.OrdinalIgnoreCase))
                options.bindings.Add(new Data.Binding { action = actionName, path = path });

            message = $"{actionName} set to {KeyLabel(target, options)}.";
            return true;
        }

        public static void ApplyMixer(AudioMixer mixer, Data options = null)
        {
            if (!mixer) return;
            options ??= Current;
            mixer.SetFloat("MasterVolume", ToDecibels(options.master));
            mixer.SetFloat("VehicleVolume", ToDecibels(options.vehicle));
            mixer.SetFloat("EnvironmentVolume", ToDecibels(options.environment));
            mixer.SetFloat("UiVolume", ToDecibels(options.ui));
            mixer.SetFloat("MusicVolume", ToDecibels(options.musicMuted ? 0f : options.music));
        }

        private static float ToDecibels(float volume) =>
            volume <= 0f ? -80f : 20f * Mathf.Log10(Mathf.Clamp01(volume));
    }
}
