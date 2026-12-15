using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace DivingInBangkok.EditorTools {
public static partial class BangkokV5City {
public const string Pack="Assets/_DivingInBangkok/Models/Bangkok_City_AssetPack_Unity/Bangkok_City_AssetPack_Unity";
public const string Generated="Assets/_DivingInBangkok/Prefabs/Environment/BangkokV5";
[Serializable] public class Inventory{public Item[] assets;}
[Serializable] public class Item{public string name,category,fbx;public float[] dimensionsUnity;public int triangles;public string[] materials;}
static Inventory inventory;
static Inventory InventoryData {get{if(inventory==null)inventory=JsonUtility.FromJson<Inventory>(System.IO.File.ReadAllText(Pack+"/Documentation/asset_inventory.json"));return inventory;}}
static Transform Group(string name,Transform parent){var g=new GameObject(name).transform;g.SetParent(parent,false);return g;}
static void Folder(string path){if(AssetDatabase.IsValidFolder(path))return;Folder(System.IO.Path.GetDirectoryName(path).Replace('\\','/'));AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(path).Replace('\\','/'),System.IO.Path.GetFileName(path));}
static GameObject Cube(string name,Vector3 p,Vector3 size,Material m,Transform parent,bool collision=true){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.position=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=m;g.isStatic=true;if(!collision)UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());return g;}
static Bounds BoundsOf(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
static Material Mat(string name,Color color){Folder(Generated);string path=Generated+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,enableInstancing=true};m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.2f);AssetDatabase.CreateAsset(m,path);}return m;}
public static void PrepareCollisionPrefabs(){
Folder(Generated+"/Buildings");
foreach(var item in InventoryData.assets.Where(a=>a.category!="Modular")){
var source=AssetDatabase.LoadAssetAtPath<GameObject>(Pack+"/Prefabs/"+item.category+"/"+item.name+".prefab");
var go=(GameObject)PrefabUtility.InstantiatePrefab(source);try{
var b=BoundsOf(go);
if(item.name.Contains("Garage")||item.name.Contains("Parking")||item.name.Contains("Warehouse")){foreach(var f in go.GetComponentsInChildren<MeshFilter>()){var c=f.gameObject.AddComponent<MeshCollider>();c.sharedMesh=f.sharedMesh;c.convex=false;}}
else{var c=go.AddComponent<BoxCollider>();c.center=b.center;c.size=b.size;}
var lod=go.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.012f,go.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();
foreach(var r in go.GetComponentsInChildren<Renderer>())r.gameObject.isStatic=true;
PrefabUtility.SaveAsPrefabAsset(go,Generated+"/Buildings/"+item.name+".prefab");
}finally{UnityEngine.Object.DestroyImmediate(go);}}
AssetDatabase.SaveAssets();}
static GameObject Place(string name,Vector3 position,float yaw,Transform parent){
var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Generated+"/Buildings/"+name+".prefab");if(!prefab)throw new Exception("Missing prepared building "+name);
var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);go.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));return go;}
public static void ReplaceExisting(){
if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");
var world=GameObject.Find("_World/MapRoot").transform;
var old=world.GetComponentsInChildren<LODGroup>().Where(g=>g.name.StartsWith("Building Building_")).ToArray();
int count=0;
foreach(var g in old){if(g.transform.Find("V5 Custom Architecture"))continue;float z=g.transform.position.z;string type;
if(z<102){string[] types={"BLD_URB_Office_01","BLD_GEN_Apartment_01","BLD_URB_Commercial_01","BLD_RES_RentalApartment_01"};type=types[count%types.Length];}
else if(g.name.Contains("Large"))type="BLD_URB_GlassTower_01";
else if(z<246)type=count%3==0?"BLD_URB_MixedOffice_01":count%3==1?"BLD_URB_Commercial_01":"BLD_GEN_Office_01";
else type=count%3==0?"BLD_URB_Hotel_01":count%3==1?"BLD_GEN_Condo_01":"BLD_URB_Office_01";
foreach(Transform child in g.transform)child.gameObject.SetActive(false);foreach(var c in g.GetComponents<Collider>())c.enabled=false;var glow=g.GetComponent<WorldWindowEmission>();if(glow)glow.enabled=false;g.enabled=false;
var model=Place(type,g.transform.position,0,g.transform);model.name="V5 Custom Architecture";count++;
}
EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
SessionState.SetInt("V5ReplacedBuildings",count);Debug.Log("V5 existing building replacement saved: "+count);
}
}}
