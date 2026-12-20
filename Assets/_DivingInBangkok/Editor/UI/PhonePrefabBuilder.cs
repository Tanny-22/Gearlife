using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Slot = DivingInBangkok.PhoneSkin.Slot;
using TextSlot = DivingInBangkok.PhoneSkin.TextSlot;

namespace DivingInBangkok.EditorTools
{
    /// <summary>
    /// สร้างมือถือ 2D: รูป PNG ชุดแรก + PhoneSkin_Default + Prefab "Phone (2D)"
    /// เมนู Tools > Gear Life > Phone
    /// คำเตือน: "Build Prefab" จะเขียน Prefab ทับ (รูป PNG และ Skin ที่มีอยู่แล้วจะไม่ถูกทับ)
    /// </summary>
    public static class PhonePrefabBuilder
    {
        public const string SkinPath = "Assets/_DivingInBangkok/UI/Phone/PhoneSkin_Default.asset";
        public const string PrefabPath = "Assets/_DivingInBangkok/Prefabs/UI/Phone (2D).prefab";
        private const string KanitBold = "Assets/_DivingInBangkok/UI/GearLife/GearLife Kanit Bold SDF.asset";
        private const string MitrRegular = "Assets/_DivingInBangkok/UI/GearLifeFigma/GearLife Mitr Regular SDF.asset";
        private const string MitrMedium = "Assets/_DivingInBangkok/UI/GearLifeFigma/GearLife Mitr Medium SDF.asset";

        private static PhoneSkin skin;

        [MenuItem("Tools/Gear Life/Phone/1. Generate PNG + Skin (keeps existing files)")]
        public static void GenerateArtAndSkin()
        {
            PhoneArtGenerator.GenerateAll();
            skin = EnsureSkin();
            Selection.activeObject = skin;
        }

        [MenuItem("Tools/Gear Life/Phone/2. Build Prefab (overwrites prefab)")]
        public static void BuildPrefab()
        {
            GenerateArtAndSkin();
            var root = BuildHierarchy();
            Directory(PrefabPath);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Debug.Log("Phone (2D) prefab built: " + PrefabPath);
        }

        [MenuItem("Tools/Gear Life/Phone/3. Install In Open Scene (turns off old phone)")]
        public static void InstallInScene()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab) { BuildPrefab(); prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath); }
            if (!Object.FindFirstObjectByType<PhoneManager>(FindObjectsInactive.Include))
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                Undo.RegisterCreatedObjectUndo(instance, "Install phone");
            }
            foreach (var old in Object.FindObjectsByType<DriverInfoMenuController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Undo.RecordObject(old, "Disable old phone");
                old.enabled = false;
            }
            if (!Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include))
                Debug.LogWarning("Scene has no EventSystem: the phone needs one for clicks.");
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Phone (2D) installed. Old DriverInfoMenuController disabled.");
        }

        // ---------------- Skin ----------------

        private static PhoneSkin EnsureSkin()
        {
            var existing = AssetDatabase.LoadAssetAtPath<PhoneSkin>(SkinPath);
            if (existing) return existing;
            Directory(SkinPath);
            var s = ScriptableObject.CreateInstance<PhoneSkin>();
            Sprite R16 = PhoneArtGenerator.Load("phone_round16"), R32 = PhoneArtGenerator.Load("phone_round32"),
                Pill = PhoneArtGenerator.Load("phone_pill"), Circle = PhoneArtGenerator.Load("phone_circle"),
                White = PhoneArtGenerator.Load("phone_white"), Pin = PhoneArtGenerator.Load("phone_pin");
            void I(Slot slot, Sprite sprite, string hex, Image.Type type = Image.Type.Sliced, bool aspect = false, float alpha = 1f)
            {
                var c = Hex(hex); c.a = alpha;
                s.Images.Add(new PhoneSkin.ImageStyle { slot = slot, sprite = sprite, color = c, type = type, preserveAspect = aspect });
            }
            I(Slot.Frame, PhoneArtGenerator.Load("phone_frame"), "FFFFFF");
            I(Slot.Screen, R32, "FFF6E5");
            I(Slot.Wallpaper, PhoneArtGenerator.Load("phone_wallpaper"), "FFFFFF", Image.Type.Simple);
            I(Slot.StatusBar, White, "000000", Image.Type.Simple, false, 0f);
            I(Slot.NavBar, R16, "FFFFFF", Image.Type.Sliced, false, .92f);
            I(Slot.AppHeader, R16, "2E8374");
            I(Slot.Card, R16, "FFFFFF");
            I(Slot.Row, R16, "FFFFFF");
            I(Slot.Button, R16, "F1E2C6");
            I(Slot.ButtonAccent, R16, "2E8374");
            I(Slot.ButtonDanger, R16, "F06A40");
            I(Slot.Tab, Pill, "F1E2C6");
            I(Slot.TabActive, Pill, "2E8374");
            I(Slot.Badge, Circle, "E0412F", Image.Type.Simple);
            I(Slot.Banner, R16, "FFFFFF");
            I(Slot.Dim, White, "000000", Image.Type.Simple);
            I(Slot.BubbleIn, R16, "FFFFFF");
            I(Slot.BubbleOut, R16, "FBE3A6");
            I(Slot.Avatar, Circle, "F2AE24", Image.Type.Simple, true);
            I(Slot.MapBackground, R16, "EAE2D0");
            I(Slot.PinPlayer, PhoneArtGenerator.Load("phone_pin_player"), "F06A40", Image.Type.Simple, true);
            I(Slot.PinTarget, Pin, "F2AE24", Image.Type.Simple, true);
            I(Slot.PinFuel, Pin, "D94B3A", Image.Type.Simple, true);
            I(Slot.PinGarage, Pin, "3F7CC4", Image.Type.Simple, true);
            I(Slot.StarFull, PhoneArtGenerator.Load("phone_star_full"), "F2AE24", Image.Type.Simple, true);
            I(Slot.StarEmpty, PhoneArtGenerator.Load("phone_star_empty"), "C9BFAE", Image.Type.Simple, true);
            I(Slot.IconBack, PhoneArtGenerator.Load("phone_icon_back"), "2A2622", Image.Type.Simple, true);
            I(Slot.IconHome, PhoneArtGenerator.Load("phone_icon_home"), "2A2622", Image.Type.Simple, true);
            I(Slot.IconClose, PhoneArtGenerator.Load("phone_icon_close"), "2A2622", Image.Type.Simple, true);
            I(Slot.IconPlus, PhoneArtGenerator.Load("phone_icon_plus"), "2A2622", Image.Type.Simple, true);
            I(Slot.IconMinus, PhoneArtGenerator.Load("phone_icon_minus"), "2A2622", Image.Type.Simple, true);
            I(Slot.ProgressBack, Pill, "F1E2C6");
            I(Slot.ProgressFill, Pill, "F06A40");
            I(Slot.Divider, White, "2A2622", Image.Type.Simple, false, .12f);
            I(Slot.AppBackground, R32, "FFF6E5");

            var kanit = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KanitBold);
            var mitr = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MitrRegular);
            var mitrMedium = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MitrMedium);
            if (!mitr) mitr = kanit;
            if (!mitrMedium) mitrMedium = mitr;
            void T(TextSlot slot, TMP_FontAsset font, string hex, float size)
                => s.Texts.Add(new PhoneSkin.TextStyle { slot = slot, font = font, color = Hex(hex), size = size });
            T(TextSlot.Title, kanit, "2A2622", 24);
            T(TextSlot.Body, mitr, "2A2622", 19);
            T(TextSlot.Caption, mitr, "6B6158", 16);
            T(TextSlot.Big, kanit, "2A2622", 52);
            T(TextSlot.OnAccent, kanit, "FFFFFF", 20);
            T(TextSlot.Positive, kanit, "2E8374", 20);
            T(TextSlot.Negative, kanit, "D94B3A", 20);
            T(TextSlot.Clock, mitrMedium, "FFFFFF", 18);
            AssetDatabase.CreateAsset(s, SkinPath);
            AssetDatabase.SaveAssets();
            return s;
        }

        // ---------------- โครงมือถือ ----------------

        private static GameObject BuildHierarchy()
        {
            var root = new GameObject("Phone (2D)", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            root.AddComponent<GraphicRaycaster>();
            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.ignoreListenerPause = true;
            var manager = root.AddComponent<PhoneManager>();

            var dim = Img(Make("Dim", root.transform), Slot.Dim);
            Stretch(dim.rectTransform);

            // ตัวเครื่อง
            var body = Make("Body", root.transform).GetComponent<RectTransform>();
            body.anchorMin = body.anchorMax = new Vector2(1f, .5f);
            body.pivot = new Vector2(1f, .5f);
            body.sizeDelta = new Vector2(430, 880);
            body.anchoredPosition = new Vector2(-170, 0);
            var group = body.gameObject.AddComponent<CanvasGroup>();
            Stretch(Img(Make("Frame", body), Slot.Frame).rectTransform);
            var screen = Img(Make("Screen", body), Slot.Screen);
            Stretch(screen.rectTransform, 16, 16, 16, 16);
            screen.gameObject.AddComponent<RectMask2D>();
            Stretch(Img(Make("Wallpaper", screen.transform), Slot.Wallpaper).rectTransform);

            // แถบบน (นาฬิกา)
            var status = Img(Make("StatusBar", screen.transform), Slot.StatusBar);
            Top(status.rectTransform, 0, 40);
            var statusClock = Txt(status.transform, "Clock", null, null, TextSlot.Clock, TextAlignmentOptions.MidlineLeft);
            Stretch(statusClock.rectTransform, 24, 0, 24, 0);
            var carrier = Txt(status.transform, "Carrier", "Jaiyen 5G", "Jaiyen 5G", TextSlot.Clock, TextAlignmentOptions.MidlineRight);
            Stretch(carrier.rectTransform, 24, 0, 24, 0);

            // หน้าโฮม
            var home = Make("Home", screen.transform).GetComponent<RectTransform>();
            Stretch(home, 0, 40, 0, 76);
            var homeClock = Txt(home, "Big Clock", null, null, TextSlot.Clock, TextAlignmentOptions.Center, 76);
            Top(homeClock.rectTransform, 30, 90);
            var homeSub = Txt(home, "Subtitle", null, null, TextSlot.Clock, TextAlignmentOptions.Center, 20);
            Top(homeSub.rectTransform, 118, 30);
            var grid = Make("Icon Grid", home).GetComponent<RectTransform>();
            Stretch(grid, 18, 180, 18, 10);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(112, 124);
            layout.spacing = new Vector2(10, 16);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;
            var iconTemplate = BuildIconTemplate(grid);

            // พื้นหลังแอป (เปิดตอนอยู่ในแอป)
            var appBack = Img(Make("App Background", screen.transform), Slot.AppBackground);
            Stretch(appBack.rectTransform, 0, 40, 0, 0);
            appBack.raycastTarget = false;
            appBack.transform.SetSiblingIndex(1);
            appBack.gameObject.SetActive(false);

            // หัวแอป
            var header = Img(Make("App Header", screen.transform), Slot.AppHeader, true);
            Top(header.rectTransform, 40, 60);
            header.rectTransform.offsetMin = new Vector2(10, header.rectTransform.offsetMin.y);
            header.rectTransform.offsetMax = new Vector2(-10, header.rectTransform.offsetMax.y);
            var appTitle = Txt(header.transform, "Title", null, null, TextSlot.OnAccent, TextAlignmentOptions.Center, 26);
            Stretch(appTitle.rectTransform, 10, 0, 10, 0);

            // พื้นที่แอป
            var appArea = Make("App Area", screen.transform).GetComponent<RectTransform>();
            Stretch(appArea, 0, 104, 0, 76);

            // แถบล่าง
            var nav = Img(Make("Nav Bar", screen.transform), Slot.NavBar);
            Bottom(nav.rectTransform, 8, 60);
            nav.rectTransform.offsetMin = new Vector2(12, nav.rectTransform.offsetMin.y);
            nav.rectTransform.offsetMax = new Vector2(-12, nav.rectTransform.offsetMax.y);
            var navLayout = nav.gameObject.AddComponent<HorizontalLayoutGroup>();
            navLayout.childControlWidth = navLayout.childControlHeight = true;
            navLayout.childForceExpandWidth = true;
            navLayout.padding = new RectOffset(10, 10, 6, 6);
            var back = IconButton(nav.transform, "Back", Slot.IconBack);
            var homeButton = IconButton(nav.transform, "Home", Slot.IconHome);
            var close = IconButton(nav.transform, "Close", Slot.IconClose);

            // แจ้งเตือน
            var notices = Make("Notifications", root.transform).GetComponent<RectTransform>();
            Stretch(notices);
            var banner = notices.gameObject.AddComponent<PhoneNotificationBanner>();
            var panel = Img(Make("Banner", notices), Slot.Banner);
            var prt = panel.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(1f, 1f); // มุมขวาบน ไม่บังป้าย GPS กลางจอ
            prt.pivot = new Vector2(1f, 1f);
            prt.sizeDelta = new Vector2(470, 104);
            prt.anchoredPosition = new Vector2(-24, -24);
            var bannerButton = panel.gameObject.AddComponent<Button>();
            var tile = Img(Make("App Tile", panel.transform), Slot.Card, true);
            Place(tile.rectTransform, new Vector2(0, .5f), new Vector2(18, 0), new Vector2(68, 68), new Vector2(0, .5f));
            var tileIcon = Img(Make("Icon", tile.transform), Slot.Avatar, true);
            tileIcon.color = Color.white;
            tileIcon.preserveAspect = true;
            Stretch(tileIcon.rectTransform, 12, 12, 12, 12);
            Object.DestroyImmediate(tileIcon.GetComponent<PhoneSkinImage>());
            var bannerApp = Txt(panel.transform, "App", null, null, TextSlot.Caption, TextAlignmentOptions.TopLeft);
            Stretch(bannerApp.rectTransform, 100, 10, 16, 70);
            var bannerTitle = Txt(panel.transform, "Title", null, null, TextSlot.Title, TextAlignmentOptions.TopLeft, 21);
            Stretch(bannerTitle.rectTransform, 100, 30, 16, 40);
            var bannerBody = Txt(panel.transform, "Body", null, null, TextSlot.Body, TextAlignmentOptions.TopLeft, 17);
            Stretch(bannerBody.rectTransform, 100, 60, 16, 6);
            bannerBody.overflowMode = TextOverflowModes.Ellipsis;
            Set(banner, "panel", prt);
            Set(banner, "button", bannerButton);
            Set(banner, "appTile", tile);
            Set(banner, "appIcon", tileIcon);
            Set(banner, "appName", bannerApp);
            Set(banner, "title", bannerTitle);
            Set(banner, "body", bannerBody);

            // แอป
            var appsRoot = Make("Apps", root.transform);
            var rating = Make("Driver Rating (ดาวลูกค้า)", appsRoot.transform).AddComponent<DriverRating>();
            var jaiyen = BuildJaiyen(appsRoot.transform, appArea);
            var bank = BuildBank(appsRoot.transform, appArea);
            var messages = BuildMessages(appsRoot.transform, appArea);
            var help = BuildHelp(appsRoot.transform, appArea);
            rating.name = "Driver Rating";

            Set(manager, "skin", skin);
            Set(manager, "body", body);
            Set(manager, "phoneGroup", group);
            Set(manager, "dim", dim);
            Set(manager, "homePage", home.gameObject);
            Set(manager, "appHeader", header.gameObject);
            Set(manager, "appBackground", appBack.gameObject);
            Set(manager, "appTitle", appTitle);
            Set(manager, "appHeaderImage", header);
            Set(manager, "iconGrid", grid);
            Set(manager, "iconTemplate", iconTemplate);
            Set(manager, "statusClock", statusClock);
            Set(manager, "homeClock", homeClock);
            Set(manager, "homeSubtitle", homeSub);
            Set(manager, "backButton", back);
            Set(manager, "homeButton", homeButton);
            Set(manager, "closeButton", close);
            Set(manager, "banner", banner);
            Set(manager, "sound", audio);
            SetList(manager, "apps", new Object[] { jaiyen, bank, messages, help });
            manager.ApplySkin();
            header.gameObject.SetActive(false);
            return root;
        }

        private static PhoneAppIcon BuildIconTemplate(Transform grid)
        {
            var go = Make("Icon Template", grid);
            var icon = go.AddComponent<PhoneAppIcon>();
            var tile = Img(Make("Tile", go.transform), Slot.Card, true);
            Place(tile.rectTransform, new Vector2(.5f, 1f), new Vector2(0, -4), new Vector2(84, 84), new Vector2(.5f, 1f));
            var button = tile.gameObject.AddComponent<Button>();
            var glyph = Img(Make("Icon", tile.transform), Slot.Avatar, true);
            glyph.color = Color.white;
            Object.DestroyImmediate(glyph.GetComponent<PhoneSkinImage>());
            glyph.preserveAspect = true;
            glyph.raycastTarget = false;
            Stretch(glyph.rectTransform, 16, 16, 16, 16);
            var label = Txt(go.transform, "Label", null, null, TextSlot.Clock, TextAlignmentOptions.Top, 17);
            Bottom(label.rectTransform, 0, 32);
            var badge = Img(Make("Badge", tile.transform), Slot.Badge);
            Place(badge.rectTransform, new Vector2(1f, 1f), new Vector2(6, 6), new Vector2(30, 30), new Vector2(1f, 1f));
            var count = Txt(badge.transform, "Count", null, null, TextSlot.OnAccent, TextAlignmentOptions.Center, 15);
            Stretch(count.rectTransform);
            Set(icon, "button", button);
            Set(icon, "tile", tile);
            Set(icon, "icon", glyph);
            Set(icon, "label", label);
            Set(icon, "badge", badge.gameObject);
            Set(icon, "badgeCount", count);
            return icon;
        }

        // ---------------- Jaiyen ----------------

        private static JaiyenApp BuildJaiyen(Transform apps, RectTransform area)
        {
            var app = Make("Jaiyen", apps).AddComponent<JaiyenApp>();
            var page = Page(area, "Jaiyen Page");
            AppInfo(app, "Jaiyen", "Jaiyen", "phone_app_jaiyen", "F06A40", page);

            var tabs = HRow(page, "Tabs", 8, new RectOffset(12, 12, 8, 8));
            Top(tabs.GetComponent<RectTransform>(), 0, 56);
            var tabJobs = Btn(tabs, "Tab Jobs", "งาน", "Jobs", Slot.TabActive, TextSlot.OnAccent, 40);
            var tabMap = Btn(tabs, "Tab Map", "แผนที่", "Map", Slot.Tab, TextSlot.Body, 40);
            var tabRating = Btn(tabs, "Tab Rating", "ดาว", "Rating", Slot.Tab, TextSlot.Body, 40);

            // งาน
            var jobs = Scroll(page, "Jobs Panel", out var jobsContent);
            Stretch(jobs, 0, 56, 0, 0);
            var mode = HRow(jobsContent, "Mode", 8, new RectOffset(0, 0, 0, 0));
            var modeTaxi = Btn(mode, "Taxi", "แท็กซี่", "Taxi", Slot.ButtonAccent, TextSlot.OnAccent, 46);
            var modeDelivery = Btn(mode, "Delivery", "ส่งอาหาร", "Food", Slot.Button, TextSlot.Body, 46);
            var statusLine = Txt(jobsContent, "Status", null, null, TextSlot.Caption, TextAlignmentOptions.Left);

            var offer = Card(jobsContent, "Offer Card");
            var offerTitle = Txt(offer, "Title", null, null, TextSlot.Title, TextAlignmentOptions.Left);
            var offerDetails = Txt(offer, "Details", null, null, TextSlot.Body, TextAlignmentOptions.Left);
            var timerBack = Img(Make("Timer", offer), Slot.ProgressBack);
            LE(timerBack.gameObject, 12, 12);
            var timerFill = Img(Make("Fill", timerBack.transform), Slot.ProgressFill);
            Stretch(timerFill.rectTransform);
            var offerTimer = Txt(offer, "Timer Text", null, null, TextSlot.Caption, TextAlignmentOptions.Left);
            var offerButtons = HRow(offer, "Buttons", 8, new RectOffset(0, 0, 4, 0));
            var decline = Btn(offerButtons, "Decline", "ไม่รับ", "Decline", Slot.ButtonDanger, TextSlot.OnAccent, 50);
            var accept = Btn(offerButtons, "Accept", "รับงาน", "Accept", Slot.ButtonAccent, TextSlot.OnAccent, 50);

            var active = Card(jobsContent, "Active Card");
            var activeTitle = Txt(active, "Title", null, null, TextSlot.Title, TextAlignmentOptions.Left);
            var activeDetails = Txt(active, "Details", null, null, TextSlot.Body, TextAlignmentOptions.Left);
            var cancel = Btn(active, "Cancel", "ยกเลิกงาน", "Cancel job", Slot.ButtonDanger, TextSlot.OnAccent, 46);
            var cancelLabel = cancel.GetComponentInChildren<TMP_Text>();
            Object.DestroyImmediate(cancelLabel.GetComponent<PhoneLabel>());

            var idle = Card(jobsContent, "Idle Card");
            var idleText = Txt(idle, "Text", null, null, TextSlot.Body, TextAlignmentOptions.Left);
            var find = Btn(idle, "Find Job", "หางาน", "Find ride", Slot.ButtonAccent, TextSlot.OnAccent, 46);

            var feedback = Txt(jobsContent, "Feedback", null, null, TextSlot.Caption, TextAlignmentOptions.Left);
            var todayCard = Card(jobsContent, "Today Card");
            var today = Txt(todayCard, "Today", null, null, TextSlot.Caption, TextAlignmentOptions.Left);

            // แผนที่
            var mapPanel = Make("Map Panel", page).GetComponent<RectTransform>();
            Stretch(mapPanel, 12, 56, 12, 8);
            var mapBack = Img(Make("Map Background", mapPanel), Slot.MapBackground);
            Stretch(mapBack.rectTransform, 0, 0, 0, 78);
            mapBack.gameObject.AddComponent<RectMask2D>();
            var cityImage = Img(Make("City Image", mapBack.transform), Slot.MapBackground);
            cityImage.type = Image.Type.Simple;
            cityImage.color = Color.white;
            cityImage.raycastTarget = false;
            Object.DestroyImmediate(cityImage.GetComponent<PhoneSkinImage>());
            cityImage.sprite = null;
            cityImage.gameObject.SetActive(false);
            var mapGo = Make("City Map", mapBack.transform);
            var map = mapGo.AddComponent<PhoneCityMap>();
            map.raycastTarget = false;
            Stretch(map.rectTransform);
            var pinLayer = Make("Pins", mapBack.transform).GetComponent<RectTransform>();
            Stretch(pinLayer);
            var pin = Img(Make("Pin Template", pinLayer), Slot.PinTarget);
            pin.raycastTarget = false;
            pin.rectTransform.sizeDelta = new Vector2(34, 34);
            pin.gameObject.SetActive(false);
            var zoomIn = IconButton(mapBack.transform, "Zoom In", Slot.IconPlus, Slot.Card);
            Place(zoomIn.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(-10, -10), new Vector2(48, 48), new Vector2(1, 1));
            var zoomOut = IconButton(mapBack.transform, "Zoom Out", Slot.IconMinus, Slot.Card);
            Place(zoomOut.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(-10, -66), new Vector2(48, 48), new Vector2(1, 1));
            var mapInfoCard = Img(Make("Info", mapPanel), Slot.Card);
            Bottom(mapInfoCard.rectTransform, 0, 70);
            var mapInfo = Txt(mapInfoCard.transform, "Text", null, null, TextSlot.Body, TextAlignmentOptions.MidlineLeft, 17);
            Stretch(mapInfo.rectTransform, 14, 4, 14, 4);
            Set(map, "pinLayer", pinLayer);
            Set(map, "pinTemplate", pin);
            Set(map, "cityImage", cityImage);

            // ดาว
            var ratingPanel = Scroll(page, "Rating Panel", out var ratingContent);
            Stretch(ratingPanel, 0, 56, 0, 0);
            var ratingCard = Card(ratingContent, "Rating Card");
            ratingCard.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            var ratingValue = Txt(ratingCard, "Value", "5.0", "5.0", TextSlot.Big, TextAlignmentOptions.Center);
            Object.DestroyImmediate(ratingValue.GetComponent<PhoneLabel>());
            var starsRow = HRow(ratingCard, "Stars", 4, new RectOffset(0, 0, 0, 0));
            starsRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            starsRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            var stars = new Object[5];
            for (int i = 0; i < 5; i++)
            {
                var star = Img(Make("Star " + (i + 1), starsRow), Slot.StarFull);
                LE(star.gameObject, 40, 40, 40);
                stars[i] = star;
            }
            var ratingCount = Txt(ratingCard, "Count", null, null, TextSlot.Caption, TextAlignmentOptions.Center);
            Txt(ratingContent, "Reviews Title", "รีวิวล่าสุด", "Latest reviews", TextSlot.Title, TextAlignmentOptions.Left, 20);
            var reviews = List(ratingContent, "Reviews", "ยังไม่มีรีวิว", "No reviews yet");

            Set(app, "tabJobs", tabJobs); Set(app, "tabMap", tabMap); Set(app, "tabRating", tabRating);
            Set(app, "jobsPanel", jobs.gameObject); Set(app, "mapPanel", mapPanel.gameObject); Set(app, "ratingPanel", ratingPanel.gameObject);
            Set(app, "modeTaxi", modeTaxi); Set(app, "modeDelivery", modeDelivery); Set(app, "statusLine", statusLine);
            Set(app, "offerCard", offer.gameObject); Set(app, "offerTitle", offerTitle); Set(app, "offerDetails", offerDetails);
            Set(app, "offerTimer", offerTimer); Set(app, "offerTimerFill", timerFill);
            Set(app, "acceptButton", accept); Set(app, "declineButton", decline);
            Set(app, "activeCard", active.gameObject); Set(app, "activeTitle", activeTitle); Set(app, "activeDetails", activeDetails);
            Set(app, "cancelButton", cancel); Set(app, "cancelLabel", cancelLabel);
            Set(app, "idleCard", idle.gameObject); Set(app, "idleText", idleText); Set(app, "findJobButton", find);
            Set(app, "feedback", feedback); Set(app, "todaySummary", today);
            Set(app, "map", map); Set(app, "mapInfo", mapInfo); Set(app, "zoomIn", zoomIn); Set(app, "zoomOut", zoomOut);
            Set(app, "ratingValue", ratingValue); SetList(app, "ratingStars", stars); Set(app, "ratingCount", ratingCount);
            Set(app, "reviews", reviews);
            return app;
        }

        // ---------------- ธนาคาร ----------------

        private static BankApp BuildBank(Transform apps, RectTransform area)
        {
            var app = Make("Bank", apps).AddComponent<BankApp>();
            var page = Page(area, "Bank Page");
            AppInfo(app, "ธนาคาร", "Bank", "phone_app_bank", "3F7CC4", page);
            var scroll = Scroll(page, "Scroll", out var content);
            Stretch(scroll);
            var card = Card(content, "Balance Card");
            Txt(card, "Label", "ยอดเงินคงเหลือ", "Balance", TextSlot.Caption, TextAlignmentOptions.Left);
            var balance = Txt(card, "Balance", null, null, TextSlot.Big, TextAlignmentOptions.Left, 44);
            var row = HRow(content, "Today", 8, new RectOffset(0, 0, 0, 0));
            var inCard = Card(row, "In");
            Txt(inCard, "Label", "เงินเข้าวันนี้", "In today", TextSlot.Caption, TextAlignmentOptions.Left);
            var income = Txt(inCard, "Value", null, null, TextSlot.Positive, TextAlignmentOptions.Left);
            var outCard = Card(row, "Out");
            Txt(outCard, "Label", "เงินออกวันนี้", "Out today", TextSlot.Caption, TextAlignmentOptions.Left);
            var expense = Txt(outCard, "Value", null, null, TextSlot.Negative, TextAlignmentOptions.Left);
            Txt(content, "History Title", "รายการล่าสุด", "Recent activity", TextSlot.Title, TextAlignmentOptions.Left, 20);
            var history = List(content, "History", "ยังไม่มีรายการ", "No activity yet");
            Set(app, "balance", balance); Set(app, "incomeToday", income); Set(app, "expenseToday", expense); Set(app, "history", history);
            return app;
        }

        // ---------------- ข้อความ ----------------

        private static MessagesApp BuildMessages(Transform apps, RectTransform area)
        {
            var app = Make("Messages", apps).AddComponent<MessagesApp>();
            var page = Page(area, "Messages Page");
            AppInfo(app, "ข้อความ", "Messages", "phone_app_messages", "2E8374", page);

            var listScroll = Scroll(page, "List Panel", out var listContent);
            Stretch(listScroll);
            var contacts = List(listContent, "Contacts", "ยังไม่มีข้อความ", "No messages yet", true);

            var thread = Make("Thread Panel", page).GetComponent<RectTransform>();
            Stretch(thread);
            var v = thread.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            v.padding = new RectOffset(0, 0, 6, 8);
            v.spacing = 6;
            var name = Txt(thread, "Name", null, null, TextSlot.Title, TextAlignmentOptions.Center, 20);
            LE(name.gameObject, 30, 30);
            var bubbleScroll = Scroll(thread, "Bubbles Scroll", out var bubbleContent);
            LE(bubbleScroll.gameObject, 100, -1, -1, 1);
            var bubblesHolder = VList(bubbleContent, "Bubbles", 8, new RectOffset(0, 0, 0, 0));
            var bubbles = bubblesHolder.gameObject.AddComponent<PhoneList>();
            var bubbleIn = Bubble(bubblesHolder, "Bubble In", Slot.BubbleIn, false);
            var bubbleOut = Bubble(bubblesHolder, "Bubble Out", Slot.BubbleOut, true);
            Set(bubbles, "content", bubblesHolder);
            Set(bubbles, "template", bubbleIn);
            var replies = VList(thread, "Replies", 6, new RectOffset(12, 12, 0, 0));
            var replyList = replies.gameObject.AddComponent<PhoneList>();
            var replyTemplate = Btn(replies, "Reply Template", "ตอบ", "Reply", Slot.ButtonAccent, TextSlot.OnAccent, 44);
            Object.DestroyImmediate(replyTemplate.GetComponentInChildren<PhoneLabel>());
            var replyRow = replyTemplate.gameObject.AddComponent<PhoneRow>();
            Set(replyRow, "title", replyTemplate.GetComponentInChildren<TMP_Text>());
            Set(replyRow, "button", replyTemplate);
            replyTemplate.gameObject.SetActive(false);
            Set(replyList, "content", replies);
            Set(replyList, "template", replyRow);
            thread.gameObject.SetActive(false);

            Set(app, "listPanel", listScroll.gameObject); Set(app, "contactList", contacts);
            Set(app, "threadPanel", thread.gameObject); Set(app, "threadName", name);
            Set(app, "bubbles", bubbles); Set(app, "bubbleIn", bubbleIn); Set(app, "bubbleOut", bubbleOut);
            Set(app, "bubbleScroll", bubbleScroll.GetComponent<ScrollRect>()); Set(app, "replyButtons", replyList);
            return app;
        }

        private static PhoneRow Bubble(Transform parent, string name, Slot slot, bool mine)
        {
            var row = Make(name, parent);
            var h = row.AddComponent<HorizontalLayoutGroup>();
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = false;
            h.padding = mine ? new RectOffset(70, 12, 0, 0) : new RectOffset(12, 70, 0, 0);
            var bubble = Img(Make("Bubble", row.transform), slot);
            var v = bubble.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandHeight = false;
            v.padding = new RectOffset(14, 14, 10, 8);
            v.spacing = 2;
            var text = Txt(bubble.transform, "Text", null, null, TextSlot.Body, TextAlignmentOptions.Left, 18);
            var time = Txt(bubble.transform, "Time", null, null, TextSlot.Caption, mine ? TextAlignmentOptions.Right : TextAlignmentOptions.Left, 13);
            var r = row.AddComponent<PhoneRow>();
            Set(r, "title", text);
            Set(r, "subtitle", time);
            row.SetActive(false);
            return r;
        }

        // ---------------- ขอความช่วยเหลือ ----------------

        private static HelpApp BuildHelp(Transform apps, RectTransform area)
        {
            var app = Make("Help", apps).AddComponent<HelpApp>();
            var page = Page(area, "Help Page");
            AppInfo(app, "ขอความช่วยเหลือ", "Help", "phone_app_help", "D94B3A", page);
            var scroll = Scroll(page, "Scroll", out var content);
            Stretch(scroll);
            var card = Card(content, "Car Card");
            Txt(card, "Label", "สภาพรถตอนนี้", "Your car", TextSlot.Caption, TextAlignmentOptions.Left);
            var status = Txt(card, "Status", null, null, TextSlot.Body, TextAlignmentOptions.Left);
            var waiting = Txt(content, "Waiting", null, null, TextSlot.Caption, TextAlignmentOptions.Left);
            Txt(content, "Services Title", "เรียกบริการ (กดเพื่อเรียก)", "Services (tap to call)", TextSlot.Title, TextAlignmentOptions.Left, 20);
            var list = List(content, "Services", null, null);
            Set(app, "carStatus", status); Set(app, "waiting", waiting); Set(app, "list", list);
            return app;
        }

        // ---------------- ชิ้นส่วนที่ใช้ซ้ำ ----------------

        private static void AppInfo(PhoneApp app, string th, string en, string icon, string color, RectTransform page)
        {
            Set(app, "nameThai", th);
            Set(app, "nameEnglish", en);
            Set(app, "icon", PhoneArtGenerator.Load(icon));
            var so = new SerializedObject(app);
            so.FindProperty("color").colorValue = Hex(color);
            so.ApplyModifiedPropertiesWithoutUndo();
            Set(app, "page", page.gameObject);
        }

        private static RectTransform Page(RectTransform area, string name)
        {
            var page = Make(name, area).GetComponent<RectTransform>();
            Stretch(page);
            return page;
        }

        /// <summary>รายการ: กล่องเรียงแนวตั้ง + แถวต้นแบบ + ข้อความตอนว่าง</summary>
        private static PhoneList List(Transform parent, string name, string emptyTh, string emptyEn, bool avatar = false)
        {
            var holder = VList(parent, name, 8, new RectOffset(0, 0, 0, 0));
            var list = holder.gameObject.AddComponent<PhoneList>();
            var row = Img(Make("Row Template", holder), Slot.Row);
            var button = row.gameObject.AddComponent<Button>();
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.padding = new RectOffset(14, 14, 10, 10);
            h.spacing = 10;
            Image icon = null;
            if (avatar)
            {
                icon = Img(Make("Avatar", row.transform), Slot.Avatar, true);
                LE(icon.gameObject, 44, 44, 44);
                var glyph = Img(Make("Glyph", icon.transform), Slot.IconHome);
                glyph.sprite = PhoneArtGenerator.Load("phone_app_messages");
                glyph.color = Color.white;
                Object.DestroyImmediate(glyph.GetComponent<PhoneSkinImage>());
                Stretch(glyph.rectTransform, 10, 10, 10, 10);
            }
            var texts = VList(row.transform, "Texts", 2, new RectOffset(0, 0, 0, 0));
            LE(texts.gameObject, -1, -1, -1, -1, 1);
            var title = Txt(texts, "Title", null, null, TextSlot.Body, TextAlignmentOptions.Left, 18);
            var subtitle = Txt(texts, "Subtitle", null, null, TextSlot.Caption, TextAlignmentOptions.Left, 14);
            var value = Txt(row.transform, "Value", null, null, TextSlot.Positive, TextAlignmentOptions.Right, 18);
            value.textWrappingMode = TextWrappingModes.NoWrap;
            var r = row.gameObject.AddComponent<PhoneRow>();
            Set(r, "icon", icon);
            Set(r, "title", title);
            Set(r, "subtitle", subtitle);
            Set(r, "value", value);
            Set(r, "button", button);
            row.gameObject.SetActive(false);
            GameObject empty = null;
            if (emptyTh != null)
            {
                var e = Txt(parent, name + " Empty", emptyTh, emptyEn, TextSlot.Caption, TextAlignmentOptions.Center);
                empty = e.gameObject;
            }
            Set(list, "content", holder);
            Set(list, "template", r);
            Set(list, "emptyState", empty);
            return list;
        }

        private static RectTransform Card(Transform parent, string name)
        {
            var card = Img(Make(name, parent), Slot.Card);
            var v = card.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            v.padding = new RectOffset(16, 16, 14, 14);
            v.spacing = 8;
            return card.rectTransform;
        }

        private static RectTransform Scroll(Transform parent, string name, out RectTransform content)
        {
            var go = Make(name, parent);
            var rt = go.GetComponent<RectTransform>();
            Stretch(rt);
            var scroll = go.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            var viewport = Make("Viewport", go.transform).GetComponent<RectTransform>();
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(1, 1, 1, 0);
            content = VList(viewport, "Content", 12, new RectOffset(12, 12, 12, 16));
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            return rt;
        }

        private static RectTransform VList(Transform parent, string name, float spacing, RectOffset padding)
        {
            var go = Make(name, parent);
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            v.spacing = spacing;
            v.padding = padding;
            return go.GetComponent<RectTransform>();
        }

        private static RectTransform HRow(Transform parent, string name, float spacing, RectOffset padding)
        {
            var go = Make(name, parent);
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = false;
            h.spacing = spacing;
            h.padding = padding;
            return go.GetComponent<RectTransform>();
        }

        private static Button Btn(Transform parent, string name, string th, string en, Slot slot, TextSlot textSlot, float height)
        {
            var image = Img(Make(name, parent), slot);
            LE(image.gameObject, height, height);
            var button = image.gameObject.AddComponent<Button>();
            var label = Txt(image.transform, "Label", th, en, textSlot, TextAlignmentOptions.Center);
            Stretch(label.rectTransform, 8, 2, 8, 2);
            return button;
        }

        private static Button IconButton(Transform parent, string name, Slot icon, Slot? background = null)
        {
            GameObject go;
            if (background.HasValue) go = Img(Make(name, parent), background.Value).gameObject;
            else
            {
                go = Make(name, parent);
                var hit = go.AddComponent<Image>();
                hit.color = new Color(1, 1, 1, 0);
            }
            var button = go.AddComponent<Button>();
            var glyph = Img(Make("Icon", go.transform), icon);
            glyph.raycastTarget = false;
            var rt = glyph.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(30, 30);
            return button;
        }

        private static GameObject Make(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Image Img(GameObject go, Slot slot, bool keepColor = false)
        {
            var image = go.AddComponent<Image>();
            var part = go.AddComponent<PhoneSkinImage>();
            var so = new SerializedObject(part);
            so.FindProperty("slot").enumValueIndex = (int)slot;
            so.FindProperty("keepOwnColor").boolValue = keepColor;
            so.ApplyModifiedPropertiesWithoutUndo();
            part.Apply(skin);
            return image;
        }

        private static TextMeshProUGUI Txt(Transform parent, string name, string th, string en, TextSlot slot, TextAlignmentOptions align, float size = 0f)
        {
            var go = Make(name, parent);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.raycastTarget = false;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.richText = true;
            var part = go.AddComponent<PhoneSkinText>();
            var so = new SerializedObject(part);
            so.FindProperty("slot").enumValueIndex = (int)slot;
            so.FindProperty("keepOwnSize").boolValue = size > 0f;
            so.ApplyModifiedPropertiesWithoutUndo();
            part.Apply(skin);
            if (size > 0f) text.fontSize = size;
            if (th != null)
            {
                var label = go.AddComponent<PhoneLabel>();
                label.Set(th, en);
                text.text = th;
            }
            return text;
        }

        private static void LE(GameObject go, float minHeight, float preferredHeight, float preferredWidth = -1f, float flexibleHeight = -1f, float flexibleWidth = -1f)
        {
            var e = go.GetComponent<LayoutElement>();
            if (!e) e = go.AddComponent<LayoutElement>();
            e.minHeight = minHeight;
            e.preferredHeight = preferredHeight;
            e.preferredWidth = preferredWidth;
            e.flexibleHeight = flexibleHeight;
            e.flexibleWidth = flexibleWidth;
            if (preferredWidth > 0) e.minWidth = preferredWidth;
        }

        private static void Stretch(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(.5f, .5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void Top(RectTransform rt, float fromTop, float height)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(.5f, 1);
            rt.offsetMin = new Vector2(0, -fromTop - height);
            rt.offsetMax = new Vector2(0, -fromTop);
        }

        private static void Bottom(RectTransform rt, float fromBottom, float height)
        {
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(.5f, 0);
            rt.offsetMin = new Vector2(0, fromBottom);
            rt.offsetMax = new Vector2(0, fromBottom + height);
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size, Vector2 pivot)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
        }

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"Phone builder: field '{field}' not found on {target.GetType().Name}"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string field, string value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"Phone builder: field '{field}' not found on {target.GetType().Name}"); return; }
            p.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetList(Object target, string field, IList<Object> values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            p.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Directory(string assetPath)
        {
            var dir = System.IO.Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }
    }
}
