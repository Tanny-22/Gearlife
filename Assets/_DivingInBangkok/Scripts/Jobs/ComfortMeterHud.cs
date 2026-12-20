using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    /// <summary>
    /// หลอดแรงกระชากบนจอ ขึ้นเฉพาะตอนมีผู้โดยสารในรถ
    /// เบรก/เร่ง/เลี้ยวแรง หลอดขึ้น ขับนุ่มหลอดลง เต็ม = โดนหักดาว
    /// โซน: เขียว (สบาย) เหลือง (เริ่มแรง) แดง (ใกล้เต็ม)
    /// ถ้ายังไม่ได้ใส่ชิ้นส่วน UI จะสร้างให้เองตอนเริ่มเกม
    /// </summary>
    public sealed class ComfortMeterHud : MonoBehaviour
    {
        [Header("อ้างอิง (เว้นว่าง = หาเอง)")]
        [SerializeField] private DrivingScore score;
        [SerializeField, Tooltip("ฟอนต์ตัวหนังสือ (เว้นว่าง = ใช้ของ Objective HUD)")] private Font font;

        [Header("ชิ้นส่วน UI (เว้นว่าง = สร้างเอง)")]
        [SerializeField] private RectTransform panel;
        [SerializeField] private Image fill;
        [SerializeField] private Text label;
        [SerializeField] private Text starsLabel;

        [Header("หน้าตา")]
        [SerializeField] private Vector2 position = new Vector2(0f, -104f);
        [SerializeField] private Vector2 size = new Vector2(360f, 34f);
        [SerializeField, Range(0f, 1f), Tooltip("เริ่มโซนเหลืองที่")] private float yellowFrom = .4f;
        [SerializeField, Range(0f, 1f), Tooltip("เริ่มโซนแดงที่")] private float redFrom = .75f;
        [SerializeField] private Color green = new Color(.36f, .72f, .29f);
        [SerializeField] private Color yellow = new Color(.95f, .74f, .18f);
        [SerializeField] private Color red = new Color(.88f, .27f, .2f);

        private float flash;
        private float lastStars = 5f;

        private void Awake()
        {
            if (!score) score = FindFirstObjectByType<DrivingScore>();
            if (!font)
            {
                var any = GetComponentInChildren<Text>(true);
                if (any) font = any.font;
            }
            if (!panel || !fill || !label || !starsLabel) Build();
            panel.gameObject.SetActive(false);
        }

        private Image Box(string name, Transform parent, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.color = color;
            return image;
        }

        private Text Label(string name, Transform parent, TextAnchor align)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.rectTransform.SetParent(parent, false);
            text.font = font;
            text.fontSize = 15;
            text.alignment = align;
            text.color = new Color(.2f, .2f, .2f);
            return text;
        }

        private static void Stretch(RectTransform r, float left, float right, float bottom, float top)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top);
        }

        private void Build()
        {
            panel = Box("Jolt Meter", transform, new Color(1f, .98f, .9f, .95f)).rectTransform;
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, 1f);
            panel.pivot = new Vector2(.5f, 1f);
            panel.anchoredPosition = position;
            panel.sizeDelta = size;

            var bar = Box("Bar", panel, new Color(.2f, .2f, .2f, .15f)).rectTransform;
            Stretch(bar, 110f, 80f, 9f, 9f);

            // แถบสีโซนจาง ๆ ด้านหลัง
            Zone(bar, "Zone Green", 0f, yellowFrom, green);
            Zone(bar, "Zone Yellow", yellowFrom, redFrom, yellow);
            Zone(bar, "Zone Red", redFrom, 1f, red);

            fill = Box("Fill", bar, green);
            Stretch(fill.rectTransform, 0f, 0f, 0f, 0f);
            fill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * .5f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;

            label = Label("Label", panel, TextAnchor.MiddleLeft);
            var l = label.rectTransform;
            l.anchorMin = new Vector2(0f, 0f); l.anchorMax = new Vector2(0f, 1f); l.pivot = new Vector2(0f, .5f);
            l.anchoredPosition = new Vector2(10f, 0f); l.sizeDelta = new Vector2(100f, 0f);

            starsLabel = Label("Stars", panel, TextAnchor.MiddleRight);
            var s = starsLabel.rectTransform;
            s.anchorMin = new Vector2(1f, 0f); s.anchorMax = new Vector2(1f, 1f); s.pivot = new Vector2(1f, .5f);
            s.anchoredPosition = new Vector2(-10f, 0f); s.sizeDelta = new Vector2(70f, 0f);
        }

        private void Zone(RectTransform bar, string name, float from, float to, Color color)
        {
            var zone = Box(name, bar, new Color(color.r, color.g, color.b, .25f)).rectTransform;
            zone.anchorMin = new Vector2(from, 0f); zone.anchorMax = new Vector2(to, 1f);
            zone.offsetMin = zone.offsetMax = Vector2.zero;
        }

        private void Update()
        {
            bool on = score && score.Tracking;
            if (panel.gameObject.activeSelf != on) { panel.gameObject.SetActive(on); lastStars = 5f; flash = 0f; }
            if (!on) return;

            float m = score.Meter;
            fill.fillAmount = m;
            Color c = m >= redFrom ? red : m >= yellowFrom ? yellow : green;

            float stars = score.LiveStars;
            if (stars < lastStars) flash = 1f; // เพิ่งโดนหัก
            lastStars = stars;
            flash = Mathf.Max(0f, flash - Time.unscaledDeltaTime);
            if (flash > 0f && Mathf.Repeat(Time.unscaledTime, .25f) < .125f) c = Color.white;
            fill.color = c;

            bool th = Loc.IsThai;
            label.text = ThaiShaper.Shape(th ? "แรงกระชาก" : "Jolt");
            starsLabel.text = ThaiShaper.Shape(th ? $"{stars:0.#} ดาว" : $"{stars:0.#} stars");
            starsLabel.color = flash > 0f ? red : new Color(.2f, .2f, .2f);
        }
    }
}
