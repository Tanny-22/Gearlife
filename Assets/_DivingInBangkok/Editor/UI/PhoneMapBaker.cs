using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace DivingInBangkok.EditorTools
{
    /// <summary>
    /// ถ่ายรูปเมืองจากมุมบน (กล้องในเครื่อง ไม่ใช่ AI) แล้วใส่เป็นพื้นหลังแผนที่ในแอป Jaiyen
    /// เปิดฉากที่ต้องการก่อน แล้วกด Tools > Gear Life > Phone > 4. Bake City Map
    /// </summary>
    public static class PhoneMapBaker
    {
        private const int Size = 2048;
        private const float MaxObjectSize = 1500f; // ข้ามของใหญ่มาก เช่น ท้องฟ้า

        [MenuItem("Tools/Gear Life/Phone/4. Bake City Map (top-down PNG of open scene)")]
        public static void Bake()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!TryGetBounds(out Bounds bounds))
            {
                Debug.LogWarning("Bake City Map: no renderers found in the open scene.");
                return;
            }
            float half = Mathf.Max(bounds.extents.x, bounds.extents.z) + 10f;
            Vector2 worldMin = new Vector2(bounds.center.x - half, bounds.center.z - half);
            Vector2 worldMax = new Vector2(bounds.center.x + half, bounds.center.z + half);

            var go = new GameObject("City Map Bake Camera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = half;
            cam.aspect = 1f;
            cam.transform.position = new Vector3(bounds.center.x, bounds.max.y + 50f, bounds.center.z);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // ทิศเหนือ (+Z) อยู่บน
            cam.nearClipPlane = 1f;
            cam.farClipPlane = bounds.size.y + 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.92f, .89f, .82f, 1f);
            cam.cullingMask = ~(1 << 5); // ไม่เอา UI

            var rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            try
            {
                cam.Render();
                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(Size, Size, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;

                string path = PhoneArtGenerator.Dir + "city_map_" + scene.name + ".png";
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = Size;
                importer.SaveAndReimport();
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);

                int count = 0;
                foreach (var map in Object.FindObjectsByType<PhoneCityMap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var so = new SerializedObject(map);
                    var image = so.FindProperty("cityImage").objectReferenceValue as Image;
                    if (!image)
                    {
                        Debug.LogWarning("Bake City Map: " + map.name + " has no City Image. Rebuild the phone prefab (menu 2) first.");
                        continue;
                    }
                    so.FindProperty("imageWorldMin").vector2Value = worldMin;
                    so.FindProperty("imageWorldMax").vector2Value = worldMax;
                    so.ApplyModifiedProperties();
                    Undo.RecordObject(image, "Bake City Map");
                    image.sprite = sprite;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(image);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(map);
                    count++;
                }
                EditorSceneManager.MarkSceneDirty(scene);
                Debug.Log($"Bake City Map: saved {path}, area {worldMin} to {worldMax}, set on {count} phone map(s). Save the scene.");
            }
            finally
            {
                RenderSettings.fog = fog;
                cam.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(go);
            }
        }

        private static bool TryGetBounds(out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r.gameObject.layer == 5) continue;
                var b = r.bounds;
                if (b.size.x > MaxObjectSize || b.size.z > MaxObjectSize) continue;
                if (!any) { bounds = b; any = true; }
                else bounds.Encapsulate(b);
            }
            return any;
        }
    }
}
