using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    /// <summary>
    /// แผนที่เมืองในมือถือ (ทิศเหนืออยู่บน) วาดเส้นถนนจาก RoadGraph + เส้นทาง GPS + หมุด (ผู้เล่น จุดหมาย ปั๊ม อู่)
    /// หมุดเป็นรูป PNG จาก Skin พื้นหลังแผนที่ใช้รูป MapBackground
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PhoneCityMap : MaskableGraphic
    {
        [System.Serializable]
        public sealed class Pin
        {
            public Transform target;
            public PhoneSkin.Slot icon = PhoneSkin.Slot.PinFuel;
        }

        [Header("อ้างอิง (เว้นว่าง = หาเอง)")]
        [SerializeField] private RoadGraph graph;
        [SerializeField] private GpsNavigator gps;
        [Header("หมุด")]
        [SerializeField, Tooltip("ที่วางหมุด (อยู่เหนือแผนที่)")] private RectTransform pinLayer;
        [SerializeField, Tooltip("หมุดต้นแบบ (ปิดไว้)")] private Image pinTemplate;
        [SerializeField, Min(8f)] private float pinSize = 34f;
        [SerializeField, Tooltip("หมุดเพิ่มเอง")] private List<Pin> extraPins = new List<Pin>();
        [SerializeField, Tooltip("ใส่หมุดปั๊มน้ำมันและอู่ให้อัตโนมัติ")] private bool autoServicePins = true;
        [Header("รูปแผนที่เมือง (PNG มุมบน) - ใช้เมนู Tools > Gear Life > Phone > 4. Bake City Map")]
        [SerializeField, Tooltip("Image ลูกของแผนที่ ใส่รูปเมืองมุมบน")] private Image cityImage;
        [SerializeField, Tooltip("พิกัดโลก (x,z) มุมล่างซ้ายของรูป")] private Vector2 imageWorldMin;
        [SerializeField, Tooltip("พิกัดโลก (x,z) มุมบนขวาของรูป")] private Vector2 imageWorldMax;

        [Header("ซูม (เมตรที่เห็นตามความกว้างแผนที่)")]
        [SerializeField, Min(20f)] private float metersAcross = 450f;
        [SerializeField, Min(20f)] private float minMeters = 150f;
        [SerializeField, Min(20f)] private float maxMeters = 3000f;
        [SerializeField, Min(1.1f)] private float zoomStep = 1.6f;
        [Header("เส้น")]
        [SerializeField, Min(1f)] private float roadWidth = 5f;
        [SerializeField, Min(1f)] private float routeWidth = 8f;
        [SerializeField] private Color roadColor = new Color(.86f, .82f, .74f);
        [SerializeField] private Color routeColor = new Color(.18f, .51f, .45f);

        private readonly List<Pin> pins = new List<Pin>();
        private readonly List<Image> pinImages = new List<Image>();
        private Image playerPin, targetPin;
        private PhoneSkin skin;
        private Vector3 center;
        private bool ready;

        public float MetersAcross => metersAcross;

        public void Setup(PhoneSkin phoneSkin)
        {
            skin = phoneSkin;
            if (skin)
            {
                roadColor = skin.MapRoad;
                routeColor = skin.MapRoute;
            }
            if (ready) return;
            ready = true;
            if (!graph) graph = FindFirstObjectByType<RoadGraph>();
            if (!gps) gps = FindFirstObjectByType<GpsNavigator>();
            pins.AddRange(extraPins);
            if (autoServicePins)
            {
                foreach (var gas in FindObjectsByType<GasStationManager>(FindObjectsSortMode.None))
                    if (gas.Bay) pins.Add(new Pin { target = gas.Bay.transform, icon = PhoneSkin.Slot.PinFuel });
                foreach (var garage in FindObjectsByType<RepairGarageManager>(FindObjectsSortMode.None))
                    if (garage.Bay) pins.Add(new Pin { target = garage.Bay.transform, icon = PhoneSkin.Slot.PinGarage });
            }
            if (pinTemplate)
            {
                pinTemplate.gameObject.SetActive(false);
                foreach (var pin in pins) pinImages.Add(MakePin(pin.icon));
                targetPin = MakePin(PhoneSkin.Slot.PinTarget);
                playerPin = MakePin(PhoneSkin.Slot.PinPlayer);
            }
        }

        private Image MakePin(PhoneSkin.Slot slot)
        {
            var image = Instantiate(pinTemplate, pinLayer ? pinLayer : rectTransform);
            image.name = "Pin " + slot;
            image.rectTransform.sizeDelta = Vector2.one * pinSize;
            var part = image.GetComponent<PhoneSkinImage>();
            if (!part) part = image.gameObject.AddComponent<PhoneSkinImage>();
            part.SetSlot(slot, skin);
            image.gameObject.SetActive(true);
            return image;
        }

        public void Zoom(int direction)
        {
            metersAcross = Mathf.Clamp(direction > 0 ? metersAcross / zoomStep : metersAcross * zoomStep, minMeters, maxMeters);
            SetVerticesDirty();
        }

        public void Refresh(Transform player)
        {
            if (player) center = player.position;
            SetVerticesDirty();
            Rect rect = rectTransform.rect;
            PlaceCityImage(rect);
            for (int i = 0; i < pins.Count && i < pinImages.Count; i++)
                Place(pinImages[i], pins[i].target ? pins[i].target.position : (Vector3?)null, rect, true);
            Place(targetPin, gps && gps.Destination ? gps.Destination.position : (Vector3?)null, rect, true);
            Place(playerPin, player ? player.position : (Vector3?)null, rect, false);
            if (playerPin && player) playerPin.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -player.eulerAngles.y);
            if (playerPin) playerPin.transform.SetAsLastSibling();
        }

        public void SetCityImage(Sprite sprite, Vector2 worldMin, Vector2 worldMax)
        {
            if (cityImage) cityImage.sprite = sprite;
            imageWorldMin = worldMin;
            imageWorldMax = worldMax;
        }

        private void PlaceCityImage(Rect rect)
        {
            if (!cityImage) return;
            bool show = cityImage.sprite && imageWorldMax.x > imageWorldMin.x && imageWorldMax.y > imageWorldMin.y;
            if (cityImage.gameObject.activeSelf != show) cityImage.gameObject.SetActive(show);
            if (!show) return;
            float scale = rect.width / Mathf.Max(1f, metersAcross);
            var rt = cityImage.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            rt.pivot = new Vector2(.5f, .5f);
            Vector2 mid = (imageWorldMin + imageWorldMax) * .5f;
            rt.anchoredPosition = new Vector2(mid.x - center.x, mid.y - center.z) * scale + (rect.center - Vector2.zero);
            rt.sizeDelta = (imageWorldMax - imageWorldMin) * scale;
        }

        private void Place(Image pin, Vector3? world, Rect rect, bool clampToEdge)
        {
            if (!pin) return;
            if (!world.HasValue)
            {
                if (pin.gameObject.activeSelf) pin.gameObject.SetActive(false);
                return;
            }
            Vector2 p = Project(world.Value, rect);
            bool inside = rect.Contains(p);
            if (!inside && clampToEdge)
            {
                float m = pinSize * .5f;
                p = new Vector2(Mathf.Clamp(p.x, rect.xMin + m, rect.xMax - m), Mathf.Clamp(p.y, rect.yMin + m, rect.yMax - m));
                inside = true;
            }
            if (pin.gameObject.activeSelf != inside) pin.gameObject.SetActive(inside);
            if (!inside) return;
            Vector3 worldPoint = rectTransform.TransformPoint(p);
            pin.rectTransform.position = worldPoint;
        }

        private Vector2 Project(Vector3 world, Rect rect)
        {
            float scale = rect.width / Mathf.Max(1f, metersAcross);
            return rect.center + new Vector2(world.x - center.x, world.z - center.z) * scale;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!graph || graph.Edges == null) return;
            Rect rect = rectTransform.rect;
            foreach (var edge in graph.Edges)
                if (edge != null && edge.Points != null) DrawPath(mesh, edge.Points, rect, roadWidth, roadColor);
            if (gps && gps.Destination && gps.Route != null && gps.Route.Count > 1)
                DrawPath(mesh, gps.Route, rect, routeWidth, routeColor);
        }

        private void DrawPath(VertexHelper mesh, IReadOnlyList<Vector3> points, Rect rect, float width, Color tint)
        {
            for (int i = 1; i < points.Count; i++)
            {
                Vector2 a = Project(points[i - 1], rect);
                Vector2 b = Project(points[i], rect);
                if (Mathf.Max(a.x, b.x) < rect.xMin || Mathf.Min(a.x, b.x) > rect.xMax ||
                    Mathf.Max(a.y, b.y) < rect.yMin || Mathf.Min(a.y, b.y) > rect.yMax) continue;
                Vector2 delta = b - a;
                if (delta.sqrMagnitude < .001f) continue;
                Vector2 side = new Vector2(-delta.y, delta.x).normalized * (width * .5f);
                Vector2 cap = delta.normalized * (width * .5f);
                int v = mesh.currentVertCount;
                mesh.AddVert(a - cap + side, tint, Vector2.zero);
                mesh.AddVert(b + cap + side, tint, Vector2.zero);
                mesh.AddVert(b + cap - side, tint, Vector2.zero);
                mesh.AddVert(a - cap - side, tint, Vector2.zero);
                mesh.AddTriangle(v, v + 1, v + 2);
                mesh.AddTriangle(v, v + 2, v + 3);
            }
        }
    }
}
