using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;

namespace DivingInBangkok.EditorTools
{
    public static class DeliveryVehicleIntegrator
    {
        private const string ModelFolder = "Assets/_DivingInBangkok/Models/Vehicles/DeliveryMan";
        private const string TaxiPath = "Assets/_DivingInBangkok/Prefabs/Vehicles/PlayerTaxi.prefab";
        private const string Generated = ModelFolder + "/Integration";
        private static void Ref(UnityEngine.Object target, string name, UnityEngine.Object value)
        { var so = new SerializedObject(target); so.FindProperty(name).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Value(UnityEngine.Object target, string name, Vector3 value)
        { var so = new SerializedObject(target); so.FindProperty(name).vector3Value = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        private static Transform Child(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);
        private static void ArrayRef(UnityEngine.Object target, string name, UnityEngine.Object[] values)
        {
            var so = new SerializedObject(target); var p = so.FindProperty(name); p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static Material MaterialFor(Material source)
        {
            string path = Generated + "/" + source.name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("URP Lit shader is missing.");
            material = new Material(shader) { name = source.name };
            Color color = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.color;
            bool glass = source.name == "Material.009" || source.name == "Material.016";
            color.a = glass ? .20f : 1;
            material.SetColor("_BaseColor", color); material.SetFloat("_Smoothness", glass ? .75f : .24f);
            material.SetFloat("_Cull", 0); // Source has thin interior/window surfaces.
            if (glass)
            {
                material.SetFloat("_Surface", 1); material.SetFloat("_Blend", 0);
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0); material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = 3000; material.SetShaderPassEnabled("ShadowCaster", false);
            }
            if (source.name == "Material.006") material.EnableKeyword("_EMISSION");
            AssetDatabase.CreateAsset(material, path); return material;
        }

        private static AnimationClip DoorClip(GameObject original, Transform sourceDoor, Transform destination,
            Transform taxiRoot, string take, string label)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(ModelFolder + "/Vehicle.fbx").OfType<AnimationClip>().Single(c => c.name == take);
            var rest = sourceDoor.localRotation;
            Quaternion mirroredRest = new Quaternion(rest.x, -rest.y, -rest.z, rest.w);
            var targetRest = destination.localRotation;
            var curves = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
            Quaternion previous = Quaternion.identity;
            int samples = Mathf.CeilToInt(clip.length * 30);
            for (int i = 0; i <= samples; i++)
            {
                float time = clip.length * i / samples;
                clip.SampleAnimation(original, time);
                var q = sourceDoor.localRotation;
                q = new Quaternion(q.x, -q.y, -q.z, q.w) * Quaternion.Inverse(mirroredRest) * targetRest;
                if (i > 0 && Quaternion.Dot(q, previous) < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                previous = q;
                curves[0].AddKey(time, q.x); curves[1].AddKey(time, q.y); curves[2].AddKey(time, q.z); curves[3].AddKey(time, q.w);
            }
            var output = new AnimationClip { name = label, legacy = true, frameRate = 30, wrapMode = WrapMode.ClampForever };
            string path = AnimationUtility.CalculateTransformPath(destination, taxiRoot);
            var axes = new[] { "x", "y", "z", "w" };
            for (int i = 0; i < 4; i++)
                AnimationUtility.SetEditorCurve(output, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalRotation." + axes[i]), curves[i]);
            output.EnsureQuaternionContinuity();
            AssetDatabase.CreateAsset(output, Generated + "/" + label + ".anim");
            return output;
        }

        [MenuItem("Diving in Bangkok/Vehicles/Integrate DeliveryMan vehicle")]
        public static void Integrate()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            System.IO.Directory.CreateDirectory(Generated); AssetDatabase.Refresh();
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelFolder + "/Vehicle_RHD.fbx");
            importer.importAnimation = false; importer.importNormals = ModelImporterNormals.Import;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; importer.SaveAndReimport();
            var root = PrefabUtility.LoadPrefabContents(TaxiPath);
            var preview = EditorSceneManager.NewPreviewScene();
            GameObject original = null;
            try
            {
                if (root.transform.Find("VisualModel")) throw new InvalidOperationException("Vehicle already integrated. Reimport the prepared FBX to update meshes; do not duplicate integration.");
                string backup = "ProjectSettings/VehicleBackups/PlayerTaxi_Placeholder.prefab";
                System.IO.Directory.CreateDirectory("ProjectSettings/VehicleBackups");
                if (!System.IO.File.Exists(backup)) System.IO.File.Copy(TaxiPath, backup);
                var visual = new GameObject("VisualModel").transform; visual.SetParent(root.transform, false);
                // Measured axle midpoint and 50% rest suspension offset. PlayerTaxi root/spawn stays fixed.
                visual.localPosition = new Vector3(0, -.08305f, -.03039f);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + "/Vehicle_RHD.fbx"), root.scene);
                model.transform.SetParent(visual, false); model.name = "Vehicle_RHD";
                foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(MaterialFor).ToArray();
                foreach (var renderer in root.transform.Find("Body and Interior").GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
                root.transform.Find("Wheel Visuals").gameObject.SetActive(false);
                var cockpit = root.GetComponent<TaxiCockpit>();
                Ref(cockpit, "steeringWheel", Child(model.transform, "Steering"));
                Value(cockpit, "steeringAxis", new Vector3(.00177f, -.23899f, .97102f));
                var wheelNames = new[] { "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR" };
                var colliderNames = new[] { "Front Left Collider", "Front Right Collider", "Rear Left Collider", "Rear Right Collider" };
                var wheelRoot = new GameObject("Model Wheel Adapters").transform; wheelRoot.SetParent(root.transform, false);
                var wheelVisuals = new UnityEngine.Object[4];
                for (int i = 0; i < 4; i++)
                {
                    var source = Child(model.transform, wheelNames[i]);
                    var collider = Child(root.transform, colliderNames[i]).GetComponent<WheelCollider>();
                    collider.radius = .2986975f;
                    var adapter = new GameObject(wheelNames[i] + " Physics Pose").transform; adapter.SetParent(wheelRoot, false);
                    adapter.localPosition = collider.transform.localPosition + Vector3.down * collider.suspensionDistance * .5f;
                    var mesh = new GameObject(wheelNames[i] + " Mesh", typeof(MeshFilter), typeof(MeshRenderer));
                    mesh.transform.SetParent(adapter, false); mesh.transform.localRotation = source.localRotation;
                    mesh.GetComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
                    mesh.GetComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
                    source.GetComponent<MeshRenderer>().enabled = false; wheelVisuals[i] = adapter;
                }
                ArrayRef(cockpit, "wheelMeshes", wheelVisuals);
                var box = root.GetComponent<BoxCollider>(); box.center = new Vector3(0, .10f, -.015f); box.size = new Vector3(1.90f, .58f, 4.25f);
                var cabin = new GameObject("Cabin Compound Collider"); cabin.layer = root.layer; cabin.transform.SetParent(root.transform, false);
                var cabinBox = cabin.AddComponent<BoxCollider>(); cabinBox.center = new Vector3(0, .78f, -.31f); cabinBox.size = new Vector3(1.70f, .56f, 1.78f);
                var eye = new Vector3(.5907f, .7753f, -.1464f);
                Child(root.transform, "Seated Driver View").localPosition = eye;
                var driverCamera = Child(root.transform, "Driver Camera").GetComponent<Camera>(); driverCamera.transform.localPosition = eye; driverCamera.nearClipPlane = .025f;
                Child(root.transform, "Standing Driver View").localPosition = new Vector3(1.70f, 1.10f, .1f);
                var display = Child(root.transform, "Center Display"); display.localPosition = new Vector3(0, .46f, .68f);
                var camera = new SerializedObject(root.GetComponent<TaxiCameraController>());
                var dashboard = camera.FindProperty("dashboardTarget").objectReferenceValue as Transform;
                if (dashboard) dashboard.localPosition = new Vector3(.1f, .40f, .68f);
                var mirrorPositions = new[] { new Vector3(-1.02f,.68f,.75f), new Vector3(1.02f,.68f,.75f), new Vector3(0,.8941f,.4105f) };
                var mirrorNames = new[] { "Left Side Mirror", "Right Side Mirror", "Interior Rearview Mirror" };
                for (int i = 0; i < 3; i++)
                {
                    var mirror = Child(root.transform, mirrorNames[i]); mirror.localPosition = mirrorPositions[i];
                    foreach (var r in mirror.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = false;
                }
                // Camera feeds/view targets remain existing serialized components under the moved mirrors.
                var rearAnchor = Child(root.transform, "Rear Camera").parent; rearAnchor.localPosition = new Vector3(0,.40f,-2.18f);
                foreach (var light in root.GetComponentsInChildren<Light>(true))
                    if (light.name.Contains("Headlight")) light.transform.localPosition = new Vector3(light.transform.localPosition.x < 0 ? -.67f : .67f, .36f, 2.13f);
                var pedal = root.AddComponent<VehiclePedalVisual>(); Ref(pedal,"taxi",root.GetComponent<TaxiPowertrain>()); Ref(pedal,"pedal",Child(model.transform,"Accelerator"));
                var doors = root.AddComponent<VehicleDoorController>(); Ref(doors,"taxi",root.GetComponent<TaxiPowertrain>());
                original = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + "/Vehicle.fbx"), preview);
                var sourceAnimation = original.GetComponent<Animation>(); if (sourceAnimation) sourceAnimation.enabled = false;
                var doorNames = new[] { "Door_FL", "Door_FR", "Door_RL", "Door_RR" };
                var oldNames = new[] { "Door_Front_Mirrored", "Door_Front", "Door_Back_Mirrored", "Door_Back" };
                var so = new SerializedObject(doors); var slots = so.FindProperty("doors"); slots.arraySize = 4;
                for (int i = 0; i < 4; i++)
                {
                    var slot = slots.GetArrayElementAtIndex(i); var target = Child(model.transform, doorNames[i]);
                    slot.FindPropertyRelative("hinge").objectReferenceValue = target;
                    for (int j = 0; j < 2; j++)
                    {
                        // Reset imported rest transforms before sampling a different take.
                        var neutral = AssetDatabase.LoadAllAssetsAtPath(ModelFolder + "/Vehicle.fbx").OfType<AnimationClip>().Single(c => c.name == "Accelerator_Press");
                        neutral.SampleAnimation(original, 0);
                        var operation = j == 0 ? "Open" : "Close";
                        var take = (i < 2 ? "Door_Front_" : "Door_Back_") + operation;
                        slot.FindPropertyRelative(j == 0 ? "openClip" : "closeClip").objectReferenceValue =
                            DoorClip(original, Child(original.transform, oldNames[i]), target, root.transform, take, doorNames[i] + "_" + operation);
                    }
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                AddRearLights(root, model);
                ApplyFinalLayout(root);
                DeliveryVehicleCleanup.Apply(root);
                PrefabUtility.SaveAsPrefabAsset(root, TaxiPath);
                AssetDatabase.SaveAssets();
                Debug.Log("Integrated DeliveryMan model into existing PlayerTaxi. Physics root and existing component IDs preserved.");
            }
            finally { if (original) UnityEngine.Object.DestroyImmediate(original); EditorSceneManager.ClosePreviewScene(preview); PrefabUtility.UnloadPrefabContents(root); }
        }

        [MenuItem("Diving in Bangkok/Vehicles/Refit DeliveryMan cockpit and mirrors")]
        public static void RefitLayout()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var root=PrefabUtility.LoadPrefabContents(TaxiPath);
            try { ApplyFinalLayout(root); DeliveryVehicleCleanup.Apply(root); PrefabUtility.SaveAsPrefabAsset(root,TaxiPath); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        private static void ApplyFinalLayout(GameObject root)
        {
            var display=Child(root.transform,"Center Display");
            display.localPosition=new Vector3(.18f,.56f,.49f);display.localScale=Vector3.one*.85f;
            Child(root.transform,"Instrument Cluster").localPosition=new Vector3(.5907f,.60f,.58f);
            var eye=new Vector3(.5907f,.8253f,-.1464f);
            Child(root.transform,"Seated Driver View").localPosition=eye;
            Child(root.transform,"Driver Camera").localPosition=eye;
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                if(renderer.name.Contains("Headlight Housing"))renderer.enabled=false;
            var names=new[]{"Left Side Mirror","Right Side Mirror","Interior Rearview Mirror"};
            var parents=new[]{"Door_FL","Door_FR","InteriorMirror"};
            var positions=new[]{new Vector3(-1.01526f,.55274f,.66305f),new Vector3(1.01526f,.55274f,.66305f),new Vector3(.00102f,.83120f,.37675f)};
            for(int i=0;i<3;i++)
            {
                var mirror=Child(root.transform,names[i]);var component=mirror.GetComponent<VehicleMirror>();
                var so=new SerializedObject(component);var surface=(RawImage)so.FindProperty("mirrorSurface").objectReferenceValue;
                mirror.position=root.transform.TransformPoint(positions[i]);mirror.SetParent(Child(root.transform,parents[i]),true);
                surface.transform.position=root.transform.TransformPoint(positions[i]);
                surface.transform.rotation=root.transform.rotation*Quaternion.Euler(i<2?0:-2,i==0?-8:i==1?8:0,0);
                int width=i<2?256:320;int height=i<2?160:82;float worldWidth=i<2?.132f:.223f;
                surface.rectTransform.sizeDelta=new Vector2(width,height);
                surface.transform.localScale*=worldWidth/width/surface.transform.lossyScale.x;
                so.FindProperty("resolution").vector2IntValue=new Vector2Int(width,height);so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void AddRearLights(GameObject root, GameObject model)
        {
            var component = root.AddComponent<VehicleModelLights>(); Ref(component,"taxi",root.GetComponent<TaxiPowertrain>());
            var body = Child(model.transform,"Body").GetComponent<MeshRenderer>(); Ref(component,"bodyRenderer",body);
            var so = new SerializedObject(component); so.FindProperty("rearLampMaterialIndex").intValue = Array.FindIndex(body.sharedMaterials,m=>m.name=="Material.006"); so.ApplyModifiedPropertiesWithoutUndo();
            var brakes = new List<UnityEngine.Object>(); var reverses = new List<UnityEngine.Object>(); var lenses = new List<UnityEngine.Object>();
            var white = new Material(Shader.Find("Universal Render Pipeline/Unlit")) {name="ReverseLens"};white.SetColor("_BaseColor",Color.white);AssetDatabase.CreateAsset(white,Generated+"/ReverseLens.mat");
            for (int side = -1; side <= 1; side += 2)
            {
                var brake = new GameObject("Brake Light " + side).AddComponent<Light>(); brake.transform.SetParent(root.transform,false);
                brake.transform.localPosition = new Vector3(side*.76f,.39f,-2.14f);brake.type=LightType.Point;brake.color=Color.red;brake.intensity=1.2f;brake.range=1.7f;brake.enabled=false;brakes.Add(brake);
                var reverse = new GameObject("Reverse Light " + side).AddComponent<Light>();reverse.transform.SetParent(root.transform,false);
                reverse.transform.localPosition=new Vector3(side*.64f,.35f,-2.14f);reverse.transform.localRotation=Quaternion.Euler(12,180,0);
                reverse.type=LightType.Spot;reverse.color=Color.white;reverse.intensity=2;reverse.range=7;reverse.spotAngle=75;reverse.enabled=false;reverses.Add(reverse);
                var lens=GameObject.CreatePrimitive(PrimitiveType.Quad);lens.name="Reverse Lens "+side;lens.transform.SetParent(root.transform,false);
                lens.transform.localPosition=new Vector3(side*.64f,.35f,-2.143f);lens.transform.localScale=new Vector3(.09f,.045f,1);
                UnityEngine.Object.DestroyImmediate(lens.GetComponent<Collider>());lens.GetComponent<Renderer>().sharedMaterial=white;lens.GetComponent<Renderer>().enabled=false;lenses.Add(lens.GetComponent<Renderer>());
            }
            ArrayRef(component,"brakeLights",brakes.ToArray());ArrayRef(component,"reverseLights",reverses.ToArray());ArrayRef(component,"reverseLenses",lenses.ToArray());
        }
    }
}
