using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DivingInBangkok.EditorTools
{
    public static class TrafficNightLightingAuthoring
    {
        private const string Root="Assets/_DivingInBangkok";
        [MenuItem("Diving in Bangkok/Vehicles/Fit automatic traffic night lights")]
        public static void Fit()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            foreach(string name in new[]{"NPCVehicle","PoliceVehicle"})
            {
                string path=Root+"/Prefabs/Vehicles/"+name+".prefab";
                var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var component=root.GetComponent<TrafficVehicleLighting>();
                    if(!component)component=root.AddComponent<TrafficVehicleLighting>();
                    var fronts=new List<TrafficVehicleLighting.LampSurface>();
                    var tails=new List<TrafficVehicleLighting.LampSurface>();
                    foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var materials=renderer.sharedMaterials;
                        for(int slot=0;slot<materials.Length;slot++)
                        {
                            bool front=name=="NPCVehicle"?(materials[slot].name=="Civilian_Material.012"||materials[slot].name=="TrafficHeadlamp"):renderer.name=="Headlight";
                            bool tail=name=="NPCVehicle"?(materials[slot].name=="Civilian_Material.006"||materials[slot].name=="TrafficTailLamp"):renderer.name=="Tail Light";
                            if(!front&&!tail)continue;
                            // Separate lamp material assets avoid changing road stripes or signal materials.
                            string materialPath=Root+"/Models/Vehicles/DeliveryMan/Civilian/"+(front?"TrafficHeadlamp":"TrafficTailLamp")+".mat";
                            var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                            if(!material)
                            {
                                material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=front?"TrafficHeadlamp":"TrafficTailLamp"};
                                material.SetColor("_BaseColor",front?new Color(.84f,.83f,.75f):new Color(.45f,.008f,.003f));
                                material.SetFloat("_Smoothness",.55f);material.SetFloat("_Cull",0);
                                material.enableInstancing=true;AssetDatabase.CreateAsset(material,materialPath);
                            }
                            // URP's material validator strips _EMISSION when the asset color is black.
                            // Keep the shader variant enabled; runtime property blocks provide the true day/night color.
                            material.SetColor("_EmissionColor",Color.white);
                            // This URP version requires AnyEmissive for _EMISSION, even with property-block colors.
                            material.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;
                            material.EnableKeyword("_EMISSION");EditorUtility.SetDirty(material);
                            materials[slot]=material;
                            (front?fronts:tails).Add(new TrafficVehicleLighting.LampSurface{renderer=renderer,materialSlot=slot});
                        }
                        renderer.sharedMaterials=materials;
                    }
                    if(fronts.Count==0||tails.Count==0)throw new InvalidOperationException("Lamp surfaces not found on "+name);
                    var holder=root.transform.Find("Automatic Night Lights");
                    if(!holder){holder=new GameObject("Automatic Night Lights").transform;holder.SetParent(root.transform,false);}
                    var lights=new List<Light>();
                    foreach(int side in new[]{-1,1})
                    {
                        string lampName=side<0?"Left Low Beam":"Right Low Beam";
                        var t=holder.Find(lampName);
                        if(!t){t=new GameObject(lampName).transform;t.SetParent(holder,false);}
                        // Measured civilian source headlamp centers, shifted just beyond the lens surface.
                        t.localPosition=name=="NPCVehicle"?new Vector3(side*.70128f,.26767f,2.064f):new Vector3(side*.55f,.16f,1.955f);
                        t.localRotation=Quaternion.Euler(6,side*2,0);
                        var light=t.GetComponent<Light>();if(!light)light=t.gameObject.AddComponent<Light>();
                        light.type=LightType.Spot;light.spotAngle=65;light.innerSpotAngle=35;
                        light.range=26;light.intensity=16;light.color=new Color(1,.95f,.84f);
                        light.shadows=LightShadows.None;light.enabled=false;
                        lights.Add(light);
                    }
                    var so=new SerializedObject(component);
                    so.FindProperty("traffic").objectReferenceValue=root.GetComponent<TrafficVehicle>();
                    var array=so.FindProperty("headlights");array.arraySize=lights.Count;
                    for(int i=0;i<lights.Count;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=lights[i];
                    Surfaces(so.FindProperty("frontSurfaces"),fronts);
                    Surfaces(so.FindProperty("tailSurfaces"),tails);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            // Variants override full material arrays for paint; keep their inherited lamp slots emissive too.
            foreach(string guid in AssetDatabase.FindAssets("t:Prefab",new[]{Root+"/Prefabs/Vehicles"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                if(!System.IO.Path.GetFileName(path).StartsWith("Civilian_"))continue;
                var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var so=new SerializedObject(root.GetComponent<TrafficVehicleLighting>());
                    foreach(string field in new[]{"frontSurfaces","tailSurfaces"})
                    {
                        var surfaces=so.FindProperty(field);
                        var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Models/Vehicles/DeliveryMan/Civilian/"+(field=="frontSurfaces"?"TrafficHeadlamp":"TrafficTailLamp")+".mat");
                        for(int i=0;i<surfaces.arraySize;i++)
                        {
                            var entry=surfaces.GetArrayElementAtIndex(i);
                            var renderer=(Renderer)entry.FindPropertyRelative("renderer").objectReferenceValue;
                            int slot=entry.FindPropertyRelative("materialSlot").intValue;
                            var materials=renderer.sharedMaterials;materials[slot]=material;renderer.sharedMaterials=materials;
                        }
                    }
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            AssetDatabase.SaveAssets();
        }
        private static void Surfaces(SerializedProperty property,List<TrafficVehicleLighting.LampSurface> surfaces)
        {
            property.arraySize=surfaces.Count;
            for(int i=0;i<surfaces.Count;i++)
            {
                var item=property.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("renderer").objectReferenceValue=surfaces[i].renderer;
                item.FindPropertyRelative("materialSlot").intValue=surfaces[i].materialSlot;
            }
        }
    }
}
