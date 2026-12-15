using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>
    /// Gear Life language service. English is the source language used in scenes and scripts;
    /// Thai is looked up from <see cref="GearLifeStrings"/>. Unknown strings stay as written.
    /// </summary>
    public static class Loc
    {
        public enum Language { Thai = 0, English = 1 }

        private const string PrefKey = "gearlife.language";
        private static Dictionary<string, string> thai;
        private static List<(Regex pattern, Func<Match, string> build)> patterns;
        private static readonly Regex BracketSuffix = new Regex(@"^(.*?)(\s*)\[([^\]]+)\]$", RegexOptions.Compiled);
        private static bool loaded;
        private static Language current;

        public static event Action Changed;

        public static Language Current
        {
            get { EnsureLoaded(); return current; }
        }

        public static bool IsThai => Current == Language.Thai;

        public static void Set(Language language)
        {
            EnsureLoaded();
            if (current == language) return;
            current = language;
            PlayerPrefs.SetInt(PrefKey, (int)language);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static string T(string source)
        {
            if (string.IsNullOrEmpty(source)) return source;
            EnsureLoaded();
            if (current == Language.English) return source;
            return TranslateThai(source);
        }

        private static string TranslateThai(string source)
        {
            if (thai.TryGetValue(source, out string hit)) return hit;
            string trimmed = source.Trim();
            if (trimmed.Length != source.Length && thai.TryGetValue(trimmed, out hit)) return hit;

            foreach (var (pattern, build) in patterns)
            {
                Match m = pattern.Match(source);
                if (m.Success) return build(m);
            }

            // "LABEL [KEY]" -> translated label + same key
            Match b = BracketSuffix.Match(source);
            if (b.Success && b.Groups[1].Value.Length > 0 && thai.TryGetValue(b.Groups[1].Value.Trim(), out hit))
                return hit + " [" + b.Groups[3].Value + "]";

            // Multi-line text: translate line by line when every line is known.
            if (source.IndexOf('\n') >= 0)
            {
                string[] lines = source.Split('\n');
                bool any = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    string t = TranslateThai(lines[i]);
                    if (!ReferenceEquals(t, lines[i]) && t != lines[i]) { lines[i] = t; any = true; }
                }
                if (any) return string.Join("\n", lines);
            }
            return source;
        }

        private static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            thai = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in GearLifeStrings.Thai)
                if (!thai.ContainsKey(pair.Key)) thai.Add(pair.Key, pair.Value);
            patterns = GearLifeStrings.ThaiPatterns();
            current = (Language)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, (int)Language.Thai), 0, 1);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loaded = false;
            Changed = null;
        }
    }
}
