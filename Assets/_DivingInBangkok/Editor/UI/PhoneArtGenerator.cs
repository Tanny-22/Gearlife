using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DivingInBangkok.EditorTools
{
    /// <summary>
    /// สร้างรูป PNG ชุดแรกของมือถือด้วยโค้ด (ไม่ใช่ AI) วาดจากรูปทรงเรขาคณิต
    /// ไฟล์ที่มีอยู่แล้วจะไม่ถูกเขียนทับ คุณเอา PNG ของตัวเองมาแทนชื่อเดิมได้เลย
    /// </summary>
    public static class PhoneArtGenerator
    {
        public const string Dir = "Assets/_DivingInBangkok/UI/Phone/Sprites/";

        private delegate float Shape(Vector2 p);

        public static void GenerateAll(bool overwrite = false)
        {
            Directory.CreateDirectory(Dir);
            Save("phone_round16", 64, 64, p => Fill(RoundRect(p, 64, 64, 16)), new Vector4(20, 20, 20, 20), overwrite);
            Save("phone_round32", 128, 128, p => Fill(RoundRect(p, 128, 128, 32)), new Vector4(36, 36, 36, 36), overwrite);
            Save("phone_pill", 64, 64, p => Fill(RoundRect(p, 64, 64, 32)), new Vector4(31, 31, 31, 31), overwrite);
            Save("phone_circle", 64, 64, p => Fill(Circle(p, new Vector2(32, 32), 31)), Vector4.zero, overwrite);
            Save("phone_white", 8, 8, p => Color.white, new Vector4(2, 2, 2, 2), overwrite);
            Save("phone_frame", 192, 192, FramePixel, new Vector4(72, 72, 72, 72), overwrite);
            Save("phone_wallpaper", 32, 256, p =>
            {
                float t = p.y / 256f;
                return Color.Lerp(Hex("1C4F47"), Hex("2E8374"), t) + new Color(.04f, .03f, .0f, 0f) * Mathf.Sin(t * 9f);
            }, Vector4.zero, overwrite);

            Save("phone_star_full", 64, 64, p => Fill(Star(p, 30f, 13f)), Vector4.zero, overwrite);
            Save("phone_star_empty", 64, 64, p => Fill(Mathf.Max(Star(p, 30f, 13f), -Star(p, 23f, 9f))), Vector4.zero, overwrite);
            Save("phone_pin", 64, 64, PinPixel, Vector4.zero, overwrite);
            Save("phone_pin_player", 64, 64, p => Fill(Polygon(p, new[] { V(32, 60), V(52, 8), V(32, 20), V(12, 8) })), Vector4.zero, overwrite);

            Save("phone_icon_back", 64, 64, p => Fill(Stroke(p, 6f, V(40, 12), V(22, 32), V(40, 52))), Vector4.zero, overwrite);
            Save("phone_icon_home", 64, 64, p => Fill(Mathf.Abs(RoundRect(p - V(14, 14), 36, 36, 10)) - 3f), Vector4.zero, overwrite);
            Save("phone_icon_close", 64, 64, p => Fill(Mathf.Min(Stroke(p, 6f, V(18, 18), V(46, 46)), Stroke(p, 6f, V(18, 46), V(46, 18)))), Vector4.zero, overwrite);
            Save("phone_icon_plus", 64, 64, p => Fill(Mathf.Min(Stroke(p, 7f, V(32, 14), V(32, 50)), Stroke(p, 7f, V(14, 32), V(50, 32)))), Vector4.zero, overwrite);
            Save("phone_icon_minus", 64, 64, p => Fill(Stroke(p, 7f, V(14, 32), V(50, 32))), Vector4.zero, overwrite);

            Save("phone_app_jaiyen", 128, 128, p => Fill(Scooter(p / 2f)), Vector4.zero, overwrite);
            Save("phone_app_bank", 128, 128, p => Fill(Bank(p / 2f)), Vector4.zero, overwrite);
            Save("phone_app_messages", 128, 128, p => Fill(Chat(p / 2f)), Vector4.zero, overwrite);
            Save("phone_app_help", 128, 128, p => Fill(Mathf.Min(RoundRect(p / 2f - V(26, 12), 12, 40, 3), RoundRect(p / 2f - V(12, 26), 40, 12, 3))), Vector4.zero, overwrite);
            AssetDatabase.Refresh();
        }

        // ---------------- ภาพแต่ละแบบ ----------------

        private static Color FramePixel(Vector2 p)
        {
            float outer = RoundRect(p, 192, 192, 64);
            float a = Mathf.Clamp01(.5f - outer);
            if (a <= 0f) return Color.clear;
            Color body = Hex("221F1C");
            float rim = Mathf.Abs(outer + 3f);
            body = Color.Lerp(Hex("58504A"), body, Mathf.Clamp01(rim - .5f));
            body.a = a;
            return body;
        }

        private static Color PinPixel(Vector2 p)
        {
            float head = Circle(p, V(32, 40), 19f);
            float tail = Polygon(p, new[] { V(32, 4), V(47, 30), V(17, 30) });
            float shape = Mathf.Min(head, tail);
            float hole = Circle(p, V(32, 40), 7f);
            return Fill(Mathf.Max(shape, -hole));
        }

        private static float Scooter(Vector2 p)
        {
            float wheels = Mathf.Min(Mathf.Abs(Circle(p, V(16, 18), 9f)) - 3f, Mathf.Abs(Circle(p, V(48, 18), 9f)) - 3f);
            float body = Stroke(p, 6f, V(16, 18), V(28, 30), V(46, 30), V(48, 18));
            float neck = Stroke(p, 5f, V(42, 30), V(38, 48), V(48, 50));
            float seat = Stroke(p, 6f, V(18, 36), V(32, 36));
            float box = RoundRect(p - V(6, 34), 14, 14, 3);
            return Mathf.Min(Mathf.Min(wheels, body), Mathf.Min(Mathf.Min(neck, seat), box));
        }

        private static float Bank(Vector2 p)
        {
            float roof = Polygon(p, new[] { V(32, 58), V(58, 42), V(6, 42) });
            float floor = RoundRect(p - V(6, 6), 52, 7, 2);
            float cols = Mathf.Min(Mathf.Min(RoundRect(p - V(12, 15), 7, 23, 1), RoundRect(p - V(28.5f, 15), 7, 23, 1)), RoundRect(p - V(45, 15), 7, 23, 1));
            return Mathf.Min(Mathf.Min(roof, floor), cols);
        }

        private static float Chat(Vector2 p)
        {
            float bubble = RoundRect(p - V(6, 18), 52, 38, 12);
            float tail = Polygon(p, new[] { V(14, 22), V(28, 22), V(10, 6) });
            float body = Mathf.Min(bubble, tail);
            float dots = Mathf.Min(Mathf.Min(Circle(p, V(20, 37), 4f), Circle(p, V(32, 37), 4f)), Circle(p, V(44, 37), 4f));
            return Mathf.Max(body, -dots);
        }

        // ---------------- เรขาคณิต (SDF: ค่าลบ = อยู่ในรูป) ----------------

        private static Vector2 V(float x, float y) => new Vector2(x, y);

        private static Color Fill(float distance) => new Color(1f, 1f, 1f, Mathf.Clamp01(.5f - distance));

        private static float RoundRect(Vector2 p, float w, float h, float r)
        {
            Vector2 half = new Vector2(w, h) * .5f;
            Vector2 q = new Vector2(Mathf.Abs(p.x - half.x), Mathf.Abs(p.y - half.y)) - (half - Vector2.one * r);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        private static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        private static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        private static float Stroke(Vector2 p, float width, params Vector2[] points)
        {
            float d = float.MaxValue;
            for (int i = 1; i < points.Length; i++) d = Mathf.Min(d, Segment(p, points[i - 1], points[i]));
            return d - width * .5f;
        }

        private static float Polygon(Vector2 p, IReadOnlyList<Vector2> v)
        {
            float d = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = v.Count - 1; i < v.Count; j = i++)
            {
                d = Mathf.Min(d, Segment(p, v[j], v[i]));
                if ((v[i].y > p.y) != (v[j].y > p.y) &&
                    p.x < (v[j].x - v[i].x) * (p.y - v[i].y) / (v[j].y - v[i].y) + v[i].x) inside = !inside;
            }
            return inside ? -d : d;
        }

        private static float Star(Vector2 p, float outer, float inner)
        {
            var points = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? outer : inner;
                points[i] = new Vector2(32f + Mathf.Cos(angle) * r, 31f + Mathf.Sin(angle) * r);
            }
            return Polygon(p, points);
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        // ---------------- บันทึก + ตั้งค่า import ----------------

        private static void Save(string name, int width, int height, Func<Vector2, Color> pixel, Vector4 border, bool overwrite)
        {
            string path = Dir + name + ".png";
            if (File.Exists(path) && !overwrite) return;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var colors = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                // สุ่มตัวอย่าง 4 จุดต่อพิกเซล ให้ขอบเนียน
                Color sum = Color.clear;
                for (int s = 0; s < 4; s++)
                    sum += pixel(new Vector2(x + .25f + (s % 2) * .5f, y + .25f + (s / 2) * .5f));
                colors[y * width + x] = sum / 4f;
            }
            texture.SetPixels(colors);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        public static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Dir + name + ".png");
    }
}
