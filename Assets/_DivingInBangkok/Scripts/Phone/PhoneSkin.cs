using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    /// <summary>
    /// ชุดหน้าตามือถือ (Skin) รวมรูป PNG ทุกช่อง + สี + ฟอนต์ไว้ในไฟล์เดียว
    /// อยากเปลี่ยนหน้าตา: ก๊อปไฟล์นี้ (Ctrl+D) แล้วลาก PNG ใหม่ใส่ แล้วเลือก Skin นั้นใน PhoneManager
    /// </summary>
    [CreateAssetMenu(menuName = "Gear Life/Phone Skin", fileName = "PhoneSkin")]
    public sealed class PhoneSkin : ScriptableObject
    {
        /// <summary>ช่องรูปภาพแต่ละชนิดในมือถือ</summary>
        public enum Slot
        {
            Frame, Screen, Wallpaper, StatusBar, NavBar, AppHeader, Card, Row,
            Button, ButtonAccent, ButtonDanger, Tab, TabActive, Badge, Banner, Dim,
            BubbleIn, BubbleOut, Avatar, MapBackground, PinPlayer, PinTarget, PinFuel, PinGarage,
            StarFull, StarEmpty, IconBack, IconHome, IconClose, IconPlus, IconMinus, ProgressBack, ProgressFill, Divider, AppBackground
        }

        /// <summary>ช่องตัวหนังสือแต่ละแบบ</summary>
        public enum TextSlot { Title, Body, Caption, Big, OnAccent, Positive, Negative, Clock }

        [Serializable]
        public sealed class ImageStyle
        {
            public Slot slot;
            [Tooltip("รูป PNG ของช่องนี้")] public Sprite sprite;
            [Tooltip("สีคูณกับรูป (ขาว = สีเดิมของรูป)")] public Color color = Color.white;
            [Tooltip("Sliced = ยืดได้ไม่เบี้ยว (ต้องตั้ง Border ของรูป), Simple = รูปเต็ม")] public Image.Type type = Image.Type.Sliced;
            [Tooltip("ปรับความหนาขอบตอน Sliced (มาก = ขอบบางลง)")] public float pixelsPerUnitMultiplier = 1f;
            [Tooltip("รักษาสัดส่วนรูป (ใช้กับไอคอน)")] public bool preserveAspect;
        }

        [Serializable]
        public sealed class TextStyle
        {
            public TextSlot slot;
            public TMP_FontAsset font;
            public Color color = Color.black;
            [Min(1f)] public float size = 22f;
            public FontStyles style = FontStyles.Normal;
        }

        [Header("รูปภาพ")]
        [SerializeField] private List<ImageStyle> images = new List<ImageStyle>();
        [Header("ตัวหนังสือ")]
        [SerializeField] private List<TextStyle> texts = new List<TextStyle>();
        [Header("แผนที่ (เส้นถนนวาดด้วยโค้ด)")]
        [SerializeField] private Color mapRoad = new Color(.86f, .82f, .74f);
        [SerializeField] private Color mapRoute = new Color(.18f, .51f, .45f);

        public Color MapRoad => mapRoad;
        public Color MapRoute => mapRoute;
        public List<ImageStyle> Images => images;
        public List<TextStyle> Texts => texts;

        public ImageStyle Find(Slot slot)
        {
            foreach (var style in images) if (style != null && style.slot == slot) return style;
            return null;
        }

        public TextStyle Find(TextSlot slot)
        {
            foreach (var style in texts) if (style != null && style.slot == slot) return style;
            return null;
        }

        public void Apply(Image image, Slot slot, bool keepColor = false)
        {
            if (!image) return;
            var style = Find(slot);
            if (style == null) return;
            image.sprite = style.sprite;
            if (!keepColor) image.color = style.color;
            image.type = style.sprite ? style.type : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = Mathf.Max(.01f, style.pixelsPerUnitMultiplier);
            image.preserveAspect = style.preserveAspect;
        }

        public void Apply(TMP_Text text, TextSlot slot, bool keepSize = false)
        {
            if (!text) return;
            var style = Find(slot);
            if (style == null) return;
            if (style.font) text.font = style.font;
            text.color = style.color;
            if (!keepSize) text.fontSize = style.size;
            text.fontStyle = style.style;
        }
    }
}
