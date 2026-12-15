using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DivingInBangkok.EditorTools
{
    public static class SnapscapeMapDressing
    {
        private const string Pack="Assets/_DivingInBangkok/Models/Snapscape_City_Free_v1.0.0/Snapscape/City/Models/FBX";
        private const string MaterialPath="Assets/_DivingInBangkok/Settings/SnapscapeStreetscape.mat";
        private static Dictionary<string,GameObject> assets;
        private static readonly List<Bounds> occupied=new List<Bounds>();
        private static Bounds[] buildings,protectedZones;
        private static Material material;
        private static Transform decoration;
        private static readonly List<Light> parkLights=new List<Light>();
        private static readonly List<Renderer> fixtures=new List<Renderer>();

        [MenuItem("Diving in Bangkok/Map/Dress PathumWan with Snapscape")]
        public static void Dress()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.name!="PathumWan_Prototype")throw new InvalidOperationException("Open PathumWan_Prototype first.");
            var map=GameObject.Find("_World/MapRoot").transform;
            if(map.Find("Snapscape Streetscape"))throw new InvalidOperationException("Dressing already exists; edit its authored objects instead of duplicating it.");
            assets=AssetDatabase.FindAssets("t:Model",new[]{Pack}).Select(AssetDatabase.GUIDToAssetPath)
                .ToDictionary(p=>System.IO.Path.GetFileNameWithoutExtension(p),p=>AssetDatabase.LoadAssetAtPath<GameObject>(p));
            var shader=Shader.Find("DivingInBangkok/Snapscape Vertex Color");
            if(!shader||!shader.isSupported)throw new InvalidOperationException("Snapscape URP vertex-color shader is unavailable.");
            material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if(!material){material=new Material(shader){name="Snapscape Streetscape"};AssetDatabase.CreateAsset(material,MaterialPath);}
            material.SetColor("_Tint",Color.white);
            buildings=map.GetComponentsInChildren<Renderer>().Where(r=>r.bounds.size.y>3&&r.bounds.size.x>5).Select(r=>r.bounds).ToArray();
            protectedZones=map.GetComponentsInChildren<Collider>().Where(c=>c.isTrigger).Select(c=>{var b=c.bounds;b.Expand(new Vector3(2,0,2));return b;}).ToArray();
            occupied.Clear();parkLights.Clear();fixtures.Clear();
            decoration=new GameObject("Snapscape Streetscape").transform;decoration.SetParent(map,false);
            Undo.RegisterCreatedObjectUndo(decoration.gameObject,"Snapscape map dressing");

            Park("Central Fountain Square","173_Terrain_Park_Fountain",new Vector2(-15.5f,12.7f));
            Park("West Pocket Garden","58_Terrain_Lot_Garden",new Vector2(-32,-15.5f));
            Park("East Play Pocket","185_Terrain_Playground",new Vector2(32,12.7f));
            Park("South Pocket Garden","58_Terrain_Lot_Garden",new Vector2(16,-15.5f));

            var streets=Group("Tree-lined Sidewalks");var furniture=Group("Street Furniture");
            var sidewalks=map.GetComponentsInChildren<Renderer>().Where(r=>r.name.Contains("Sidewalk")&&!r.transform.IsChildOf(decoration)).Select(r=>r.bounds).ToArray();
            foreach(var b in sidewalks)
            {
                // Furniture sits toward the block interior; the outer walking strip remains clear.
                foreach(int side in new[]{-1,1})
                {
                    float z=side<0?b.min.z+2.4f:b.max.z-2.4f;
                    Place("Prop_Bench_Metal_01",new Vector3(b.center.x,.14f,z),side<0?180:0,furniture);
                    Place("Prop_Trash_Bin_01",new Vector3(b.center.x+2.2f,.14f,z),0,furniture);
                    for(float x=b.min.x+6;x<=b.max.x-4;x+=12)
                        Place("Prop_Tree_Street_01",new Vector3(x,.14f,side<0?b.min.z+2:b.max.z-2),0,streets);
                }
                foreach(int side in new[]{-1,1})
                    for(float z=b.min.z+7;z<=b.max.z-5;z+=12)
                        Place("Prop_Tree_Street_01",new Vector3(side<0?b.min.x+2:b.max.x-2,.14f,z),90,streets);
            }
            var amenities=Group("Neighbourhood Amenities");
            Place("Prop_Phone_Booth_01",new Vector3(-9,.14f,36.5f),180,amenities);
            Place("Prop_Mailbox_01",new Vector3(-10.5f,.14f,36.5f),180,amenities);
            Place("Prop_Bike_Rack_01",new Vector3(36,.14f,-11.4f),0,amenities);
            Place("Prop_Bike_Rack_01",new Vector3(60,.14f,36.8f),0,amenities);
            Place("Prop_Fire_Hydrant_01",new Vector3(9,.14f,38.8f),0,amenities);
            Place("Prop_Fire_Hydrant_01",new Vector3(-39.8f,.14f,-11.4f),0,amenities);
            Place("Prop_Mailbox_01",new Vector3(57,.14f,-10.8f),0,amenities);
            Place("Prop_Phone_Booth_01",new Vector3(58,.14f,57),90,amenities);
            var service=Group("Service Forecourt Details");
            Place("Prop_Sedan_01",new Vector3(143,0,-24),0,service);
            Place("Prop_Sedan_01",new Vector3(144,0,34),180,service);
            foreach(var point in new[]{new Vector2(119,-26),new Vector2(139,-26),new Vector2(119,35),new Vector2(145,10)})
                Place("Prop_Bush_City_01",new Vector3(point.x,0,point.y),0,service);

            var lighting=UnityEngine.Object.FindFirstObjectByType<LightingController>();
            var serialized=new SerializedObject(lighting);
            Append(serialized.FindProperty("streetLights"),parkLights.Cast<UnityEngine.Object>());
            Append(serialized.FindProperty("litFixtures"),fixtures.Cast<UnityEngine.Object>());
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
            Debug.Log("Snapscape streetscape authored: "+decoration.GetComponentsInChildren<MeshFilter>().Length+" meshes; "+parkLights.Count+" park lights linked to existing world lighting.");
        }
        private static Transform Group(string name)
        {var go=new GameObject(name);go.transform.SetParent(decoration,false);return go.transform;}
        private static void Park(string name,string asset,Vector2 center)
        {
            // Tile grass is at 1 m; align it to the existing sidewalk top at .14 m.
            var group=Group(name);
            var go=Spawn(asset,new Vector3(center.x,-.86f,center.y),0,group);
            foreach(var mf in go.GetComponentsInChildren<MeshFilter>())
            {var collider=mf.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=mf.sharedMesh;}
            Bounds footprint=BoundsOf(go);occupied.Add(footprint);
            var lamp=Spawn("Prop_Lamp_Park_01",new Vector3(center.x-3.7f,.19f,center.y-3.7f),0,group);
            var post=lamp.AddComponent<CapsuleCollider>();post.radius=.10f;post.height=3.3f;post.center=new Vector3(0,1.65f,0);
            var lightGo=new GameObject("Park Light - World Time");lightGo.transform.SetParent(lamp.transform,false);lightGo.transform.localPosition=new Vector3(0,3.35f,0);
            var light=lightGo.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.84f,.58f);light.range=8;light.shadows=LightShadows.None;light.enabled=false;parkLights.Add(light);
            var fixture=GameObject.CreatePrimitive(PrimitiveType.Sphere);fixture.name="Park Lamp Lens";UnityEngine.Object.DestroyImmediate(fixture.GetComponent<Collider>());
            fixture.transform.SetParent(lightGo.transform,false);fixture.transform.localScale=Vector3.one*.14f;
            var lighting=UnityEngine.Object.FindFirstObjectByType<LightingController>();
            fixture.GetComponent<Renderer>().sharedMaterial=(Material)new SerializedObject(lighting).FindProperty("dayFixtureMaterial").objectReferenceValue;
            fixtures.Add(fixture.GetComponent<Renderer>());
        }
        private static GameObject Place(string asset,Vector3 ground,float yaw,Transform parent)
        {
            var go=Spawn(asset,ground,yaw,parent);var bounds=BoundsOf(go);
            go.transform.position+=Vector3.up*(ground.y-bounds.min.y);bounds=BoundsOf(go);
            var test=bounds;test.Expand(new Vector3(.2f,0,.2f));
            bool blocked=buildings.Any(b=>IntersectsXZ(b,test))||protectedZones.Any(b=>IntersectsXZ(b,test))||occupied.Any(b=>IntersectsXZ(b,test));
            if(blocked){UnityEngine.Object.DestroyImmediate(go);return null;}
            occupied.Add(bounds);
            if(asset.Contains("Tree"))
            {var collider=go.AddComponent<CapsuleCollider>();collider.radius=.17f;collider.height=2;collider.center=go.transform.InverseTransformPoint(new Vector3(ground.x,ground.y+1,ground.z));}
            else
            {var collider=go.AddComponent<BoxCollider>();collider.center=go.transform.InverseTransformPoint(bounds.center);collider.size=Quaternion.Inverse(go.transform.rotation)*bounds.size;collider.size=new Vector3(Mathf.Abs(collider.size.x),bounds.size.y,Mathf.Abs(collider.size.z));}
            return go;
        }
        private static GameObject Spawn(string asset,Vector3 position,float yaw,Transform parent)
        {
            var go=(GameObject)PrefabUtility.InstantiatePrefab(assets[asset],parent);
            go.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            foreach(var renderer in go.GetComponentsInChildren<Renderer>())renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>material).ToArray();
            foreach(var t in go.GetComponentsInChildren<Transform>())t.gameObject.isStatic=true;
            return go;
        }
        private static Bounds BoundsOf(GameObject go)
        {var renderers=go.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var renderer in renderers.Skip(1))bounds.Encapsulate(renderer.bounds);return bounds;}
        private static bool IntersectsXZ(Bounds a,Bounds b)=>a.min.x<b.max.x&&a.max.x>b.min.x&&a.min.z<b.max.z&&a.max.z>b.min.z;
        private static void Append(SerializedProperty array,IEnumerable<UnityEngine.Object> values)
        {foreach(var value in values){int index=array.arraySize;array.arraySize++;array.GetArrayElementAtIndex(index).objectReferenceValue=value;}}
    }
}
