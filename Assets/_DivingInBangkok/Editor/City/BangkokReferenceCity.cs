using System;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
namespace DivingInBangkok.EditorTools{
public static partial class BangkokV5City{
const string ReviewRoot="Reference Inspired City";
static Transform refRoot,fillRoot,parkRoot;static List<Bounds> occupied;static int added,parkTrees,benches;
static readonly Rect[] ParkLots={new Rect(-35,368,69,64),new Rect(62,368,72,64),new Rect(-35,461,69,77),new Rect(62,461,72,77)};
static bool InPark(Vector3 p){return ParkLots.Any(r=>r.Contains(new Vector2(p.x,p.z)));}
static Bounds ProjectBounds(GameObject g){return BoundsOf(g);}
static void InitReference(){var c=GameObject.Find("_World/MapRoot/Bangkok V5 City").transform;refRoot=c.Find(ReviewRoot);if(!refRoot)refRoot=Group(ReviewRoot,c);}
static void CommitReference(){AssetDatabase.SaveAssets();var s=UnityEngine.SceneManagement.SceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);}
public static string ReferenceDensity(){
if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");InitReference();if(refRoot.Find("Urban Infill"))throw new Exception("Infill already authored");
fillRoot=Group("Urban Infill",refRoot);occupied=new List<Bounds>();added=0;Physics.SyncTransforms();
foreach(var t in GameObject.Find("_World/MapRoot").GetComponentsInChildren<Transform>()){
if(!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))continue;var path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
if(path.Contains("BangkokV5/Buildings")){var b=ProjectBounds(t.gameObject);b.Expand(new Vector3(2,0,2));occupied.Add(b);}}
for(int zi=0;zi<6;zi++)for(int xi=0;xi<6;xi++){
float x0=CX[xi]+21,x1=CX[xi+1]-21,z0=CZ[zi]+22,z1=CZ[zi+1]-22;if(zi==5&&xi>=2&&xi<=5)z0+=36;
string zone=District((x0+x1)*.5f,(z0+z1)*.5f);
var block=Group(zone+" Infill "+xi+"-"+zi,fillRoot);string[] types;
if(zone=="Business")types=new[]{"BLD_URB_Office_01","BLD_URB_Headquarters_01","BLD_URB_GlassTower_01","BLD_V5_ModularTower_16","BLD_URB_MixedOffice_01"};
else if(zone=="Mixed Use")types=new[]{"BLD_URB_Condo_01","BLD_URB_MixedResidential_01","BLD_URB_Commercial_01","BLD_V5_ModularTower_12"};
else if(zone=="Public Services")types=new[]{"BLD_GEN_Office_01","BLD_RES_RentalApartment_01","BLD_COM_Pharmacy_01","BLD_COM_Cafe_01"};
else if(zone=="Industrial")types=new[]{"BLD_GEN_Warehouse_01","BLD_GEN_Garage_01","BLD_COM_Repair_01"};
else if(zone=="Residential")types=Catalog["Residential"];
else types=new[]{"BLD_COM_Barber_01","BLD_COM_Cafe_01","BLD_COM_Convenience_01","BLD_COM_NoodleShop_01","BLD_COM_OldShophouse_01","BLD_COM_Pharmacy_01"};
int seed=xi*37+zi*91;for(float x=x0+6;x<x1-3;x+=11.5f)for(float z=z0+6;z<z1-3;z+=12.5f){
float yaw=x-(CX[xi])<CX[xi+1]-x?90:270;
TryInfill(types[(seed++)%types.Length],new Vector3(x,0,z),yaw,block,new Rect(x0,z0,x1-x0,z1-z0));
}}
for(int zi=0;zi<2;zi++){var b=Group("Northbank Residential Infill "+zi,fillRoot);
foreach(var rect in new[]{new Rect(162,zi==0?368:461,28,zi==0?64:77)})for(float z=rect.yMin+8;z<rect.yMax-7;z+=13)TryInfill("BLD_RES_TownhouseRow_01",new Vector3(176,0,z),90,b,rect);}
CommitReference();return "Added buildings="+added+"; occupied footprints="+occupied.Count;
}
static void TryInfill(string type,Vector3 p,float yaw,Transform parent,Rect lot){
var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Generated+"/Buildings/"+type+".prefab");if(!prefab)return;
var raw=ProjectBounds(prefab);var q=Quaternion.Euler(0,yaw,0);var center=p+q*raw.center;var sz=raw.size;
if(Mathf.Abs(yaw%180)>1)sz=new Vector3(sz.z,sz.y,sz.x);var b=new Bounds(center,sz);
if(b.min.x<lot.xMin||b.max.x>lot.xMax||b.min.z<lot.yMin||b.max.z>lot.yMax||Reserved(b))return;
var expanded=b;expanded.Expand(new Vector3(1.4f,0,1.4f));if(occupied.Any(o=>o.Intersects(expanded)))return;
var test=Physics.OverlapBox(new Vector3(b.center.x,Mathf.Max(.5f,b.size.y*.5f),b.center.z),new Vector3(b.extents.x+.5f,Mathf.Max(.1f,b.size.y*.5f-.5f),b.extents.z+.5f),Quaternion.identity,~0,QueryTriggerInteraction.Collide);
if(test.Any(c=>c.gameObject.activeInHierarchy&&(c.isTrigger||c.bounds.max.y>.5f)))return;
var go=Place(type,p,yaw,parent);var lod=go.GetComponent<LODGroup>();if(lod){var levels=lod.GetLODs();foreach(var level in levels){}if(levels.Length>0){levels[levels.Length-1].screenRelativeTransitionHeight=.016f;lod.SetLODs(levels);}}
occupied.Add(expanded);added++;Physics.SyncTransforms();
}
static GameObject RefMesh(string name,Vector3[] v,int[] tri,Material mat,Transform parent,bool collide=false){
Folder(Generated+"/ReferenceCity");var mesh=new Mesh{name=name};mesh.vertices=v;mesh.triangles=tri;mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.uv=v.Select(p=>new Vector2(p.x*.1f,p.z*.1f)).ToArray();
AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Generated+"/ReferenceCity/"+name+".asset"));
var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;g.isStatic=true;if(collide)g.AddComponent<MeshCollider>().sharedMesh=mesh;return g;
}
static Vector3 Oval(Vector3 p,float rx,float rz,float angle,float y,bool organic){
float wave=organic?1+.09f*Mathf.Sin(angle*3+.5f)+.055f*Mathf.Cos(angle*5):1;
return p+new Vector3(Mathf.Cos(angle)*rx*wave,y,Mathf.Sin(angle)*rz*wave);}
static void DiskRing(string name,Vector3 p,float rx,float rz,float width,float y,Material mat,Transform parent,bool organic,bool disk=false){
if(disk){int segments=96;var fan=new Vector3[segments+1];fan[0]=p+Vector3.up*y;var triangles=new int[segments*3];for(int i=0;i<segments;i++){fan[i+1]=Oval(p,rx+width,rz+width,i*Mathf.PI*2/segments,y,organic);triangles[i*3]=0;triangles[i*3+1]=(i+1)%segments+1;triangles[i*3+2]=i+1;}RefMesh(name,fan,triangles,mat,parent);return;}
int n=96;var v=new Vector3[n*2];var tr=new int[n*6];for(int i=0;i<n;i++){float a=(float)i/n*Mathf.PI*2;v[i*2]=disk?p+new Vector3(0,y,0):Oval(p,rx,rz,a,y,organic);v[i*2+1]=Oval(p,rx+width,rz+width,a,y,organic);int j=(i+1)%n,k=i*6;
tr[k]=i*2;tr[k+1]=j*2+1;tr[k+2]=i*2+1;tr[k+3]=i*2;tr[k+4]=j*2;tr[k+5]=j*2+1;}RefMesh(name,v,tr,mat,parent);}
static GameObject ParkProp(string path,Vector3 p,float yaw,Transform parent){
var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!asset)throw new Exception("Missing park prop "+path);
var g=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent);g.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
var vertex=AssetDatabase.LoadAssetAtPath<Material>("Assets/_DivingInBangkok/Settings/SnapscapeStreetscape.mat");
foreach(var r in g.GetComponentsInChildren<Renderer>()){r.sharedMaterials=r.sharedMaterials.Select(m=>vertex).ToArray();r.gameObject.isStatic=true;}
var lod=g.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.01f,g.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();return g;}
public static string ReferenceParks(){
if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");InitReference();if(refRoot.Find("Northbank Garden District"))throw new Exception("Park already exists");
parkRoot=Group("Northbank Garden District",refRoot);parkTrees=0;benches=0;int retired=0;
var world=GameObject.Find("_World/MapRoot").transform;
foreach(var t in world.GetComponentsInChildren<Transform>().ToArray()){
if(!t.gameObject.activeInHierarchy||!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)||!InPark(t.position))continue;
var path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);if(path.Contains("BangkokV5/Buildings")){t.gameObject.SetActive(false);retired++;}}
var grass=Mat("Reference Park Lawn",new Color(.15f,.30f,.12f));var pathMat=Mat("Reference Park Promenade",new Color(.64f,.59f,.45f));var shore=Mat("Reference Lake Stone",new Color(.43f,.47f,.39f));var water=Mat("Reference Lake Water",new Color(.035f,.17f,.21f));water.SetFloat("_Smoothness",.82f);water.SetFloat("_Metallic",.18f);
string props="Assets/_DivingInBangkok/Models/Snapscape_City_Free_v1.0.0/Snapscape/City/Models/FBX/2_Props/";
var random=new System.Random(741);var lighting=UnityEngine.Object.FindFirstObjectByType<LightingController>();var so=new SerializedObject(lighting);
for(int k=0;k<ParkLots.Length;k++){var r=ParkLots[k];var center=new Vector3(r.center.x,0,r.center.y);var parcel=Group(k==1||k==2?"Lake Garden "+k:"Lawn Garden "+k,parkRoot);
Cube("Park Lawn",center+Vector3.up*.015f,new Vector3(r.width,.07f,r.height),grass,parcel,false);
bool lake=k==1||k==2;float rx=r.width*.28f,rz=r.height*.28f;
if(lake){DiskRing("Organic Lake",center,rx,rz,0,.085f,water,parcel,true,true);DiskRing("Lake Shore",center,rx,rz,1.5f,.09f,shore,parcel,true);DiskRing("Lakeside Promenade",center,rx+2,rz+2,2.5f,.10f,pathMat,parcel,true);}
else {DiskRing("Garden Oval Walk",center,r.width*.28f,r.height*.29f,2.4f,.10f,pathMat,parcel,false);DiskRing("Central Garden Plaza",center,0,0,7,.11f,pathMat,parcel,false,true);
Cube("Garden Cross Path",center+Vector3.up*.08f,new Vector3(r.width, .06f,2.6f),pathMat,parcel,false);}
for(int side=0;side<4;side++)for(int step=0;step<6;step++){
float t=(step+.5f)/6;Vector3 p=side<2?new Vector3(r.xMin+4+t*(r.width-8),0,side==0?r.yMin+4:r.yMax-4):new Vector3(side==2?r.xMin+4:r.xMax-4,0,r.yMin+4+t*(r.height-8));
var tree=ParkProp(props+"Greenery/Prop_Tree_Park_01.fbx",p,(float)random.NextDouble()*360,parcel);tree.transform.localScale=Vector3.one*(.8f+(float)random.NextDouble()*.4f);
var trunk=tree.AddComponent<CapsuleCollider>();trunk.radius=.2f;trunk.height=2.3f;trunk.center=new Vector3(0,1.1f,0);parkTrees++;}
for(int i=0;i<8;i++){float a=i*Mathf.PI/4;var p=Oval(center,rx+6,rz+6,a,0,lake);
ParkProp(props+"Seating/Prop_Bench_Metal_01.fbx",p,-a*Mathf.Rad2Deg+90,parcel);benches++;
var lamp=ParkProp(props+"Lighting/Prop_Lamp_Park_01.fbx",p+new Vector3(1.5f,0,0),0,parcel);
var lightGO=new GameObject("Park Lamp");lightGO.transform.SetParent(lamp.transform,false);lightGO.transform.localPosition=new Vector3(0,3.3f,0);var l=lightGO.AddComponent<Light>();l.type=LightType.Point;l.range=9;l.intensity=1.1f;l.color=new Color(1,.79f,.52f);l.shadows=LightShadows.None;Append(so.FindProperty("streetLights"),l);}
}
so.ApplyModifiedPropertiesWithoutUndo();CommitReference();return "Garden parcels=4; organic ponds=2; trees="+parkTrees+"; benches="+benches+"; retired houses="+retired;
}
public static string ReferenceAudit(){
var root=GameObject.Find("_World/MapRoot/Bangkok V5 City/"+ReviewRoot);if(!root)return "Missing reference root";
var sb=new System.Text.StringBuilder();var addedRoot=root.transform.Find("Urban Infill");int count=0,conflicts=0;
Physics.SyncTransforms();if(addedRoot)foreach(var building in addedRoot.GetComponentsInChildren<Transform>().Where(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject).Contains("BangkokV5/Buildings"))){
count++;var b=BoundsOf(building.gameObject);var center=new Vector3(b.center.x,Mathf.Max(1,b.size.y*.5f),b.center.z);var ext=new Vector3(Mathf.Max(.1f,b.extents.x-.3f),Mathf.Max(.1f,b.extents.y-.7f),Mathf.Max(.1f,b.extents.z-.3f));
if(Physics.OverlapBox(center,ext,Quaternion.identity,~0,QueryTriggerInteraction.Collide).Any(c=>!c.transform.IsChildOf(building)&&c.bounds.max.y>.5f))conflicts++;}
int missing=0,badMat=0;foreach(var t in root.GetComponentsInChildren<Transform>()){missing+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);foreach(var r in t.GetComponents<Renderer>())foreach(var m in r.sharedMaterials)if(!m||!m.shader||m.shader.name.Contains("InternalErrorShader"))badMat++;}
sb.AppendLine("Infill buildings="+count+" overlap conflicts="+conflicts+" missingScripts="+missing+" missingOrErrorMaterials="+badMat);return sb.ToString();
}
}
}