using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DivingInBangkok.EditorTools
{
    public static partial class CityExpansionAuthoring
    {
        private const string Downtown=Base+"/Models/Downtown City MegaKit[Standard]/Exports/FBX (Unity)/";
        private const string Generated=Base+"/Prefabs/Environment/CityExpansion";
        private static readonly Dictionary<Material,Material> prepared=new Dictionary<Material,Material>();
        private static Material ProxyMaterial(string name,Color color)
        {
            var path=Generated+"/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",.2f);mat.enableInstancing=true;AssetDatabase.CreateAsset(mat,path);}return mat;
        }
        private static Material PrepareMaterial(Material source)
        {
            if(prepared.TryGetValue(source,out var result))return result;string path=Generated+"/"+source.name+".mat";
            result=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!result){result=new Material(source){name="City "+source.name};result.SetFloat("_Smoothness",.2f);result.enableInstancing=true;
                if(source.name.Contains("FakeInterior")){result.SetTexture("_EmissionMap",result.GetTexture("_BaseMap"));result.SetColor("_EmissionColor",Color.white);result.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;result.EnableKeyword("_EMISSION");}
                AssetDatabase.CreateAsset(result,path);}
            prepared[source]=result;return result;
        }
        private static GameObject Building(string type,Vector3 position,float yaw,Transform parent,int style)
        {
            var root=Group("Building "+type+" "+style,parent);root.position=position;
            var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Downtown+type+".fbx"),root);
            model.transform.rotation=Quaternion.Euler(0,yaw,0);var renderers=model.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
            model.transform.position+=position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
            foreach(var renderer in renderers){renderer.sharedMaterials=renderer.sharedMaterials.Select(PrepareMaterial).ToArray();renderer.gameObject.isStatic=true;}
            var box=root.gameObject.AddComponent<BoxCollider>();box.center=root.InverseTransformPoint(bounds.center);box.size=bounds.size;
            var far=Group("LOD1 Massing",root);var color=style%3==0?new Color(.5f,.43f,.34f):style%3==1?new Color(.48f,.53f,.55f):new Color(.56f,.47f,.41f);
            var proxy=ProxyMaterial("Facade "+(style%3),color);var trim=ProxyMaterial("Distant Roof",new Color(.19f,.23f,.25f));
            Cube("Facade",bounds.center,bounds.size,proxy,far,false);
            Cube("Roof",bounds.center+Vector3.up*(bounds.extents.y-.18f),new Vector3(bounds.size.x+.1f,.36f,bounds.size.z+.1f),trim,far,false);
            var group=root.gameObject.AddComponent<LODGroup>();group.SetLODs(new[]{new LOD(.25f,renderers),new LOD(.018f,far.GetComponentsInChildren<Renderer>())});group.RecalculateBounds();
            var glow=root.gameObject.AddComponent<WorldWindowEmission>();var so=new SerializedObject(glow);var entries=so.FindProperty("surfaces");var slots=new List<Tuple<Renderer,int>>();
            foreach(var renderer in renderers)for(int i=0;i<renderer.sharedMaterials.Length;i++)if(renderer.sharedMaterials[i].name.Contains("FakeInterior"))slots.Add(Tuple.Create(renderer,i));
            entries.arraySize=slots.Count;for(int i=0;i<slots.Count;i++){var e=entries.GetArrayElementAtIndex(i);e.FindPropertyRelative("renderer").objectReferenceValue=slots[i].Item1;e.FindPropertyRelative("slot").intValue=slots[i].Item2;}so.ApplyModifiedPropertiesWithoutUndo();
            // Existing high/low meshes remain individually selectable, with one shared collision box.
            return root.gameObject;
        }
        [MenuItem("Diving in Bangkok/City Expansion/3 - Buildings and lighting")]
        public static void BuildingsAndLighting()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");expansion=Expansion;world=expansion.parent;
            if(expansion.Find("Building Zones"))throw new InvalidOperationException("Building phase already authored.");
            System.IO.Directory.CreateDirectory(Generated);AssetDatabase.Refresh();prepared.Clear();
            var buildings=Group("Building Zones",expansion);var existing=Group("Existing District Upgrades",buildings);
            var old=world.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name=="Block A"||r.name=="Block B"||r.name.Contains("Greybox")).ToArray();int style=0;
            foreach(var renderer in old)
            {
                var bounds=renderer.bounds;float yaw=bounds.size.x>bounds.size.z?90:0;string type=renderer.name.StartsWith("East Greybox")?"Building_Medium_2_001":"Building_Small_1";
                Building(type,new Vector3(bounds.center.x,bounds.min.y,bounds.center.z),yaw,existing,style++);
                renderer.enabled=false;foreach(var c in renderer.GetComponents<Collider>())c.enabled=false;
            }
            var oldWindows=world.Find("Night Lighting/Building Windows");if(oldWindows)oldWindows.gameObject.SetActive(false);
            sidewalk=world.Find("Sidewalks").GetComponentInChildren<Renderer>().sharedMaterial;
            var plots=Group("New District Lots",buildings);var props=Group("Expanded Street Props",expansion);
            var snapFolder=Base+"/Models/Snapscape_City_Free_v1.0.0/Snapscape/City/Models/FBX";
            var snap=AssetDatabase.FindAssets("t:Model",new[]{snapFolder}).Select(AssetDatabase.GUIDToAssetPath).ToDictionary(p=>System.IO.Path.GetFileNameWithoutExtension(p),p=>AssetDatabase.LoadAssetAtPath<GameObject>(p));
            var vertexMaterial=AssetDatabase.LoadAssetAtPath<Material>(Base+"/Settings/SnapscapeStreetscape.mat");
            for(int z=0;z<Z.Length-1;z++)for(int x=0;x<X.Length-1;x++)
            {
                var center=new Vector3((X[x]+X[x+1])*.5f,.14f,(Z[z]+Z[z+1])*.5f);var size=new Vector3(X[x+1]-X[x]-18,.32f,Z[z+1]-Z[z]-18);
                var lot=Group((z<2?"Commerce":"Office")+" Block "+x+"-"+z,plots);
                Cube("Paved Lot",new Vector3(center.x,-.02f,center.z),size,sidewalk,lot);
                string type=z>=3&&x%2==0?"Building_Large_2":(x+z)%2==0?"Building_Medium_2_001":"Building_Small_1";
                Building(type,center,(x+z)%2==0?0:180,lot,style++);
                foreach(int side in new[]{-1,1})
                {
                    var tree=(GameObject)PrefabUtility.InstantiatePrefab(snap["Prop_Tree_Street_01"],props);tree.transform.position=center+new Vector3(side*(size.x*.5f-2),.05f,-size.z*.5f+2);
                    foreach(var renderer in tree.GetComponentsInChildren<Renderer>())renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>vertexMaterial).ToArray();
                    var trunk=tree.AddComponent<CapsuleCollider>();trunk.radius=.17f;trunk.height=2;trunk.center=new Vector3(0,1,0);foreach(var t in tree.GetComponentsInChildren<Transform>())t.gameObject.isStatic=true;
                }
            }
            // A western seam block completes the new connection without covering the former drift area.
            var west=Group("West Connector Block",plots);Cube("Paved Lot",new Vector3(-24,-.02f,75),new Vector3(30,.32f,36),sidewalk,west);
            Building("Building_Medium_2_001",new Vector3(-24,.14f,75),0,west,style++);
            AddStreetLights();ExtendWeather();
            UpgradeServiceFronts(buildings);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("City buildings phase: "+style+" fitted buildings with LODs; original service triggers retained.");
        }
        private static void AddStreetLights()
        {
            var lamps=Group("Expanded Night Lighting",expansion);var template=world.Find("Night Lighting/Street Light 01");
            var lighting=UnityEngine.Object.FindFirstObjectByType<LightingController>();var so=new SerializedObject(lighting);
            var lights=so.FindProperty("streetLights");var fixtures=so.FindProperty("litFixtures");
            foreach(var road in expansion.Find("Roads and Sidewalks").Cast<Transform>().Where(t=>t.name.StartsWith("Drivable Road")))
            {
                bool north=road.localScale.z>road.localScale.x;var copy=UnityEngine.Object.Instantiate(template.gameObject,lamps);copy.name="Northbank Street Light";
                copy.transform.position=new Vector3(road.position.x+(north?-7.4f:0),.15f,road.position.z+(north?0:-7.4f));copy.transform.rotation=Quaternion.Euler(0,north?90:0,0);
                var light=copy.GetComponentInChildren<Light>();light.shadows=LightShadows.None;
                int i=lights.arraySize;lights.arraySize++;lights.GetArrayElementAtIndex(i).objectReferenceValue=light;
                i=fixtures.arraySize;fixtures.arraySize++;fixtures.GetArrayElementAtIndex(i).objectReferenceValue=copy.transform.Find("Lamp Lens").GetComponent<Renderer>();
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void ExtendWeather()
        {
            var weather=UnityEngine.Object.FindFirstObjectByType<WeatherController>();var so=new SerializedObject(weather);var array=so.FindProperty("roadRenderers");
            foreach(var r in expansion.Find("Roads and Sidewalks").GetComponentsInChildren<Renderer>().Where(r=>r.name.StartsWith("Drivable Road")||r.name.StartsWith("Junction")))
            {int i=array.arraySize;array.arraySize++;array.GetArrayElementAtIndex(i).objectReferenceValue=r;}so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void UpgradeServiceFronts(Transform parent)
        {
            var details=Group("Service Frontage Details",parent);var trim=ProxyMaterial("Service Trim",new Color(.24f,.36f,.4f));
            Cube("Garage Awning",new Vector3(128,3.15f,14.65f),new Vector3(12,.22f,1.8f),trim,details,false);
            Cube("Fuel Kiosk",new Vector3(141.5f,1.6f,-5),new Vector3(6,3.2f,4),ProxyMaterial("Kiosk Ivory",new Color(.7f,.68f,.58f)),details);
            Sign("NORTHBANK FUEL",new Vector3(141.5f,2.7f,-7.06f),Quaternion.Euler(0,180,0),details);
            Sign("SPINDLE WORKS",new Vector3(128,2.7f,14.52f),Quaternion.Euler(0,180,0),details);
        }
        private static void Sign(string text,Vector3 position,Quaternion rotation,Transform parent)
        {
            var go=new GameObject("Fictional sign - "+text);go.transform.SetParent(parent,false);go.transform.SetPositionAndRotation(position,rotation);
            var mesh=go.AddComponent<TextMesh>();mesh.text=text;mesh.anchor=TextAnchor.MiddleCenter;mesh.alignment=TextAlignment.Center;mesh.fontSize=64;mesh.characterSize=.08f;mesh.color=Color.white;
        }
    }
}
