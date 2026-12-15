using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DivingInBangkok.EditorTools
{
    public static class CivilianTrafficAuthoring
    {
        private const string Root = "Assets/_DivingInBangkok";
        private const string NpcPath = Root + "/Prefabs/Vehicles/NPCVehicle.prefab";
        private const string ModelPath = Root + "/Models/Vehicles/DeliveryMan/Vehicle_RHD.fbx";
        private const string Folder = Root + "/Models/Vehicles/DeliveryMan/Civilian";
        private static readonly string[] Names = { "Pearl White", "Silver", "Graphite", "Midnight Blue", "Burgundy" };
        private static readonly Color[] Colors = {
            new Color(.82f,.83f,.80f), new Color(.43f,.48f,.51f), new Color(.12f,.14f,.16f),
            new Color(.035f,.095f,.19f), new Color(.29f,.035f,.055f) };

        [MenuItem("Diving in Bangkok/Vehicles/Prepare civilian traffic from DeliveryMan")]
        public static void Prepare()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before editing traffic assets.");
            System.IO.Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var paint = Colors.Select((c,i) => MakeMaterial("Paint_" + Names[i].Replace(" ", ""), c, .4f, .58f)).ToArray();
            var alloy = MakeMaterial("Alloy", new Color(.5f,.54f,.57f), .72f, .48f);
            var darkAlloy = MakeMaterial("DarkAlloy", new Color(.075f,.085f,.10f), .55f, .4f);
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var common = new Dictionary<string, Material>();
            foreach (var source in modelAsset.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Distinct())
            {
                string sourcePath = Root + "/Models/Vehicles/DeliveryMan/Integration/" + source.name + ".mat";
                var template = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
                string path = Folder + "/Civilian_" + source.name + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!material)
                {
                    material = template ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    material.name = "Civilian_" + source.name;
                    AssetDatabase.CreateAsset(material, path);
                }
                material.enableInstancing = true;
                Color color = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.color;
                if (source.name == "Material.009") color = new Color(.19f,.27f,.31f,.42f);
                else if (source.name == "Material.007") color = new Color(.15f,.16f,.17f); // Neutral cloth, replacing red seats.
                else if (source.name == "Material.002") color = new Color(.22f,.24f,.25f);
                else if (source.name == "Material.004" || source.name == "Material.005") color = new Color(.025f,.029f,.033f);
                else if (source.name == "Material.003" || source.name == "Material.008") color = new Color(.36f,.47f,.52f);
                material.SetColor("_BaseColor", color);
                if (source.name == "Material.003" || source.name == "Material.008") { material.SetFloat("_Metallic",.75f); material.SetFloat("_Smoothness",.8f); }
                EditorUtility.SetDirty(material);
                common[source.name] = material;
            }

            var root = PrefabUtility.LoadPrefabContents(NpcPath);
            try
            {
                if (root.transform.Find("Civilian Visual")) throw new InvalidOperationException("Civilian traffic is already prepared; edit its existing finish assets in the Inspector.");
                var oldVisual = root.transform.Find("Body Visuals");
                if (!oldVisual) throw new InvalidOperationException("Expected original NPC visual hierarchy was not found.");
                // Measured source tire bottom -.35065; existing road anchor .58, old tire bottom -.545.
                var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
                model.name = "Civilian Visual";
                model.transform.localPosition = new Vector3(0, -.19435f, -.01539f);
                model.transform.Find("Body").GetComponent<MeshFilter>().sharedMesh = CivilianBody(modelAsset);
                var painted = new List<TrafficVehicleAppearance.Surface>();
                var rims = new List<TrafficVehicleAppearance.Surface>();
                foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                {
                    var materials = renderer.sharedMaterials;
                    for (int i=0; i<materials.Length; i++)
                    {
                        string name = materials[i].name;
                        bool bodyPaint = name == "Material.001" || name == "Material.013";
                        bool wheel = name == "Material.010";
                        if (bodyPaint) painted.Add(new TrafficVehicleAppearance.Surface { renderer=renderer, materialSlot=i });
                        if (wheel) rims.Add(new TrafficVehicleAppearance.Surface { renderer=renderer, materialSlot=i });
                        materials[i] = bodyPaint ? paint[0] : wheel ? alloy : common[name];
                    }
                    renderer.sharedMaterials = materials;
                }
                var appearance = root.AddComponent<TrafficVehicleAppearance>();
                var so = new SerializedObject(appearance);
                var finishes = so.FindProperty("finishes"); finishes.arraySize = Names.Length;
                for(int i=0;i<Names.Length;i++)
                {
                    var item=finishes.GetArrayElementAtIndex(i);
                    item.FindPropertyRelative("name").stringValue=Names[i];
                    item.FindPropertyRelative("paint").objectReferenceValue=paint[i];
                    item.FindPropertyRelative("wheels").objectReferenceValue=i>=2?darkAlloy:alloy;
                }
                AssignSurfaces(so.FindProperty("paintedSurfaces"),painted);
                AssignSurfaces(so.FindProperty("wheelSurfaces"),rims);
                var wheels=so.FindProperty("wheels");
                string[] wheelNames={"Wheel_FL","Wheel_FR","Wheel_RL","Wheel_RR"};
                wheels.arraySize=4;
                for(int i=0;i<4;i++) wheels.GetArrayElementAtIndex(i).objectReferenceValue=model.transform.Find(wheelNames[i]);
                so.ApplyModifiedPropertiesWithoutUndo();
                // One existing chassis and kinematic body; no player systems or duplicate wheel physics.
                var collider = root.GetComponent<BoxCollider>();
                collider.center = new Vector3(0,.33f,-.0054f);
                collider.size = new Vector3(1.90f,1.30f,4.25f);
                UnityEngine.Object.DestroyImmediate(oldVisual.gameObject);
                PrefabUtility.SaveAsPrefabAsset(root,NpcPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var baseAsset=AssetDatabase.LoadAssetAtPath<GameObject>(NpcPath);
            var preview=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                for(int i=0;i<Names.Length;i++)
                {
                    var variant=(GameObject)PrefabUtility.InstantiatePrefab(baseAsset,preview);
                    try
                    {
                        var appearance=variant.GetComponent<TrafficVehicleAppearance>();
                        var so=new SerializedObject(appearance);
                        so.FindProperty("randomizeFinish").boolValue=false;
                        so.FindProperty("finishIndex").intValue=i;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        ApplyFinish(so.FindProperty("paintedSurfaces"),paint[i]);
                        ApplyFinish(so.FindProperty("wheelSurfaces"),i>=2?darkAlloy:alloy);
                        variant.name="Civilian_"+Names[i].Replace(" ","");
                        PrefabUtility.SaveAsPrefabAsset(variant,Root+"/Prefabs/Vehicles/"+variant.name+".prefab");
                    }
                    finally { UnityEngine.Object.DestroyImmediate(variant); }
                }
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview); }
            AssetDatabase.SaveAssets();
            Debug.Log("Civilian traffic prepared: original NPC AI retained, linked source FBX, five finishes and rotating wheels.");
        }

        private static Material MakeMaterial(string name,Color color,float metallic,float smoothness)
        {
            string path=Folder+"/"+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};AssetDatabase.CreateAsset(material,path);}
            material.SetColor("_BaseColor",color);material.SetFloat("_Metallic",metallic);material.SetFloat("_Smoothness",smoothness);
            material.SetFloat("_Cull",0);material.enableInstancing=true;EditorUtility.SetDirty(material);return material;
        }

        [MenuItem("Diving in Bangkok/Vehicles/Remove taxi roof sign from civilian copy")]
        public static void RefitCivilianRoof()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var mesh=CivilianBody(asset);
            var root=PrefabUtility.LoadPrefabContents(NpcPath);
            try
            {
                root.transform.Find("Civilian Visual/Body").GetComponent<MeshFilter>().sharedMesh=mesh;
                PrefabUtility.SaveAsPrefabAsset(root,NpcPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }

        private static Mesh CivilianBody(GameObject model)
        {
            string path=Folder+"/CivilianBody.asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing) return existing;
            var filter=model.transform.Find("Body").GetComponent<MeshFilter>();
            var original=filter.sharedMesh;
            var materials=filter.GetComponent<Renderer>().sharedMaterials;
            var vertices=original.vertices.ToList();
            var normals=original.normals.ToList();
            var uv=original.uv.ToList();
            var tangents=original.tangents.ToList();
            var roofNormal=filter.transform.InverseTransformDirection(model.transform.up).normalized;
            Func<Vector3,Vector3> sourcePoint=p=>model.transform.InverseTransformPoint(filter.transform.TransformPoint(p));
            var triangles=new List<int>[original.subMeshCount];
            int removed=0;
            for(int slot=0;slot<triangles.Length;slot++)
            {
                triangles[slot]=new List<int>();
                var indices=original.GetTriangles(slot);
                for(int i=0;i<indices.Length;i+=3)
                {
                    var points=new[]{sourcePoint(vertices[indices[i]]),sourcePoint(vertices[indices[i+1]]),sourcePoint(vertices[indices[i+2]])};
                    // Measured sign base footprint; only raised black sign faces are removed.
                    bool sign=materials[slot].name=="Material.004" && points.Max(p=>p.y)>1.085f &&
                        points.All(p=>Mathf.Abs(p.x)<.331f && p.y>=1.083f && p.z>-.305f && p.z<-.161f);
                    if(sign){removed++;continue;}
                    triangles[slot].Add(indices[i]);triangles[slot].Add(indices[i+1]);triangles[slot].Add(indices[i+2]);
                }
            }
            if(removed!=16) throw new InvalidOperationException("Source roof changed; expected exactly 16 sign faces, found "+removed);
            // Reuse exact six measured boundary points but give the cap its own upward normals/UVs.
            var boundary=original.vertices.Where(p=>{var v=sourcePoint(p);return Mathf.Abs(v.y-1.08411f)<.00002f && Mathf.Abs(v.x)<.331f && v.z>-.305f && v.z<-.161f;})
                .GroupBy(p=>sourcePoint(p).ToString("F5")).Select(g=>g.First()).OrderBy(p=>Math.Round(sourcePoint(p).z,5)).ThenBy(p=>sourcePoint(p).x).ToArray();
            if(boundary.Length!=6) throw new InvalidOperationException("Unexpected roof boundary vertex count: "+boundary.Length);
            int start=vertices.Count;
            foreach(var point in boundary)
            {
                vertices.Add(point);normals.Add(roofNormal);
                var p=sourcePoint(point);uv.Add(new Vector2(p.x,p.z));
                if(tangents.Count>0) tangents.Add(new Vector4(1,0,0,1));
            }
            int paintSlot=Array.FindIndex(materials,m=>m.name=="Material.001");
            for(int i=0;i<2;i++)
            {
                int[] cap={start+i,start+i+1,start+i+4,start+i,start+i+4,start+i+3};
                for(int j=0;j<cap.Length;j+=3)
                {
                    int a=cap[j],b=cap[j+1],c=cap[j+2];
                    if(Vector3.Dot(Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]),roofNormal)<0){int swap=b;b=c;c=swap;}
                    triangles[paintSlot].Add(a);triangles[paintSlot].Add(b);triangles[paintSlot].Add(c);
                }
            }
            var used=triangles.SelectMany(indices=>indices).Distinct().OrderBy(i=>i).ToArray();
            var remap=used.Select((old,index)=>new {old,index}).ToDictionary(item=>item.old,item=>item.index);
            var mesh=new Mesh {name="CivilianBody_NoTaxiSign",indexFormat=original.indexFormat};
            mesh.SetVertices(used.Select(i=>vertices[i]).ToList());mesh.SetNormals(used.Select(i=>normals[i]).ToList());mesh.SetUVs(0,used.Select(i=>uv[i]).ToList());
            if(tangents.Count>0)mesh.SetTangents(used.Select(i=>tangents[i]).ToList());
            mesh.subMeshCount=triangles.Length;
            for(int i=0;i<triangles.Length;i++)mesh.SetTriangles(triangles[i].Select(index=>remap[index]).ToArray(),i);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,path);
            return mesh;
        }
        private static void AssignSurfaces(SerializedProperty property,List<TrafficVehicleAppearance.Surface> surfaces)
        {
            property.arraySize=surfaces.Count;
            for(int i=0;i<surfaces.Count;i++){var item=property.GetArrayElementAtIndex(i);item.FindPropertyRelative("renderer").objectReferenceValue=surfaces[i].renderer;item.FindPropertyRelative("materialSlot").intValue=surfaces[i].materialSlot;}
        }
        private static void ApplyFinish(SerializedProperty surfaces,Material material)
        {
            for(int i=0;i<surfaces.arraySize;i++){var item=surfaces.GetArrayElementAtIndex(i);var renderer=(Renderer)item.FindPropertyRelative("renderer").objectReferenceValue;int slot=item.FindPropertyRelative("materialSlot").intValue;var materials=renderer.sharedMaterials;materials[slot]=material;renderer.sharedMaterials=materials;}
        }
    }
}
