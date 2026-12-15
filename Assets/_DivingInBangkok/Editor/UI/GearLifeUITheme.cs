using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace DivingInBangkok.EditorTools
{
    /// <summary>
    /// Gear Life UI restyle. Restyles existing uGUI in place (keeps every object/reference scripts use),
    /// adds localization labels, hover scaling, gloss and title tabs. Safe to re-run: it checks for its own additions.
    /// </summary>
    public static class GearLifeUITheme
    {
        public const string Dir = "Assets/_DivingInBangkok/UI/GearLife/";
        public const string FontDir = "Assets/_DivingInBangkok/Fonts/";
        public static readonly Color Yellow = Hex("F2AE24"), Teal = Hex("2E8374"), Orange = Hex("F06A40"), Ink = Hex("2A2622"),
            InkSoft = Hex("5B524A"), Cream = Hex("FFF6E5"), Paper = Color.white, Sand = Hex("F1E2C6"), Glass = Hex("1B1916"), HudButton = Hex("3A3430"), Disabled = Hex("BDB3A3");

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        static Sprite S(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(Dir + n + ".png");
        public static Font Lilita => AssetDatabase.LoadAssetAtPath<Font>(FontDir + "LilitaOne-Regular.ttf");
        public static Font KanitRegular => AssetDatabase.LoadAssetAtPath<Font>(FontDir + "Kanit-Regular.ttf");
        public static Font KanitBold => AssetDatabase.LoadAssetAtPath<Font>(FontDir + "Kanit-Bold.ttf");
        static TMP_FontAsset tmpLilita, tmpKanit;

        static readonly HashSet<string> BuiltinSprites = new HashSet<string> { "UISprite", "Background", "InputFieldBackground", "Knob", "UIMask", "DropdownArrow" };
        static readonly string[] HudCanvases = { "Cockpit Canvas", "Delivery Prompt Canvas", "Incident Canvas" };
        static readonly string[] HudObjects = { "Service Prompt", "Repair Prompt", "Pause Button", "Instrument Zoom Button" };
        static readonly string[] DangerWords = { "QUIT", "CANCEL", "DECLINE", "DENY", "DISCONNECT", "REVOKE", "MUTE", "DISCARD", "ออกจากเกม" };
        static readonly string[] PrimaryWords = { "RESUME", "PLAY", "APPLY", "CONFIRM", "ACCEPT", "START", "REPAIR", "REQUEST", "SELECT", "AUTHORIZE", "APPROVE", "BEGIN", "NEW GAME", "CONTINUE" };
        static readonly string[] GhostWords = { "BACK", "RESET", "MAIN MENU", "RESTORE", "RESTART", "SKIP", "RETURN", "COPY", "LOAD", "OWNER", "REGENERATE", "PREVIEW" };

        public static int Changed;

        // ---------------- Fonts ----------------
        public static void EnsureTmpFonts()
        {
            tmpKanit = EnsureTmp(KanitBold, Dir + "GearLife Kanit Bold SDF.asset", null);
            tmpLilita = EnsureTmp(Lilita, Dir + "GearLife Lilita SDF.asset", tmpKanit);
        }

        static TMP_FontAsset EnsureTmp(Font font, string path, TMP_FontAsset fallback)
        {
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (!fa)
            {
                fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                fa.name = System.IO.Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(fa, path);
                fa.atlasTextures[0].name = fa.name + " Atlas";
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                fa.material.name = fa.name + " Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
            }
            if (fallback && (fa.fallbackFontAssetTable == null || !fa.fallbackFontAssetTable.Contains(fallback)))
                fa.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }

        // ---------------- Whole-scene pass ----------------
        public static string ThemeScene(Scene scene)
        {
            EnsureTmpFonts();
            Changed = 0;
            var log = new List<string>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                {
                    if (canvas.transform.parent && canvas.transform.parent.GetComponentInParent<Canvas>(true)) continue; // root canvases only
                    if (canvas.renderMode == RenderMode.WorldSpace)
                    {
                        if (canvas.name == "Instrument Cluster") ThemeCluster(canvas);
                        else if (canvas.name == "Screen Canvas") ThemeCarScreen(canvas);
                        else if (canvas.name == "Mirror Surface" || canvas.GetComponentsInChildren<Text>(true).Length == 0) continue;
                        else LocalizeOnly(canvas.transform);
                        log.Add("world:" + canvas.name);
                        continue;
                    }
                    ThemeCanvas(canvas);
                    log.Add(canvas.name);
                }
            return string.Join(", ", log) + " | changed=" + Changed;
        }

        static bool IsHud(Transform t)
        {
            for (var p = t; p; p = p.parent)
            {
                if (HudObjects.Contains(p.name)) return true;
                var c = p.GetComponent<Canvas>();
                if (c && HudCanvases.Contains(c.name)) return true;
            }
            return false;
        }

        static void ThemeCanvas(Canvas canvas)
        {
            var root = canvas.transform;
            var canvasRect = (RectTransform)root;
            // 1) Selectables
            foreach (var sel in root.GetComponentsInChildren<Selectable>(true))
            {
                if (sel is Button b) ThemeButton(b, IsHud(b.transform));
                else if (sel is Toggle t) ThemeToggle(t);
                else if (sel is Slider s) ThemeSlider(s);
                else if (sel is Scrollbar sb) ThemeScrollbar(sb);
                else if (sel is Dropdown || sel is TMP_Dropdown) ThemeField(sel.targetGraphic as Image);
                else if (sel is InputField || sel is TMP_InputField) ThemeField(sel.targetGraphic as Image);
            }
            // 2) Plain images (panels / overlays / rules)
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (img.GetComponent<Selectable>()) continue;
                if (img.name == "Gloss" || img.name == "Title Tab" || img.GetComponent<Mask>() || img.GetComponent<RectMask2D>()) continue;
                if (img.color.a < .05f) continue;
                if (img.sprite && !BuiltinSprites.Contains(img.sprite.name) && !img.sprite.name.StartsWith("ui_")) continue; // icons, QR, art
                if (img.GetComponentInParent<Selectable>(true)) { if (img.name.Contains("Marker")) Set(img, null, Yellow); continue; }
                var r = ((RectTransform)img.transform).rect;
                bool hud = IsHud(img.transform);
                if (r.width <= 4 || r.height <= 4) { Set(img, null, new Color(Ink.r, Ink.g, Ink.b, .25f)); continue; }
                if (IsOverlay((RectTransform)img.transform, canvasRect)) { Set(img, null, new Color(Ink.r, Ink.g, Ink.b, hud ? .35f : .55f)); continue; }
                if (img.name.Contains("Marker")) { Set(img, null, Yellow); continue; }
                if (hud) { Set(img, S("ui_soft"), new Color(Glass.r, Glass.g, Glass.b, .82f)); continue; }
                if (r.width >= 160 && r.height >= 90) { Set(img, S("ui_panel"), Cream); AddShadow(img.gameObject, 6); }
                else Set(img, S("ui_field"), Paper);
            }
            // 3) Text
            foreach (var t in root.GetComponentsInChildren<Text>(true)) ThemeText(t);
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) ThemeTmp(t);
            // 4) Titles get a floating tab
            foreach (var g in root.GetComponentsInChildren<Graphic>(true).Where(IsTitle).ToList()) AddTitleTab(g);
            // 5) Options panels get a language switch
            foreach (var oc in root.GetComponentsInChildren<Transform>(true).Where(x => x.name == "Options Content").ToList()) AddLanguageSwitch((RectTransform)oc, new Vector2(-28f, -20f), true);
        }

        static bool IsOverlay(RectTransform rt, RectTransform canvas)
        {
            var r = rt.rect; var c = canvas.rect;
            return r.width >= c.width * .9f && r.height >= c.height * .9f;
        }

        static bool IsTitle(Graphic g)
        {
            string text = g is Text t ? t.text : g is TMP_Text tm ? tm.text : null;
            if (text == null || g.GetComponentInParent<Selectable>(true)) return false;
            string n = g.name.ToLowerInvariant();
            return (n.Contains("title") && !n.Contains("subtitle") && (g is Text tt ? tt.fontSize >= 20 : ((TMP_Text)g).fontSize >= 20))
                   || text == "PAUSED" || text == "OPTIONS";
        }

        // ---------------- Elements ----------------
        static string LabelOf(Selectable s)
        {
            var t = s.GetComponentInChildren<Text>(true); if (t) return t.text;
            var tm = s.GetComponentInChildren<TMP_Text>(true); return tm ? tm.text : s.name;
        }

        static void ThemeButton(Button b, bool hud)
        {
            var img = b.targetGraphic as Image ?? b.GetComponent<Image>();
            if (!img) return;
            if (img.sprite && !BuiltinSprites.Contains(img.sprite.name) && !img.sprite.name.StartsWith("ui_") && img.sprite.name != "sign_arrow") return; // icon buttons
            if (img.sprite && img.sprite.name == "sign_arrow") return; // main menu signs are styled by the menu builder
            string label = (LabelOf(b) + " " + b.name).ToUpperInvariant();
            bool tab = b.transform.parent && b.transform.parent.name == "Category Navigation";
            Color fill = hud ? HudButton
                : tab ? Teal
                : DangerWords.Any(label.Contains) ? Orange
                : GhostWords.Any(label.Contains) ? Paper
                : PrimaryWords.Any(label.Contains) ? Yellow
                : Teal;
            var rt = (RectTransform)b.transform;
            Set(img, rt.rect.height < 44 ? S("ui_pill") : S("ui_button"), fill);
            img.pixelsPerUnitMultiplier = rt.rect.height < 44 ? 2.2f : 2f;
            var cb = b.colors;
            cb.normalColor = Color.white; cb.highlightedColor = new Color(.88f, .88f, .88f); cb.pressedColor = new Color(.76f, .76f, .76f);
            cb.selectedColor = new Color(.92f, .92f, .92f); cb.disabledColor = new Color(.85f, .85f, .85f, .55f); cb.fadeDuration = .08f; cb.colorMultiplier = 1f;
            b.colors = cb; b.transition = Selectable.Transition.ColorTint;
            if (!b.GetComponent<UIHoverScale>()) b.gameObject.AddComponent<UIHoverScale>();
            AddShadow(b.gameObject, hud ? 3 : 4);
            if (!hud && fill != Paper && rt.rect.height >= 30 && rt.rect.width >= 70) AddGloss(rt);
            Changed++;
        }

        static void ThemeToggle(Toggle t)
        {
            if (t.targetGraphic is Image bg) Set(bg, S("ui_field"), Paper);
            if (t.graphic is Image check) check.color = Teal;
            Changed++;
        }

        static void ThemeSlider(Slider s)
        {
            var bg = s.transform.Find("Background")?.GetComponent<Image>(); if (bg) Set(bg, S("ui_soft"), Sand);
            if (s.fillRect && s.fillRect.GetComponent<Image>() is Image f) Set(f, S("ui_soft"), Teal);
            if (s.handleRect && s.handleRect.GetComponent<Image>() is Image h) { Set(h, S("ui_pill"), Yellow); AddShadow(h.gameObject, 2); }
            if (!s.GetComponent<UIHoverScale>()) { } // sliders: no scale
            Changed++;
        }

        static void ThemeScrollbar(Scrollbar s)
        {
            if (s.GetComponent<Image>() is Image bg) Set(bg, S("ui_soft"), new Color(Sand.r, Sand.g, Sand.b, .8f));
            if (s.handleRect && s.handleRect.GetComponent<Image>() is Image h) Set(h, S("ui_soft"), Teal);
        }

        static void ThemeField(Image img) { if (img) { Set(img, S("ui_field"), Paper); Changed++; } }

        static void Set(Image img, Sprite sprite, Color color)
        {
            Undo.RecordObject(img, "Gear Life theme");
            if (sprite) { img.sprite = sprite; img.type = Image.Type.Sliced; if (img.pixelsPerUnitMultiplier < 1.5f) img.pixelsPerUnitMultiplier = 2f; }
            else if (img.sprite && BuiltinSprites.Contains(img.sprite.name)) img.sprite = null;
            img.color = color;
            EditorUtility.SetDirty(img);
        }

        static void AddShadow(GameObject go, float distance)
        {
            if (go.GetComponent<Shadow>()) return;
            var sh = Undo.AddComponent<Shadow>(go);
            sh.effectColor = new Color(.16f, .15f, .13f, .45f);
            sh.effectDistance = new Vector2(0f, -distance);
        }

        static void AddGloss(RectTransform parent)
        {
            if (parent.Find("Gloss")) return;
            var go = new GameObject("Gloss", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            Undo.RegisterCreatedObjectUndo(go, "gloss");
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            float h = Mathf.Clamp(parent.rect.height * .3f, 8f, 16f);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(h * 1.55f, h); rt.anchoredPosition = new Vector2(-h * .55f, -h * .35f);
            var img = go.GetComponent<Image>(); img.sprite = S("ui_gloss"); img.raycastTarget = false; img.color = new Color(1, 1, 1, .8f);
        }

        // ---------------- Text ----------------
        static bool InInput(Component c) => c.GetComponentInParent<InputField>(true) || c.GetComponentInParent<TMP_InputField>(true);

        static Color BackgroundColor(Transform t, out bool found)
        {
            for (var p = t.parent; p; p = p.parent)
            {
                var img = p.GetComponent<Image>();
                if (img && img.color.a > .5f && img.enabled) { found = true; return img.color; }
                if (p.GetComponent<Canvas>() && !p.parent) break;
            }
            found = false; return Ink;
        }

        static void ThemeText(Text t)
        {
            Undo.RecordObject(t, "Gear Life text");
            bool heading = t.fontStyle == FontStyle.Bold || t.fontStyle == FontStyle.BoldAndItalic || t.fontSize >= 22 || t.GetComponentInParent<Selectable>(true) && !InInput(t);
            t.font = heading ? Lilita : KanitRegular;
            if (heading && t.fontStyle != FontStyle.Normal) t.fontStyle = FontStyle.Normal;
            ColorFor(t);
            if (!InInput(t) && !t.GetComponent<LocalizedLabel>()) t.gameObject.AddComponent<LocalizedLabel>();
            EditorUtility.SetDirty(t); Changed++;
        }

        static void ThemeTmp(TMP_Text t)
        {
            Undo.RecordObject(t, "Gear Life text");
            bool heading = (t.fontStyle & FontStyles.Bold) != 0 || t.fontSize >= 24 || t.GetComponentInParent<Selectable>(true) && !InInput(t);
            t.font = heading ? tmpLilita : tmpKanit;
            if (heading) t.fontStyle &= ~FontStyles.Bold;
            if (t.textWrappingMode == TextWrappingModes.NoWrap && (t.overflowMode == TextOverflowModes.Ellipsis || t.overflowMode == TextOverflowModes.Truncate)) t.overflowMode = TextOverflowModes.Overflow;
            ColorFor(t);
            if (!InInput(t) && !t.GetComponent<LocalizedLabel>()) t.gameObject.AddComponent<LocalizedLabel>();
            EditorUtility.SetDirty(t); Changed++;
        }

        static void ColorFor(Graphic g)
        {
            Color.RGBToHSV(g.color, out _, out float sat, out float val);
            var bg = BackgroundColor(g.transform, out bool found);
            if (sat > .45f && val > .4f && found && Lum(bg) > .55f) { g.color = Darken(g.color); return; } // keep accents, readable on cream
            if (sat > .45f && val > .4f) return;
            float a = g.color.a;
            var c = found && Lum(bg) > .55f ? Ink : Cream;
            if (g.name.Contains("Placeholder")) c = InkSoft;
            c.a = a; g.color = c;
            if (!found && !g.GetComponent<Shadow>()) { var sh = g.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .6f); sh.effectDistance = new Vector2(1.5f, -1.5f); }
        }

        static float Lum(Color c) => .299f * c.r + .587f * c.g + .114f * c.b;
        static Color Darken(Color c) => new Color(c.r * .7f, c.g * .7f, c.b * .7f, c.a);

        static void LocalizeOnly(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Text>(true)) { t.font = Lilita; if (!t.GetComponent<LocalizedLabel>()) t.gameObject.AddComponent<LocalizedLabel>(); EditorUtility.SetDirty(t); }
        }

        // ---------------- Title tab ----------------
        static void AddTitleTab(Graphic label)
        {
            var parent = label.transform.parent;
            if (!parent || parent.Find("Title Tab") ) return;
            var go = new GameObject("Title Tab", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(TitleTabFollower));
            Undo.RegisterCreatedObjectUndo(go, "title tab");
            go.transform.SetParent(parent, false);
            go.transform.SetSiblingIndex(label.transform.GetSiblingIndex());
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            var img = go.GetComponent<Image>(); img.sprite = S("ui_button"); img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 2f; img.color = Teal; img.raycastTarget = false;
            AddShadow(go, 4); AddGloss((RectTransform)go.transform);
            go.GetComponent<TitleTabFollower>().Configure((RectTransform)label.transform, new Vector2(30f, 8f));
            label.color = Cream;
            if (label is Text tx) { tx.alignment = TextAnchor.MiddleCenter; tx.font = Lilita; }
            if (label is TMP_Text tm) { tm.alignment = TextAlignmentOptions.Center; tm.font = tmpLilita; }
            Changed++;
        }

        // ---------------- Language switch ----------------
        public static RectTransform AddLanguageSwitch(RectTransform parent, Vector2 topRightOffset, bool topRight)
        {
            var existing = parent.Find("Language Switch"); if (existing) return (RectTransform)existing;
            var go = new GameObject("Language Switch", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement), typeof(LanguageSwitch));
            Undo.RegisterCreatedObjectUndo(go, "language switch");
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            if (topRight) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 1); }
            else { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 0); }
            rt.anchoredPosition = topRightOffset; rt.sizeDelta = new Vector2(150, 42);
            var bg = go.GetComponent<Image>(); bg.sprite = S("ui_pill"); bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 2.2f; bg.color = Paper;
            AddShadow(go, 3);
            var hl = go.GetComponent<HorizontalLayoutGroup>(); hl.padding = new RectOffset(5, 5, 5, 5); hl.spacing = 4; hl.childControlWidth = hl.childControlHeight = true; hl.childForceExpandWidth = hl.childForceExpandHeight = true;
            Button Make(string n, string text)
            {
                var b = new GameObject(n, typeof(RectTransform), typeof(Image), typeof(Button));
                b.transform.SetParent(rt, false);
                var im = b.GetComponent<Image>(); im.sprite = S("ui_soft"); im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 3f; im.color = Teal;
                var btn = b.GetComponent<Button>(); btn.targetGraphic = im; var cb = btn.colors; cb.highlightedColor = new Color(.9f, .9f, .9f); btn.colors = cb;
                var tg = new GameObject("Label", typeof(RectTransform), typeof(Text)); tg.transform.SetParent(b.transform, false);
                var trt = (RectTransform)tg.transform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
                var t = tg.GetComponent<Text>(); t.text = text; t.font = Lilita; t.fontSize = 18; t.alignment = TextAnchor.MiddleCenter; t.color = Cream; t.raycastTarget = false;
                return btn;
            }
            var th = Make("ไทย", "ไทย"); var en = Make("EN", "EN");
            go.GetComponent<LanguageSwitch>().Configure(th, en);
            EditorUtility.SetDirty(go.GetComponent<LanguageSwitch>());
            return rt;
        }

        // ---------------- Car screens ----------------
        static void ThemeCluster(Canvas c)
        {
            foreach (var img in c.GetComponentsInChildren<Image>(true))
            {
                if (img.name == "Black Housing") { img.color = Ink; continue; }
                if (img.name.Contains("Needle")) { img.color = Orange; continue; }
                if (img.name.EndsWith(" Dial")) { img.color = Yellow; continue; }
            }
            foreach (var t in c.GetComponentsInChildren<Text>(true))
            {
                t.font = Lilita; if (t.fontStyle != FontStyle.Normal) t.fontStyle = FontStyle.Normal;
                if (t.transform.parent && t.transform.parent.name.EndsWith("Indicator")) continue;
                t.color = t.name == "Gear and Ignition" ? Yellow : Cream;
                if (!t.GetComponent<LocalizedLabel>()) t.gameObject.AddComponent<LocalizedLabel>();
                EditorUtility.SetDirty(t);
            }
        }

        static void ThemeCarScreen(Canvas c)
        {
            foreach (var img in c.GetComponentsInChildren<Image>(true))
            {
                if (img.sprite && !BuiltinSprites.Contains(img.sprite.name)) continue;
                if (img.GetComponent<Button>()) { Set(img, S("ui_pill"), Yellow); continue; }
                var r = ((RectTransform)img.transform).rect;
                if (r.width > 200 && r.height > 100 && img.color.a > .5f) img.color = Hex("1E2A2A");
            }
            foreach (var t in c.GetComponentsInChildren<Text>(true))
            {
                t.font = Lilita; if (t.fontStyle != FontStyle.Normal) t.fontStyle = FontStyle.Normal;
                t.color = t.GetComponentInParent<Button>() ? Ink : (t.name.Contains("Label") || t.text == "NAVIGATION" ? Yellow : Cream);
                if (!t.GetComponent<LocalizedLabel>()) t.gameObject.AddComponent<LocalizedLabel>();
                EditorUtility.SetDirty(t);
            }
            var mapType = System.Type.GetType("DivingInBangkok.GpsMapGraphic, Assembly-CSharp");
            foreach (var m in c.GetComponentsInChildren(mapType, true))
            {
                var so = new SerializedObject(m);
                so.FindProperty("roadColor").colorValue = Hex("3B4B4A"); so.FindProperty("routeColor").colorValue = Yellow;
                so.FindProperty("carColor").colorValue = Hex("6EC6F0"); so.FindProperty("destinationColor").colorValue = Orange;
                so.ApplyModifiedProperties();
            }
        }
    }
}
