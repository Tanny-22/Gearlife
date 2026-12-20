using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DivingInBangkok.EditorTools
{
    /// <summary>
    /// ตั้งค่าระบบงานรับส่งผู้โดยสารใหม่ในฉากที่เปิดอยู่ (ใช้กับเมือง CityKit)
    /// เมนู: Gear Life > Jobs
    /// </summary>
    public static class PassengerJobSetup
    {
        private static readonly string[,] Names =
        {
            { "ร้านกาแฟหัวมุม", "Corner Café" }, { "คอนโดริมถนน", "Roadside Condo" }, { "ตลาดสด", "Fresh Market" },
            { "โรงเรียน", "School" }, { "คลินิก", "Clinic" }, { "ร้านข้าวมันไก่", "Chicken Rice Shop" },
            { "ป้ายรถเมล์", "Bus Stop" }, { "ห้างสรรพสินค้า", "Shopping Mall" }, { "อาคารสำนักงาน", "Office Tower" },
            { "โรงแรม", "Hotel" }, { "ร้านสะดวกซื้อ", "Convenience Store" }, { "วัด", "Temple" },
            { "สถานีรถไฟฟ้า", "Skytrain Station" }, { "หอพัก", "Dormitory" }, { "ร้านนวด", "Massage Shop" },
            { "ธนาคาร", "Bank" }, { "ร้านหมูกระทะ", "BBQ Restaurant" }, { "สวนสาธารณะ", "Public Park" },
        };

        [MenuItem("Gear Life/Jobs/1. Setup Road Network (CityKit)")]
        public static void SetupRoadNetwork()
        {
            var roads = Object.FindFirstObjectByType<CityRoadBuilder>();
            if (!roads) { Debug.LogError("ไม่พบ CityRoadBuilder ในฉาก"); return; }
            var systems = GameObject.Find("_Systems");
            var go = systems ? systems.transform.Find("Road Network")?.gameObject : null;
            if (!go)
            {
                go = new GameObject("Road Network");
                if (systems) go.transform.SetParent(systems.transform, false);
                Undo.RegisterCreatedObjectUndo(go, "Road Network");
            }
            var graph = go.GetComponent<RoadGraph>(); if (!graph) graph = go.AddComponent<RoadGraph>();
            Set(graph, "roadSource", roads);

            foreach (var gps in Object.FindObjectsByType<GpsNavigator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Set(gps, "graph", graph);
                Set(gps, "roadSnapDistance", 10f);
            }
            foreach (var police in Object.FindObjectsByType<PoliceManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Set(police, "graph", graph);
            foreach (var map in Object.FindObjectsByType<PhoneCityMap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Set(map, "graph", graph);
            Dirty();
            Debug.Log("ตั้งค่า Road Network จากถนน CityKit แล้ว", go);
        }

        [MenuItem("Gear Life/Jobs/2. Create Passenger Stops (CityKit)")]
        public static void CreateStops() => CreateStops(16, 150f);

        public static int CreateStops(int count, float spacing)
        {
            var builder = Object.FindFirstObjectByType<CityRoadBuilder>();
            if (!builder) { Debug.LogError("ไม่พบ CityRoadBuilder ในฉาก"); return 0; }
            var gameplay = GameObject.Find("_Gameplay");
            var old = gameplay ? gameplay.transform.Find("Passenger Stops") : null;
            if (old) Undo.DestroyObjectImmediate(old.gameObject);
            var root = new GameObject("Passenger Stops");
            if (gameplay) root.transform.SetParent(gameplay.transform, false);
            Undo.RegisterCreatedObjectUndo(root, "Passenger Stops");
            Physics.SyncTransforms();

            var placed = new List<Vector3>();
            Transform t = builder.transform;
            int made = 0;
            // เดินถนนแบบกระโดด ให้จุดกระจายทั่วเมือง
            int n = builder.roads.Count;
            for (int pass = 0; pass < 3 && made < count; pass++)
            for (int k = 0; k < n && made < count; k++)
            {
                var road = builder.roads[(k * 37 + pass * 11) % n];
                if (road == null || road.points == null || road.points.Length < 4) continue;
                bool bridge = false;
                foreach (var p in road.points) if (p.y > .05f) { bridge = true; break; }
                if (bridge) continue;

                var pts = new List<Vector3>();
                foreach (var p in road.points) pts.Add(t.TransformPoint(p));
                float length = 0f;
                for (int i = 1; i < pts.Count; i++) length += Vector3.Distance(pts[i - 1], pts[i]);
                if (length < 50f) continue;
                Mid(pts, length * .5f, out Vector3 center, out Vector3 tangent);
                bool tooClose = false;
                foreach (var q in placed) if ((q - center).sqrMagnitude < spacing * spacing) { tooClose = true; break; }
                if (tooClose) continue;

                Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
                // ไทยขับชิดซ้าย: ลองฝั่งซ้ายของทิศถนนก่อน แล้วค่อยฝั่งขวา
                for (int side = -1; side <= 1; side += 2)
                {
                    float hw = road.halfWidth;
                    Vector3 park = center + right * side * Mathf.Max(1.5f, hw - 2f) + Vector3.up * builder.roadHeight;
                    Vector3 stand = center + right * side * (hw + 1.1f) + Vector3.up * (builder.roadHeight + builder.curbHeight);
                    if (Physics.CheckSphere(stand + Vector3.up * 1.1f, .45f, ~0, QueryTriggerInteraction.Ignore)) continue;

                    int index = made % Names.GetLength(0);
                    string suffix = made >= Names.GetLength(0) ? $" {made / Names.GetLength(0) + 1}" : "";
                    var stopGo = new GameObject($"Stop {made + 1:00} - {Names[index, 1]}{suffix}");
                    stopGo.transform.SetParent(root.transform, false);
                    stopGo.transform.position = park;
                    stopGo.transform.rotation = Quaternion.LookRotation(tangent * -side, Vector3.up);
                    var anchor = new GameObject("Passenger Anchor").transform;
                    anchor.SetParent(stopGo.transform, false);
                    anchor.position = stand;
                    var stop = stopGo.AddComponent<JobStop>();
                    stop.Configure(Names[index, 0] + suffix, Names[index, 1] + suffix, anchor, Mathf.Max(6f, hw + 1f));
                    placed.Add(center);
                    made++;
                    break;
                }
            }
            Dirty();
            Debug.Log($"สร้างจุดรับส่ง {made} จุด", root);
            return made;
        }

        [MenuItem("Gear Life/Jobs/3. Setup Passenger Job Manager")]
        public static void SetupManager()
        {
            var systems = GameObject.Find("_Systems");
            var go = systems ? systems.transform.Find("Passenger Jobs")?.gameObject : null;
            if (!go)
            {
                go = new GameObject("Passenger Jobs");
                if (systems) go.transform.SetParent(systems.transform, false);
                Undo.RegisterCreatedObjectUndo(go, "Passenger Jobs");
            }
            var manager = go.GetComponent<PassengerJobManager>(); if (!manager) manager = go.AddComponent<PassengerJobManager>();
            var score = go.GetComponent<DrivingScore>(); if (!score) score = go.AddComponent<DrivingScore>();
            var taxi = Object.FindFirstObjectByType<TaxiPowertrain>();
            var graph = GameObject.Find("_Systems/Road Network")?.GetComponent<RoadGraph>();
            Set(manager, "taxi", taxi);
            Set(manager, "graph", graph);
            Set(manager, "gps", Object.FindFirstObjectByType<GpsNavigator>());
            Set(manager, "wallet", Object.FindFirstObjectByType<Wallet>());
            Set(manager, "score", score);
            Set(manager, "rating", Object.FindFirstObjectByType<DriverRating>());
            Set(score, "taxi", taxi);
            Set(score, "incidents", Object.FindFirstObjectByType<IncidentManager>());

            // ใช้ผู้โดยสาร ประตู ของระบบแท็กซี่เก่า แล้วปิดระบบเก่า
            var old = Object.FindFirstObjectByType<MissionManager>(FindObjectsInactive.Include);
            if (old)
            {
                var so = new SerializedObject(old);
                Set(manager, "passenger", so.FindProperty("passenger").objectReferenceValue);
                Set(manager, "doors", so.FindProperty("vehicleDoors").objectReferenceValue);
                Set(manager, "passengerDoor", so.FindProperty("passengerDoor").objectReferenceValue);
                Undo.RecordObject(old.gameObject, "Disable old taxi");
                old.gameObject.SetActive(false);
            }
            var oldJobs = Object.FindFirstObjectByType<DriverJobManager>(FindObjectsInactive.Include);
            if (oldJobs) { Undo.RecordObject(oldJobs.gameObject, "Disable old jobs"); oldJobs.gameObject.SetActive(false); }

            var stopsRoot = GameObject.Find("_Gameplay/Passenger Stops");
            var list = new SerializedObject(manager).FindProperty("stops");
            var found = stopsRoot ? stopsRoot.GetComponentsInChildren<JobStop>(true) : new JobStop[0];
            var mso = list.serializedObject;
            list.arraySize = found.Length;
            for (int i = 0; i < found.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = found[i];
            mso.ApplyModifiedProperties();
            Dirty();
            Debug.Log($"ตั้งค่า Passenger Jobs แล้ว ({found.Length} จุด) และปิดระบบแท็กซี่เก่า", go);
        }

        private static void Mid(List<Vector3> pts, float at, out Vector3 point, out Vector3 tangent)
        {
            float walked = 0f;
            for (int i = 1; i < pts.Count; i++)
            {
                float seg = Vector3.Distance(pts[i - 1], pts[i]);
                if (walked + seg >= at)
                {
                    point = Vector3.Lerp(pts[i - 1], pts[i], (at - walked) / Mathf.Max(.001f, seg));
                    tangent = pts[i] - pts[i - 1];
                    tangent.y = 0f;
                    tangent.Normalize();
                    point.y = 0f;
                    return;
                }
                walked += seg;
            }
            point = pts[pts.Count - 1];
            tangent = Vector3.forward;
        }

        [MenuItem("Gear Life/Jobs/4. Add Seated Passenger + Comfort Bar + GPS Look")]
        public static void SetupExtras()
        {
            var manager = Object.FindFirstObjectByType<PassengerJobManager>(FindObjectsInactive.Include);
            var taxi = Object.FindFirstObjectByType<TaxiPowertrain>(FindObjectsInactive.Include);
            if (!manager || !taxi) { Debug.LogError("ไม่พบ Passenger Job Manager หรือรถแท็กซี่ ให้ทำขั้น 3 ก่อน"); return; }

            // ผู้โดยสารนั่งเบาะหลังซ้าย (ตัวแทนแบบรูปทรงง่าย ๆ เปลี่ยนเป็นโมเดลจริงได้ภายหลัง)
            Transform old = taxi.transform.Find("Seated Passenger");
            if (old) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("Seated Passenger").transform;
            root.SetParent(taxi.transform, false);
            root.localPosition = new Vector3(-.45f, .2f, -.8f);
            var shirt = new Color(.27f, .45f, .72f);
            Part(root, PrimitiveType.Capsule, "Body", new Vector3(0f, .3f, 0f), new Vector3(.4f, .24f, .28f), shirt);
            Part(root, PrimitiveType.Cube, "Legs", new Vector3(0f, .1f, .22f), new Vector3(.34f, .13f, .42f), new Color(.2f, .22f, .28f));
            var head = Part(root, PrimitiveType.Sphere, "Head", new Vector3(0f, .58f, .02f), Vector3.one * .21f, new Color(.87f, .68f, .52f));
            root.gameObject.SetActive(false);
            Set(manager, "seatedPassenger", root.gameObject);

            var cam = Object.FindFirstObjectByType<TaxiCameraController>(FindObjectsInactive.Include);
            if (cam) Set(cam, "backSeatTarget", head.transform);

            // แถบความสบายบนจอ
            var hud = Object.FindFirstObjectByType<ObjectiveHud>(FindObjectsInactive.Include);
            if (hud && !hud.GetComponent<ComfortMeterHud>()) hud.gameObject.AddComponent<ComfortMeterHud>();

            // เส้นถนนบนจอ GPS ให้ชัดขึ้น
            foreach (var map in Object.FindObjectsByType<GpsMapGraphic>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(map);
                so.FindProperty("roadColor").colorValue = new Color(.45f, .52f, .58f);
                so.FindProperty("roadWidth").floatValue = 6f;
                so.FindProperty("routeWidth").floatValue = 9f;
                so.ApplyModifiedProperties();
            }
            Dirty();
            Debug.Log("เพิ่มผู้โดยสารเบาะหลัง แถบความสบาย และปรับจอ GPS แล้ว อย่าลืมเซฟฉาก");
        }

        private static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader) renderer.sharedMaterial = new Material(shader) { color = color, name = name + " (Seated Passenger)" };
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"{target.GetType().Name} ไม่มีช่อง {field}"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }

        private static void Set(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) return;
            p.floatValue = value;
            so.ApplyModifiedProperties();
        }

        private static void Dirty() => EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }
}
