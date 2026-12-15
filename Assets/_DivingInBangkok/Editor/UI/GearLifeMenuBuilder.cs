using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using T = DivingInBangkok.EditorTools.GearLifeUITheme;

namespace DivingInBangkok.EditorTools
{
    /// <summary>Builds the Gear Life main menu (signpost + logo + 3D city backdrop) and the in-game objective HUD.</summary>
    public static class GearLifeMenuBuilder
    {
        static Sprite S(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(T.Dir + n + ".png");

        static RectTransform Rect(string name, Transform parent, params System.Type[] extra)
        {
            var go = new GameObject(name, new[] { typeof(RectTransform) }.Concat(extra).ToArray());
            Undo.RegisterCreatedObjectUndo(go, name);
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            return rt;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot ?? anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        static Image Img(RectTransform rt, Sprite sprite, Color color, float ppu = 2f)
        {
            var img = rt.GetComponent<Image>() ?? rt.gameObject.AddComponent<Image>();
            img.sprite = sprite; img.type = sprite ? Image.Type.Sliced : Image.Type.Simple; img.pixelsPerUnitMultiplier = ppu; img.color = color;
            return img;
        }

        static Text Label(RectTransform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, bool lilita = true)
        {
            var rt = Rect("Label", parent, typeof(Text));
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var t = rt.GetComponent<Text>(); t.text = text; t.font = lilita ? T.Lilita : T.KanitRegular; t.fontSize = size; t.color = color; t.alignment = anchor; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            rt.gameObject.AddComponent<LocalizedLabel>();
            return t;
        }

        static void Shadow(GameObject go, float d) { if (!go.GetComponent<Shadow>()) { var s = go.AddComponent<Shadow>(); s.effectColor = new Color(.16f, .15f, .13f, .45f); s.effectDistance = new Vector2(0, -d); } }

        // ================= MAIN MENU =================
        public static string BuildMainMenu(Scene menu)
        {
            var roots = menu.GetRootGameObjects();
            var canvas = roots.First(r => r.name == "Main Menu Canvas").transform;
            var panel = (RectTransform)canvas.Find("Main Panel");
            var settingsOuter = (RectTransform)canvas.Find("Settings Panel");

            // Main panel becomes a transparent full-screen layer
            foreach (var lg in panel.GetComponents<LayoutGroup>()) Object.DestroyImmediate(lg);
            panel.anchorMin = Vector2.zero; panel.anchorMax = Vector2.one; panel.offsetMin = panel.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            var title = panel.Find("Title"); if (title) title.gameObject.SetActive(false);
            var titleTab = panel.Find("Title Tab"); if (titleTab) titleTab.gameObject.SetActive(false);

            // Settings: full-screen dim behind the options window
            settingsOuter.anchorMin = Vector2.zero; settingsOuter.anchorMax = Vector2.one; settingsOuter.offsetMin = settingsOuter.offsetMax = Vector2.zero;
            var so = settingsOuter.GetComponent<Image>(); so.sprite = null; so.color = new Color(T.Ink.r, T.Ink.g, T.Ink.b, .55f);

            // Signpost
            var post = (RectTransform)panel.Find("Signpost") ?? Rect("Signpost", panel);
            Place(post, new Vector2(0, .5f), new Vector2(54, -6), new Vector2(430, 590), new Vector2(0, .5f));
            if (!post.Find("Pole"))
            {
                var pole = Rect("Pole", post, typeof(Image)); Place(pole, new Vector2(0, 1), new Vector2(104, -10), new Vector2(34, 540), new Vector2(0, 1));
                Img(pole, S("ui_pill"), T.Hex("514C48"), 3.4f); Shadow(pole.gameObject, 3);
                foreach (float y in new[] { -30f, -500f })
                {
                    var band = Rect("Band", post, typeof(Image)); Place(band, new Vector2(0, 1), new Vector2(100, y), new Vector2(42, 22), new Vector2(0, 1));
                    Img(band, S("ui_pill"), T.Yellow, 4.4f);
                }
                var bse = Rect("Base", post, typeof(Image)); Place(bse, new Vector2(0, 1), new Vector2(66, -530), new Vector2(110, 52), new Vector2(0, 1));
                Img(bse, S("ui_button"), T.Hex("D6D0C6"), 2.4f); Shadow(bse.gameObject, 5);
                pole.SetAsFirstSibling();
            }

            Button Find(string n) => panel.GetComponentsInChildren<Button>(true).First(b => b.name == n);
            var play = Find("PLAY Button"); var tutorial = Find("TUTORIAL Button"); var settings = Find("SETTINGS Button"); var quit = Find("QUIT Button");
            var load = panel.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "LOAD GAME Button");
            if (!load)
            {
                load = Object.Instantiate(tutorial.gameObject, tutorial.transform.parent).GetComponent<Button>();
                load.name = "LOAD GAME Button";
                Undo.RegisterCreatedObjectUndo(load.gameObject, "load");
                for (int i = load.onClick.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(load.onClick, i);
            }
            load.interactable = false;

            var signs = new[] { (play, "NEW GAME", T.Yellow, T.Ink, -2.5f), (load, "LOAD GAME", T.Hex("BDB3A3"), T.InkSoft, 1.8f), (tutorial, "TUTORIAL", T.Orange, T.Cream, -1.5f), (settings, "CONFIG", T.Teal, T.Cream, 2.2f) };
            float[] xs = { 20, 34, 24, 32 };
            for (int i = 0; i < signs.Length; i++)
            {
                var (btn, text, fill, ink, rot) = signs[i];
                var rt = (RectTransform)btn.transform; rt.SetParent(post, false);
                Place(rt, new Vector2(0, 1), new Vector2(xs[i], -62 - i * 108), new Vector2(370, 72), new Vector2(0, 1));
                rt.localRotation = Quaternion.Euler(0, 0, rot);
                var gl = rt.Find("Gloss"); if (gl) Object.DestroyImmediate(gl.gameObject);
                var img = btn.GetComponent<Image>(); img.sprite = S("sign_arrow"); img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 2.9f; img.color = fill;
                Shadow(btn.gameObject, 5);
                var cb = btn.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(.9f, .9f, .9f); cb.selectedColor = new Color(.9f, .9f, .9f); cb.pressedColor = new Color(.8f, .8f, .8f); cb.disabledColor = Color.white; btn.colors = cb;
                var hover = btn.GetComponent<UIHoverScale>() ?? btn.gameObject.AddComponent<UIHoverScale>();
                var hs = new SerializedObject(hover); hs.FindProperty("hoverScale").floatValue = 1.06f; hs.ApplyModifiedProperties();
                var label = btn.GetComponentInChildren<Text>(true);
                var lrt = (RectTransform)label.transform; lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = new Vector2(18, 4); lrt.offsetMax = new Vector2(-52, -4);
                label.text = text; label.font = T.Lilita; label.fontSize = 32; label.fontStyle = FontStyle.Normal; label.color = ink; label.alignment = TextAnchor.MiddleCenter;
                if (!label.GetComponent<LocalizedLabel>()) label.gameObject.AddComponent<LocalizedLabel>();
                var sh = label.GetComponent<Shadow>(); if (sh) Object.DestroyImmediate(sh);
            }

            // Quit pill bottom-left
            var qrt = (RectTransform)quit.transform; qrt.SetParent(panel, false); qrt.localRotation = Quaternion.identity;
            Place(qrt, Vector2.zero, new Vector2(28, 24), new Vector2(170, 46));
            var qimg = quit.GetComponent<Image>(); qimg.sprite = S("ui_pill"); qimg.type = Image.Type.Sliced; qimg.pixelsPerUnitMultiplier = 2.2f; qimg.color = T.Orange;
            var ql = quit.GetComponentInChildren<Text>(true); ql.text = "QUIT"; ql.fontSize = 22; ql.color = T.Cream; ql.font = T.Lilita;

            // Logo
            var logo = (RectTransform)panel.Find("Gear Life Logo") ?? Rect("Gear Life Logo", panel, typeof(Image));
            Place(logo, new Vector2(1, 1), new Vector2(-26, -14), new Vector2(430, 294));
            var li = logo.GetComponent<Image>(); li.sprite = S("gearlife_logo_sticker"); li.type = Image.Type.Simple; li.preserveAspect = true; li.raycastTarget = false;

            // Footer: input hint + language switch + version
            if (!panel.Find("Input Hint"))
            {
                var hint = Rect("Input Hint", panel, typeof(Image)); Place(hint, new Vector2(1, 0), new Vector2(-196, 24), new Vector2(300, 42));
                Img(hint, S("ui_soft"), new Color(T.Glass.r, T.Glass.g, T.Glass.b, .78f), 3f);
                Label(hint, "Mouse or ↑ ↓ then Enter", 18, T.Cream, TextAnchor.MiddleCenter, false);
                var ver = Rect("Version", panel, typeof(Text)); Place(ver, new Vector2(1, 0), new Vector2(-28, 4), new Vector2(200, 18));
                var vt = ver.GetComponent<Text>(); vt.text = "Gear Life · v0.1 prototype"; vt.font = T.KanitRegular; vt.fontSize = 12; vt.alignment = TextAnchor.LowerRight; vt.color = new Color(1, 1, 1, .8f); vt.raycastTarget = false;
            }
            T.AddLanguageSwitch(panel, new Vector2(-28, 24), false);

            // Explicit vertical navigation for keyboard/gamepad
            var order = new Selectable[] { play, tutorial, settings, quit };
            for (int i = 0; i < order.Length; i++)
            {
                var nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = order[(i + order.Length - 1) % order.Length], selectOnDown = order[(i + 1) % order.Length] };
                order[i].navigation = nav;
            }
            EditorSceneManager.MarkSceneDirty(menu);
            return "menu built";
        }

        // ================= 3D BACKDROP =================
        public static string BuildBackdrop(Scene city, Scene menu)
        {
            var existing = menu.GetRootGameObjects().FirstOrDefault(g => g.name == "Menu Backdrop");
            if (existing) Object.DestroyImmediate(existing);
            var root = new GameObject("Menu Backdrop"); SceneManager.MoveGameObjectToScene(root, menu);
            Vector3 camPos = new Vector3(-19f, 1.5f, -0.6f), look = new Vector3(-33.5f, 2.6f, 8.4f);
            Vector3 fwd = (look - camPos).normalized;
            int copied = 0;
            foreach (var go in city.GetRootGameObjects())
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>(false))
                {
                    var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !r.enabled) continue;
                    if (r.GetComponentInParent<Canvas>(true)) continue;
                    Vector3 d = r.bounds.center - camPos;
                    if (d.magnitude > 140f || Vector3.Dot(d, fwd) < -8f) continue;
                    var c = new GameObject(r.name, typeof(MeshFilter), typeof(MeshRenderer));
                    c.transform.SetParent(root.transform, false);
                    c.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                    c.transform.localScale = r.transform.lossyScale;
                    c.GetComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    var mr = c.GetComponent<MeshRenderer>(); mr.sharedMaterials = r.sharedMaterials; mr.shadowCastingMode = r.shadowCastingMode; mr.receiveShadows = r.receiveShadows;
                    GameObjectUtility.SetStaticEditorFlags(c, StaticEditorFlags.BatchingStatic);
                    copied++;
                }

            // Lighting from the city
            var citySun = city.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true)).FirstOrDefault(l => l.type == LightType.Directional);
            var menuSun = menu.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true)).FirstOrDefault(l => l.type == LightType.Directional);
            if (citySun && menuSun)
            {
                menuSun.transform.rotation = citySun.transform.rotation; menuSun.color = citySun.color; menuSun.intensity = citySun.intensity; menuSun.shadows = citySun.shadows;
            }
            var prev = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(city);
            var sky = RenderSettings.skybox; var amb = RenderSettings.ambientMode; var aSky = RenderSettings.ambientSkyColor; var aEq = RenderSettings.ambientEquatorColor; var aGr = RenderSettings.ambientGroundColor; var aInt = RenderSettings.ambientIntensity;
            SceneManager.SetActiveScene(menu);
            RenderSettings.skybox = sky; RenderSettings.ambientMode = amb; RenderSettings.ambientSkyColor = aSky; RenderSettings.ambientEquatorColor = aEq; RenderSettings.ambientGroundColor = aGr; RenderSettings.ambientIntensity = aInt;
            if (citySun) RenderSettings.sun = menuSun;
            SceneManager.SetActiveScene(prev);

            // Camera
            var cam = menu.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true)).First();
            cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(fwd));
            cam.clearFlags = CameraClearFlags.Skybox; cam.fieldOfView = 60f; cam.nearClipPlane = .2f; cam.farClipPlane = 600f;
            if (!cam.GetComponent<MenuCameraDrift>()) cam.gameObject.AddComponent<MenuCameraDrift>();
            EditorSceneManager.MarkSceneDirty(menu);
            return "backdrop copied=" + copied;
        }

        // ================= OBJECTIVE HUD =================
        public static string BuildObjectiveHud(Scene scene)
        {
            var cockpit = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Canvas>(true)).FirstOrDefault(c => c.name == "Cockpit Canvas");
            if (!cockpit) return "no cockpit canvas";
            var old = cockpit.transform.Find("Objective HUD"); if (old) Object.DestroyImmediate(old.gameObject);
            var root = Rect("Objective HUD", cockpit.transform, typeof(CanvasGroup)); root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            root.GetComponent<CanvasGroup>().blocksRaycasts = false; root.GetComponent<CanvasGroup>().interactable = false;
            var hud = root.gameObject.AddComponent<ObjectiveHud>();

            // Objective card (top-center)
            var card = Rect("Objective Card", root, typeof(Image)); Place(card, new Vector2(.5f, 1), new Vector2(0, -12), new Vector2(560, 84));
            Img(card, S("ui_button"), T.Cream, 2.2f); Shadow(card.gameObject, 5);
            var turn = Rect("Turn", card, typeof(Image)); turn.anchorMin = new Vector2(0, 0); turn.anchorMax = new Vector2(0, 1); turn.pivot = new Vector2(0, .5f); turn.anchoredPosition = Vector2.zero; turn.sizeDelta = new Vector2(100, 0);
            Img(turn, S("ui_button"), T.Teal, 2.2f);
            var ti = Rect("Turn Icon", turn, typeof(Image)); Place(ti, new Vector2(.5f, 1), new Vector2(0, -6), new Vector2(46, 46)); var tiImg = ti.GetComponent<Image>(); tiImg.sprite = S("icon_turn_right"); tiImg.color = T.Cream; tiImg.raycastTarget = false;
            var td = Rect("Turn Distance", turn, typeof(Text)); Place(td, new Vector2(.5f, 0), new Vector2(0, 6), new Vector2(96, 26)); var tdt = Txt(td, "21 m", 20, T.Cream, TextAnchor.MiddleCenter, true);
            var tag = Rect("Stage", card, typeof(Image)); Place(tag, new Vector2(0, 1), new Vector2(114, -9), new Vector2(190, 22), new Vector2(0, 1)); Img(tag, S("ui_soft"), T.Yellow, 4f);
            var tg = Rect("Stage Label", tag, typeof(Text)); tg.anchorMin = Vector2.zero; tg.anchorMax = Vector2.one; tg.offsetMin = new Vector2(8, 0); tg.offsetMax = new Vector2(-8, 0); var tgt = Txt(tg, "PICK UP PASSENGER", 14, T.Ink, TextAnchor.MiddleLeft, true);
            var tt = Rect("Title", card, typeof(Text)); Place(tt, new Vector2(0, 1), new Vector2(114, -32), new Vector2(430, 30), new Vector2(0, 1)); var ttt = Txt(tt, "TURN RIGHT", 24, T.Ink, TextAnchor.MiddleLeft, true);
            var dt = Rect("Detail", card, typeof(Text)); Place(dt, new Vector2(0, 1), new Vector2(114, -60), new Vector2(430, 20), new Vector2(0, 1)); var dtt = Txt(dt, "PICKUP · 178 m left", 15, T.InkSoft, TextAnchor.MiddleLeft, false);

            // Clock & money (top-left, right of the pause button)
            var strip = Rect("Clock Money", root, typeof(Image)); Place(strip, new Vector2(0, 1), new Vector2(16, -12), new Vector2(230, 42), new Vector2(0, 1));
            Img(strip, S("ui_soft"), new Color(T.Glass.r, T.Glass.g, T.Glass.b, .8f), 3f);
            var ci = Rect("Clock Icon", strip, typeof(Image)); Place(ci, new Vector2(0, .5f), new Vector2(10, 0), new Vector2(24, 24), new Vector2(0, .5f)); ci.GetComponent<Image>().sprite = S("icon_clock"); ci.GetComponent<Image>().color = T.Cream;
            var cl = Rect("Clock", strip, typeof(Text)); Place(cl, new Vector2(0, .5f), new Vector2(38, 0), new Vector2(70, 30), new Vector2(0, .5f)); var clt = Txt(cl, "14:35", 20, T.Cream, TextAnchor.MiddleLeft, true);
            var wi = Rect("Wallet Icon", strip, typeof(Image)); Place(wi, new Vector2(0, .5f), new Vector2(112, 0), new Vector2(24, 24), new Vector2(0, .5f)); wi.GetComponent<Image>().sprite = S("icon_wallet"); wi.GetComponent<Image>().color = T.Yellow;
            var mo = Rect("Money", strip, typeof(Text)); Place(mo, new Vector2(0, .5f), new Vector2(140, 0), new Vector2(86, 30), new Vector2(0, .5f)); var mot = Txt(mo, "฿ 0", 20, T.Yellow, TextAnchor.MiddleLeft, true);

            Component Find(string type) => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren(System.Type.GetType("DivingInBangkok." + type + ", Assembly-CSharp"), true)).FirstOrDefault();
            var s = new SerializedObject(hud);
            s.FindProperty("gps").objectReferenceValue = Find("GpsNavigator"); s.FindProperty("missions").objectReferenceValue = Find("MissionManager");
            s.FindProperty("delivery").objectReferenceValue = Find("DeliveryOrderManager"); s.FindProperty("jobs").objectReferenceValue = Find("DriverJobManager");
            s.FindProperty("clock").objectReferenceValue = Find("WorldTimeManager"); s.FindProperty("wallet").objectReferenceValue = Find("Wallet");
            s.FindProperty("card").objectReferenceValue = card.gameObject; s.FindProperty("turnIcon").objectReferenceValue = tiImg;
            s.FindProperty("turnDistance").objectReferenceValue = tdt; s.FindProperty("stageLabel").objectReferenceValue = tgt; s.FindProperty("title").objectReferenceValue = ttt;
            s.FindProperty("detail").objectReferenceValue = dtt; s.FindProperty("clockLabel").objectReferenceValue = clt; s.FindProperty("moneyLabel").objectReferenceValue = mot;
            s.FindProperty("left").objectReferenceValue = S("icon_turn_left"); s.FindProperty("right").objectReferenceValue = S("icon_turn_right"); s.FindProperty("straight").objectReferenceValue = S("icon_turn_straight");
            s.ApplyModifiedProperties();

            // Hook into HUD toggle
            var hv = Find("HudVisibilityController");
            if (hv)
            {
                var hs = new SerializedObject(hv); var groups = hs.FindProperty("groups");
                bool has = false; for (int i = 0; i < groups.arraySize; i++) if (groups.GetArrayElementAtIndex(i).objectReferenceValue == root.GetComponent<CanvasGroup>()) has = true;
                if (!has) { groups.arraySize++; groups.GetArrayElementAtIndex(groups.arraySize - 1).objectReferenceValue = root.GetComponent<CanvasGroup>(); hs.ApplyModifiedProperties(); }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            return "objective hud built; missing refs: " + string.Join(",", new[] { "gps", "missions", "delivery", "jobs", "clock", "wallet" }.Where(p => s.FindProperty(p).objectReferenceValue == null));
        }

        static Text Txt(RectTransform rt, string text, int size, Color color, TextAnchor anchor, bool lilita)
        {
            var t = rt.GetComponent<Text>(); t.text = text; t.font = lilita ? T.Lilita : T.KanitRegular; t.fontSize = size; t.color = color; t.alignment = anchor; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
    }
}
