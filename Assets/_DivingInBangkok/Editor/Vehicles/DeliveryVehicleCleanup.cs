using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DivingInBangkok.EditorTools
{
    // Authoring operation only. The running game never reconstructs its vehicle or UI.
    public static class DeliveryVehicleCleanup
    {
        private const string TaxiPath = "Assets/_DivingInBangkok/Prefabs/Vehicles/PlayerTaxi.prefab";
        private const string Materials = "Assets/_DivingInBangkok/Models/Vehicles/DeliveryMan/Integration";

        [MenuItem("Diving in Bangkok/Vehicles/Remove legacy vehicle visuals and fit cockpit")]
        public static void CleanAndFit()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var root = PrefabUtility.LoadPrefabContents(TaxiPath);
            try
            {
                if (!root.transform.Find("VisualModel/Vehicle_RHD")) throw new InvalidOperationException("Integrate the supplied model before removing placeholder visuals.");
                int removed = Apply(root);
                PrefabUtility.SaveAsPrefabAsset(root, TaxiPath);
                AssetDatabase.SaveAssets();
                Debug.Log("Removed " + removed + " legacy vehicle objects; retained existing gameplay, displays and cameras.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static int Apply(GameObject root)
        {
            var cockpit = new SerializedObject(root.GetComponent<TaxiCockpit>());
            cockpit.FindProperty("gearLever").objectReferenceValue = null;
            cockpit.FindProperty("ignitionSwitch").objectReferenceValue = null;
            cockpit.ApplyModifiedPropertiesWithoutUndo();
            var obsolete = new List<GameObject>();
            foreach (var name in new[] { "Body and Interior", "Wheel Visuals", "Instrument Housing Base", "Mirrors" })
            {
                var t = root.transform.Find(name);
                if (t) obsolete.Add(t.gameObject);
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Left Headlight Housing" || t.name == "Right Headlight Housing" ||
                    t.name == "Housing" && t.parent && t.parent.GetComponent<VehicleMirror>()) obsolete.Add(t.gameObject);
            }
            // Catch unexpected scene-authoring dependencies before removing any hierarchy.
            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!behaviour || obsolete.Any(go => behaviour.transform.IsChildOf(go.transform))) continue;
                var iterator = new SerializedObject(behaviour).GetIterator();
                while (iterator.NextVisible(true))
                {
                    if (iterator.propertyType != SerializedPropertyType.ObjectReference) continue;
                    var component = iterator.objectReferenceValue as Component;
                    var gameObject = iterator.objectReferenceValue as GameObject;
                    var t = component ? component.transform : gameObject ? gameObject.transform : null;
                    if (t && obsolete.Any(go => t.IsChildOf(go.transform)))
                        throw new InvalidOperationException("Legacy visual still referenced: " + behaviour.GetType().Name + "." + iterator.propertyPath);
                }
            }
            int count = 0;
            foreach (var go in obsolete)
            {
                count += go.GetComponentsInChildren<Transform>(true).Length;
                UnityEngine.Object.DestroyImmediate(go);
            }

            var cluster = root.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Instrument Cluster");
            FitInstrumentCluster((RectTransform)cluster);
            var display = root.GetComponentInChildren<CenterDisplayController>(true).transform;
            display.localPosition = new Vector3(.10f, .56f, .60f);
            display.localScale = Vector3.one * .68f;
            // uGUI faces local -Z. Aim its front at the seated driver, retaining an upright screen.
            var eye = root.transform.Find("Seated Driver View");
            display.rotation = Quaternion.LookRotation(display.position - eye.position, root.transform.up);
            var bezel = display.Find("Screen Bezel");
            if (bezel) { bezel.localPosition = new Vector3(0,0,.010f); bezel.localScale = new Vector3(.456f,.276f,.014f); }

            var model = root.transform.Find("VisualModel/Vehicle_RHD");
            // The supplied steering rim is very small relative to the fitted cabin. Adjust only its visual scale.
            var steering = model.Find("Steering");
            if (steering) steering.localScale = Vector3.one * 1.35f;
            cockpit.Update();
            // Imported FBX axes differ from vehicle axes. Rim plane fit excludes the long column.
            cockpit.FindProperty("steeringAxis").vector3Value = new Vector3(.000149188f, -.966644345f, -.256122409f);
            cockpit.FindProperty("steeringPivot").vector3Value = new Vector3(-.0000106474f, .0117964296f, .009941095f);
            cockpit.ApplyModifiedPropertiesWithoutUndo();
            var audio = root.transform.Find("Vehicle Audio Placeholder");
            if (audio) audio.name = "Vehicle Engine Audio";

            var lens = AssetDatabase.LoadAssetAtPath<Material>(Materials + "/FittedIndicatorLens.mat");
            if (!lens)
            {
                lens = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "FittedIndicatorLens" };
                lens.SetColor("_BaseColor", new Color(3f,1.0f,.015f)); lens.SetFloat("_Cull",0);
                AssetDatabase.CreateAsset(lens, Materials + "/FittedIndicatorLens.mat");
            }
            Mesh quad;
            var temporary = GameObject.CreatePrimitive(PrimitiveType.Quad);
            try { quad = temporary.GetComponent<MeshFilter>().sharedMesh; }
            finally { UnityEngine.Object.DestroyImmediate(temporary); }
            cockpit.Update();
            foreach (string side in new[] { "leftIndicators", "rightIndicators" })
            {
                var lamps = cockpit.FindProperty(side);
                for (int i = 0; i < lamps.arraySize; i++)
                {
                    var go = (GameObject)lamps.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (!go) continue;
                    var front = go.name.Contains("Front"); float sign = side == "leftIndicators" ? -1 : 1;
                    go.transform.localPosition = new Vector3(sign * (front ? .82f : .85f), front ? .37f : .39f, front ? 2.12f : -2.11f);
                    go.transform.localRotation = Quaternion.Euler(0,front ? 180 : 0,0);
                    go.transform.localScale = new Vector3(.065f,.035f,1);
                    go.GetComponent<MeshFilter>().sharedMesh = quad;
                    go.GetComponent<MeshRenderer>().sharedMaterial = lens;
                    var light = go.GetComponent<Light>(); if (!light) light = go.AddComponent<Light>();
                    light.type = LightType.Point; light.color = new Color(1,.36f,.005f); light.intensity = .7f; light.range = .65f;
                    light.shadows = LightShadows.None;
                }
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Reverse Lens ")) t.localPosition = new Vector3(t.localPosition.x,t.localPosition.y,-2.11f);
            FitMirror(root, model.Find("Door_FL"), "Material.003", "Left Side Mirror", 194f);
            FitMirror(root, model.Find("Door_FR"), "Material.003", "Right Side Mirror", 166f);
            FitMirror(root, model.Find("InteriorMirror"), "Material.008", "Interior Rearview Mirror", 180f);
            AnalogInstrumentAuthoring.EnsureZoom(root);
            return count;
        }

        private static void FitInstrumentCluster(RectTransform cluster)
        {
            // Measured recess: x .36388..81489, y .55488..63870, z .66846..66880.
            // Keep a rectangular insert inside its narrower top and behind the original lip.
            cluster.localPosition = new Vector3(.5895f, .5967f, .6660f);
            cluster.localRotation = Quaternion.Euler(.23f, 0, 0);
            cluster.localScale = Vector3.one * .00033f;
            cluster.sizeDelta = new Vector2(1000, 230);
            ((RectTransform)cluster.Find("Black Housing")).sizeDelta = cluster.sizeDelta;
            Layout(cluster, "km/h Dial", new Vector2(-250, 0), .8f);
            Layout(cluster, "x1000 RPM Dial", new Vector2(250, 0), .8f);
            Layout(cluster, "FUEL Dial", new Vector2(-430, -12), .7f);
            Layout(cluster, "TEMP Dial", new Vector2(430, -12), .7f);
            Layout(cluster, "Digital Readout", new Vector2(0, -15), .5f);
            string[] lamps = { "< Indicator", "> Indicator", "HAZ Indicator", "HIGH Indicator", "BRAKE Indicator", "FUEL Indicator", "ENG Indicator" };
            for (int i = 0; i < lamps.Length; i++) Layout(cluster, lamps[i], new Vector2((i - 3) * 88, 94), .7f);
            AnalogInstrumentAuthoring.FitStatusIcons(cluster);
        }

        private static void Layout(Transform parent, string name, Vector2 position, float scale)
        {
            // Names such as km/h are literal names, not hierarchy paths.
            var rect = parent.GetComponentsInChildren<RectTransform>(true).Single(t => t.parent == parent && t.name == name);
            rect.anchoredPosition = position;
            rect.localScale = Vector3.one * scale;
        }

        private static void FitMirror(GameObject root, Transform meshTransform, string materialName, string mirrorName, float viewYaw)
        {
            // Read the actual glass submesh; source FBX stays linked and unmodified.
            var mesh = meshTransform.GetComponent<MeshFilter>().sharedMesh;
            var materials = meshTransform.GetComponent<MeshRenderer>().sharedMaterials;
            int slot = Array.FindIndex(materials, m => m.name == materialName);
            if (slot < 0) throw new InvalidOperationException("Missing mirror glass material: " + mirrorName);
            var indices = mesh.GetTriangles(slot);
            var vertices = mesh.vertices;
            var points = indices.Distinct().Select(i => meshTransform.TransformPoint(vertices[i])).ToArray();
            Vector3 normal = Vector3.zero;
            for (int i = 0; i < indices.Length; i += 3)
            {
                var a = meshTransform.TransformPoint(vertices[indices[i]]);
                var b = meshTransform.TransformPoint(vertices[indices[i + 1]]);
                var c = meshTransform.TransformPoint(vertices[indices[i + 2]]);
                normal += Vector3.Cross(b - a, c - a);
            }
            normal.Normalize();
            Quaternion rotation = Quaternion.LookRotation(-normal, root.transform.up);
            var inverse = Quaternion.Inverse(rotation);
            var projected = points.Select(p => inverse * p).ToArray();
            var min = projected.Aggregate(Vector3.Min);
            var max = projected.Aggregate(Vector3.Max);
            Vector3 center = rotation * ((min + max) * .5f);
            float width = max.x - min.x - .0025f;
            float height = max.y - min.y - .0025f;
            var mirror = root.GetComponentsInChildren<VehicleMirror>(true).Single(m => m.name == mirrorName);
            var serialized = new SerializedObject(mirror);
            var surface = (UnityEngine.UI.RawImage)serialized.FindProperty("mirrorSurface").objectReferenceValue;
            mirror.transform.position = center;
            surface.transform.SetPositionAndRotation(center + normal * .0015f, rotation);
            surface.rectTransform.sizeDelta = new Vector2(320, 320 * height / width);
            var parentScale = surface.transform.parent.lossyScale;
            surface.transform.localScale = new Vector3(width / 320 / parentScale.x, width / 320 / parentScale.y, 1);
            surface.raycastTarget = false;
            serialized.FindProperty("resolution").vector2IntValue = new Vector2Int(320, Mathf.RoundToInt(320 * height / width));
            var orientation = (Transform)serialized.FindProperty("viewOrientation").objectReferenceValue;
            // Mount the existing feed origin to its real mirror, including door movement.
            orientation.SetParent(mirror.transform, true);
            orientation.SetPositionAndRotation(center + normal * .02f, root.transform.rotation * Quaternion.Euler(5, viewYaw, 0));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
