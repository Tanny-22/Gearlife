using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace DivingInBangkok.EditorTools {
public static partial class BangkokV5City {
sealed class J {public Vector3 p;public bool old;public float radius;public Transform[] ins=new Transform[4],outs=new Transform[4];public IntersectionController signal;}
sealed class S {public J a,b;public int arm;public float width;public List<Vector3> center,forward,reverse;}
static readonly Vector3[] D={Vector3.forward,Vector3.right,Vector3.back,Vector3.left};
static readonly Dictionary<Vector2,J> js=new Dictionary<Vector2,J>();
static readonly List<S> ss=new List<S>();
static Transform city,roadRoot,graphRoot,markRoot,lightsRoot;
static RoadGraph roadGraph;static SerializedObject graphSO;
static Material asphalt,walk,paint,soil,concrete;
static readonly float[] CX={204,282,358,442,532,624,744};
static readonly float[] CZ={-36,48,150,246,352,446,552};
static Vector2 Key(Vector3 p)=>new Vector2(p.x,p.z);
static Transform Point(string name,Vector3 p,Transform parent){var t=Group(name,parent);t.position=p;return t;}
static SerializedProperty Node(Transform t){var n=graphSO.FindProperty("nodes");for(int i=0;i<n.arraySize;i++)if(n.GetArrayElementAtIndex(i).FindPropertyRelative("point").objectReferenceValue==t)return n.GetArrayElementAtIndex(i);throw new Exception("Unregistered "+t.name);}
static Transform Register(string name,Vector3 p){var t=Point(name,p,graphRoot);var n=graphSO.FindProperty("nodes");int i=n.arraySize;n.arraySize++;var e=n.GetArrayElementAtIndex(i);e.FindPropertyRelative("point").objectReferenceValue=t;e.FindPropertyRelative("exits").arraySize=0;return t;}
static Transform Existing(Vector3 p){var n=graphSO.FindProperty("nodes");for(int i=0;i<n.arraySize;i++){var t=(Transform)n.GetArrayElementAtIndex(i).FindPropertyRelative("point").objectReferenceValue;if((t.position-p).sqrMagnitude<.01f)return t;}return null;}
static void Link(Transform from,Transform to,IEnumerable<Vector3> via,RoadGraph.Turn turn,string name){
var a=Node(from).FindPropertyRelative("exits");for(int k=0;k<a.arraySize;k++)if(a.GetArrayElementAtIndex(k).FindPropertyRelative("destination").objectReferenceValue==to)return;
int i=a.arraySize;a.arraySize++;var e=a.GetArrayElementAtIndex(i);e.FindPropertyRelative("destination").objectReferenceValue=to;e.FindPropertyRelative("turn").enumValueIndex=(int)turn;e.FindPropertyRelative("roadName").stringValue=name;var v=via.ToArray();var ar=e.FindPropertyRelative("via");ar.arraySize=v.Length;for(int k=0;k<v.Length;k++)ar.GetArrayElementAtIndex(k).objectReferenceValue=Point("Route curve",v[k],graphRoot);}
static J Junction(float x,float z,bool old=false){var key=new Vector2(x,z);if(js.TryGetValue(key,out var j))return j;j=new J{p=new Vector3(x,0,z),old=old,radius=old?8.4f:14};js[key]=j;
if(old){for(int arm=0;arm<4;arm++){var left=Vector3.Cross(D[arm],Vector3.up);j.ins[arm]=Existing(j.p+D[arm]*8.4f-left*2.85f);j.outs[arm]=Existing(j.p+D[arm]*8.4f+left*2.85f);}j.signal=UnityEngine.Object.FindObjectsByType<IntersectionController>(FindObjectsSortMode.None).FirstOrDefault(s=>(s.transform.position-j.p).sqrMagnitude<.01f);}
else Cube("V5 Junction",j.p+Vector3.down*.1f,new Vector3(28,.2f,28),asphalt,roadRoot);
return j;}
static List<Vector3> Bezier(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int steps){var points=new List<Vector3>();for(int i=0;i<=steps;i++){float t=(float)i/steps,u=1-t;points.Add(u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d);}return points;}
static Vector3 Tangent(List<Vector3> p,int i){return (p[Mathf.Min(p.Count-1,i+1)]-p[Mathf.Max(0,i-1)]).normalized;}
static List<Vector3> Offset(List<Vector3> p,float amount){var list=new List<Vector3>();for(int i=0;i<p.Count;i++){var tangent=Tangent(p,i);list.Add(p[i]+Vector3.Cross(tangent,Vector3.up).normalized*amount);}return list;}
static GameObject Strip(string name,List<Vector3> p,float width,Material mat,Transform parent,bool collision=true){
var g=new GameObject(name);g.transform.SetParent(parent,false);var verts=new Vector3[p.Count*2];var uv=new Vector2[verts.Length];var tris=new int[(p.Count-1)*6];float along=0;
for(int i=0;i<p.Count;i++){if(i>0)along+=Vector3.Distance(p[i-1],p[i]);var side=Vector3.Cross(Vector3.up,Tangent(p,i)).normalized*width*.5f;verts[i*2]=p[i]-side;verts[i*2+1]=p[i]+side;uv[i*2]=new Vector2(0,along);uv[i*2+1]=new Vector2(1,along);if(i<p.Count-1){int k=i*6,n=i*2;tris[k]=n;tris[k+1]=n+2;tris[k+2]=n+1;tris[k+3]=n+1;tris[k+4]=n+2;tris[k+5]=n+3;}}
var mesh=new Mesh{name=name};mesh.vertices=verts;mesh.uv=uv;mesh.triangles=tris;mesh.RecalculateNormals();mesh.RecalculateBounds();Folder(Generated+"/RoadMeshes");AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Generated+"/RoadMeshes/"+name+".asset"));g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;if(collision)g.AddComponent<MeshCollider>().sharedMesh=mesh;g.isStatic=true;return g;
}
static void Dashes(List<Vector3> points,float lateral){
var p=Offset(points,lateral);float accumulator=0;for(int i=1;i<p.Count;i++){var v=p[i]-p[i-1];float len=v.magnitude;for(float d=accumulator;d<len;d+=7){var c=p[i-1]+v.normalized*d;var dash=Cube("Lane dash",c+Vector3.up*.018f,new Vector3(.12f,.012f,2.6f),paint,markRoot,false);dash.transform.rotation=Quaternion.LookRotation(v);}accumulator=Mathf.Repeat(accumulator-len,7);}
}
static void Connect(J a,J b,float width){
var delta=b.p-a.p;int arm=Mathf.Abs(delta.x)>Mathf.Abs(delta.z)?(delta.x>0?1:3):(delta.z>0?0:2);int back=(arm+2)%4;var dir=D[arm];if(a.old||b.old)width=12;float lane=width>=21?8.75f:width>=14?5.25f:width<11?2.5f:2.85f;
foreach(var pair in new[]{Tuple.Create(a,arm),Tuple.Create(b,back)}){var j=pair.Item1;int d=pair.Item2;var left=Vector3.Cross(D[d],Vector3.up);if(!j.outs[d])j.outs[d]=Register("V5 Out",j.p+D[d]*j.radius+left*lane);if(!j.ins[d])j.ins[d]=Register("V5 In",j.p+D[d]*j.radius-left*lane);}
var start=a.p+dir*a.radius;var end=b.p-dir*b.radius;float length=Vector3.Distance(start,end);var center=Bezier(start,start+dir*length*.32f,end-dir*length*.32f,end,Mathf.Max(8,Mathf.CeilToInt(length/4)));
var forward=Offset(center,lane);forward[0]=a.outs[arm].position;forward[forward.Count-1]=b.ins[back].position;
var reverse=Offset(center,-lane);reverse.Reverse();reverse[0]=b.outs[back].position;reverse[reverse.Count-1]=a.ins[arm].position;
Link(a.outs[arm],b.ins[back],forward.Skip(1).Take(forward.Count-2),RoadGraph.Turn.None,"V5 City Avenue");Link(b.outs[back],a.ins[arm],reverse.Skip(1).Take(reverse.Count-2),RoadGraph.Turn.None,"V5 City Avenue");
Strip("Surface avenue",center,width,asphalt,roadRoot);
foreach(int sign in new[]{-1,1})Strip("V5 Sidewalk",Offset(center,sign*(width*.5f+1.5f)).Select(p=>p+Vector3.up*.14f).ToList(),3,walk,roadRoot);
Dashes(center,0);if(width>=14){Dashes(center,3.5f);Dashes(center,-3.5f);}if(width>=21){Dashes(center,7);Dashes(center,-7);}
ss.Add(new S{a=a,b=b,arm=arm,width=width,center=center,forward=forward,reverse=reverse});
}
static List<Vector3> Turn(J j,int entry,int exit){var a=j.ins[entry].position;var d=j.outs[exit].position;var incoming=-D[entry];var outgoing=D[exit];if(Vector3.Dot(incoming,outgoing)>.99f)return new List<Vector3>{a,d};return Bezier(a,a+incoming*j.radius*.85f,d-outgoing*j.radius*.85f,d,12);}
static void CompleteJunctions(){
var template=GameObject.Find("_World/MapRoot/Traffic Lights/North Intersection Signals");
foreach(var j in js.Values){int degree=j.ins.Count(t=>t);if(degree>=3&&!j.signal){var copy=UnityEngine.Object.Instantiate(template,city);copy.name="V5 Intersection Signals";copy.transform.position=j.p;copy.transform.localScale=new Vector3(2.2f,1,2.2f);j.signal=copy.GetComponent<IntersectionController>();var so=new SerializedObject(j.signal);so.FindProperty("crosswalk").objectReferenceValue=null;so.FindProperty("conflictHalfSize").vector3Value=new Vector3(13,1,13);so.ApplyModifiedPropertiesWithoutUndo();}
for(int from=0;from<4;from++)if(j.ins[from])for(int to=0;to<4;to++)if(to!=from&&j.outs[to]){var curve=Turn(j,from,to);float sign=Vector3.Cross(-D[from],D[to]).y;var turn=Mathf.Abs(sign)<.1f?RoadGraph.Turn.None:sign<0?RoadGraph.Turn.Left:RoadGraph.Turn.Right;Link(j.ins[from],j.outs[to],curve.Skip(1).Take(curve.Count-2),turn,"V5 City Junction");}}
}
static void AddLamps(){
var template=GameObject.Find("_World/MapRoot/Night Lighting/Street Light 01");var lighting=UnityEngine.Object.FindFirstObjectByType<LightingController>();var so=new SerializedObject(lighting);
foreach(var s in ss){for(int i=1;i<=2;i++){int ix=(s.center.Count-1)*i/3;var p=s.center[ix];var d=Tangent(s.center,ix);var copy=UnityEngine.Object.Instantiate(template,lightsRoot);copy.name="V5 Streetlight";copy.transform.position=p+Vector3.Cross(d,Vector3.up)*(s.width*.5f+1.4f)+Vector3.up*.15f;copy.transform.rotation=Quaternion.LookRotation(d);var l=copy.GetComponentInChildren<Light>();l.shadows=LightShadows.None;Append(so.FindProperty("streetLights"),l);Append(so.FindProperty("litFixtures"),copy.transform.Find("Lamp Lens").GetComponent<Renderer>());}}
so.ApplyModifiedPropertiesWithoutUndo();}
static void Append(SerializedProperty p,UnityEngine.Object o){int i=p.arraySize;p.arraySize++;p.GetArrayElementAtIndex(i).objectReferenceValue=o;}
static string District(float x,float z){if(z<48)return "Industrial";if(z<246&&x>=532)return "Residential";if(z>=352&&x<532)return "Business";if(z>=352)return "Mixed Use";if(x>=442)return "Public Services";return "Commercial";}
static readonly Dictionary<string,string[]> Catalog=new Dictionary<string,string[]>{
{"Industrial",new[]{"BLD_GEN_Warehouse_01","BLD_GEN_Garage_01","BLD_COM_Repair_01"}},
{"Residential",new[]{"BLD_RES_FamilyHouse_01","BLD_RES_WoodHouse_01","BLD_RES_TownhouseRow_01","BLD_RES_RentalApartment_01","BLD_RES_CarportHouse_01","BLD_RES_Dormitory_01"}},
{"Business",new[]{"BLD_URB_GlassTower_01","BLD_URB_Headquarters_01","BLD_URB_Office_01","BLD_URB_Hotel_01","BLD_URB_Mall_01"}},
{"Mixed Use",new[]{"BLD_URB_MixedResidential_01","BLD_URB_Condo_01","BLD_URB_MixedOffice_01","BLD_URB_Hotel_01","BLD_URB_Commercial_01"}},
{"Public Services",new[]{"BLD_URB_Hospital_01","BLD_URB_Government_01","BLD_URB_Parking_01","BLD_GEN_Garage_01"}},
{"Commercial",new[]{"BLD_COM_NoodleShop_01","BLD_COM_Pharmacy_01","BLD_COM_Convenience_01","BLD_COM_Cafe_01","BLD_COM_Restaurant_01","BLD_COM_Corner_01","BLD_COM_OldShophouse_01"}}
};
static bool Reserved(Bounds b){if(b.min.x<486&&b.max.x>454&&b.min.z<560&&b.max.z> -50)return true;if(b.min.x<758&&b.max.x>470&&b.min.z<534&&b.max.z>506)return true;return false;}
static void Lots(){
var districts=new Dictionary<string,Transform>();foreach(string name in Catalog.Keys)districts[name]=Group(name,city);
int count=0;
for(int z=0;z<CZ.Length-1;z++)for(int x=0;x<CX.Length-1;x++){
float minZ=Mathf.Max(Junction(CX[x],CZ[z]).p.z,Junction(CX[x+1],CZ[z]).p.z)+21;
float maxZ=Mathf.Min(Junction(CX[x],CZ[z+1]).p.z,Junction(CX[x+1],CZ[z+1]).p.z)-21;
float minX=CX[x]+20,maxX=CX[x+1]-20;if(maxZ-minZ<20)continue;string zone=District((minX+maxX)*.5f,(minZ+maxZ)*.5f);
var lot=Group(zone+" Block "+x+"-"+z,districts[zone]);var types=Catalog[zone];int style=x+z*7;
float stride=zone=="Commercial"?13:zone=="Residential"?22:31;
for(float px=minX+15;px<maxX-8;px+=stride)for(float pz=minZ+13;pz<maxZ-9;pz+=zone=="Commercial"?24:31){
string type=types[(style+count)%types.Length];var data=InventoryData.assets.First(a=>a.name==type);float w=data.dimensionsUnity[0],d=data.dimensionsUnity[2];
var b=new Bounds(new Vector3(px,0,pz),new Vector3(w,1,d));if(b.min.x<minX||b.max.x>maxX||b.min.z<minZ||b.max.z>maxZ||Reserved(b))continue;
Place(type,new Vector3(px,.0f,pz),(style%2)*180,lot);count++;
}
}
for(int x=0;x<3;x++)for(int z=0;z<2;z++){float px=new[]{-24f,96f,177f}[x],pz=399+z*101;var root=Group("North Residential Block",districts["Residential"]);Place("BLD_RES_ModernHouse_01",new Vector3(px,0,pz),0,root);Place("BLD_RES_TownhouseRow_01",new Vector3(px-17,0,pz+20),180,root);count+=2;}
SessionState.SetInt("V5NewBuildings",count);
}
static J At(float x,float z)=>js[new Vector2(x,z)];
public static void SurfaceCity(){
if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");
var world=GameObject.Find("_World/MapRoot").transform;if(world.Find("Bangkok V5 City"))throw new Exception("V5 already exists");
city=Group("Bangkok V5 City",world);roadRoot=Group("Surface Roads",city);graphRoot=Group("Navigation",city);markRoot=Group("Lane Markings",city);lightsRoot=Group("World Lights",city);
roadGraph=UnityEngine.Object.FindFirstObjectByType<RoadGraph>();graphSO=new SerializedObject(roadGraph);js.Clear();ss.Clear();
asphalt=world.Find("Roads").GetComponentInChildren<Renderer>().sharedMaterial;walk=world.Find("Sidewalks").GetComponentInChildren<Renderer>().sharedMaterial;soil=world.Find("EnvironmentBoundaries/Continuous Ground").GetComponent<Renderer>().sharedMaterial;paint=Mat("V5 Lane White",new Color(.82f,.83f,.77f));concrete=Mat("V5 Bridge Concrete",new Color(.45f,.46f,.43f));
Cube("East Urban Ground",new Vector3(486,-.32f,255),new Vector3(548,.4f,626),soil,city);Cube("North Urban Ground",new Vector3(77,-.32f,464),new Vector3(270,.4f,208),soil,city);
var oldBounds=world.Find("City Expansion 3x - Provisional/Outer Boundary");if(oldBounds)oldBounds.gameObject.SetActive(false);
for(int z=0;z<CZ.Length;z++)for(int x=0;x<CX.Length;x++){bool old=x==0&&(z==2||z==3||z==4);var j=Junction(CX[x],CZ[z],old);if(z==5&&x>=3&&x<=5)j.p.z+=x==3?20:x==4?36:24;}
for(int z=0;z<CZ.Length;z++)for(int x=0;x<CX.Length-1;x++){if(z==1&&x==3)continue;Connect(At(CX[x],CZ[z]),At(CX[x+1],CZ[z]),z>=4?22:z==2?14:12);}
for(int x=0;x<CX.Length;x++)for(int z=0;z<CZ.Length-1;z++){if(x==0&&z>=2&&z<=3)continue;if(x==5&&z==5)continue;Connect(At(CX[x],CZ[z]),At(CX[x],CZ[z+1]),x==3||x==5?22:x>=4&&z<3?10:12);}
foreach(float x in new[]{-48f,48f,150f}){Junction(x,352,true);Junction(x,446);Junction(x,552);Connect(At(x,352),At(x,446),12);Connect(At(x,446),At(x,552),10);}
foreach(float z in new[]{446f,552f}){Connect(At(-48,z),At(48,z),12);Connect(At(48,z),At(150,z),12);Connect(At(150,z),At(204,z),12);}
CompleteJunctions();graphSO.ApplyModifiedPropertiesWithoutUndo();Lots();AddLamps();TrafficLoops();WeatherRoads();
Cube("Northern Construction Boundary",new Vector3(351, .5f,567),new Vector3(818,1.2f,1.5f),concrete,city);
Cube("Eastern Closure",new Vector3(759,.5f,255),new Vector3(1.5f,1.2f,626),concrete,city);
Cube("Southern Closure",new Vector3(486,.5f,-57),new Vector3(548,1.2f,1.5f),concrete,city);
Cube("Western Boundary",new Vector3(-57,.5f,311),new Vector3(1.5f,1.2f,514),concrete,city);
AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
Debug.Log("V5 surface districts saved. "+ss.Count+" road segments and "+SessionState.GetInt("V5NewBuildings",0)+" buildings.");
}
static void WeatherRoads(){var w=UnityEngine.Object.FindFirstObjectByType<WeatherController>();var so=new SerializedObject(w);foreach(var r in roadRoot.GetComponentsInChildren<Renderer>())if(r.name=="Surface avenue"||r.name=="V5 Junction")Append(so.FindProperty("roadRenderers"),r);so.ApplyModifiedPropertiesWithoutUndo();}
static void TrafficLoops(){
var root=Group("District Traffic Routes",city);var traffic=UnityEngine.Object.FindFirstObjectByType<TrafficManager>();var manager=new SerializedObject(traffic);
var loops=new[]{new[]{0,3,0,1},new[]{1,3,2,4},new[]{4,6,0,3},new[]{1,3,4,6},new[]{3,6,4,6},new[]{3,5,2,4}};
int index=0;foreach(var box in loops){var cycle=new List<J>();int x0=box[0],x1=box[1],z0=box[2],z1=box[3];for(int x=x0;x<=x1;x++)cycle.Add(At(CX[x],CZ[z0]));for(int z=z0+1;z<=z1;z++)cycle.Add(At(CX[x1],CZ[z]));for(int x=x1-1;x>=x0;x--)cycle.Add(At(CX[x],CZ[z1]));for(int z=z1-1;z>z0;z--)cycle.Add(At(CX[x0],CZ[z]));var route=TrafficCycle("V5 District Route "+index++,cycle,root);Append(manager.FindProperty("routes"),route);}
manager.FindProperty("targetVehicles").intValue=16;manager.ApplyModifiedPropertiesWithoutUndo();
}
static TrafficRoute TrafficCycle(string name,List<J> cycle,Transform parent){
var root=Group(name,parent);var route=root.gameObject.AddComponent<TrafficRoute>();var points=new List<Transform>();var spawns=new List<Transform>();var gates=new List<Tuple<IntersectionController,int,Transform,Transform>>();
Func<Vector3,Transform> add=p=>{var t=Point("Lane waypoint",p+Vector3.up*.58f,root);points.Add(t);return t;};
for(int i=0;i<cycle.Count;i++){var a=cycle[i];var b=cycle[(i+1)%cycle.Count];var c=cycle[(i+2)%cycle.Count];var segment=ss.FirstOrDefault(s=>(s.a==a&&s.b==b)||(s.a==b&&s.b==a));
if(segment==null)throw new Exception("Traffic loop lacks segment "+a.p+" -> "+b.p);
var line=segment.a==a?segment.forward:segment.reverse;int arm=segment.a==a?segment.arm:(segment.arm+2)%4;int back=(arm+2)%4;var next=ss.First(s=>(s.a==b&&s.b==c)||(s.a==c&&s.b==b));int exit=next.a==b?next.arm:(next.arm+2)%4;
if(points.Count==0)add(line[0]);for(int p=1;p<line.Count-1;p++){var t=add(line[p]);if(p==line.Count/2)spawns.Add(t);}var entry=add(line.Last());var curve=Turn(b,back,exit);foreach(var p in curve.Skip(1).Take(curve.Count-2))add(p);var output=add(curve.Last());if(b.signal)gates.Add(Tuple.Create(b.signal,arm%2,entry,output));}
if((points.Last().position-points[0].position).sqrMagnitude<.01f){var last=points.Last();foreach(var gate in gates.ToArray())if(gate.Item4==last){gates.Remove(gate);gates.Add(Tuple.Create(gate.Item1,gate.Item2,gate.Item3,points[0]));}points.RemoveAt(points.Count-1);UnityEngine.Object.DestroyImmediate(last.gameObject);}
WriteRoute(route,points,spawns,gates);return route;
}
static void WriteRoute(TrafficRoute route,List<Transform> points,List<Transform> spawns,List<Tuple<IntersectionController,int,Transform,Transform>> gates){
var so=new SerializedObject(route);var a=so.FindProperty("waypoints");a.arraySize=points.Count;for(int i=0;i<points.Count;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=points[i];a=so.FindProperty("spawnPoints");a.arraySize=spawns.Count;for(int i=0;i<spawns.Count;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=spawns[i];a=so.FindProperty("signalStops");a.arraySize=gates.Count;for(int i=0;i<gates.Count;i++){var e=a.GetArrayElementAtIndex(i);e.FindPropertyRelative("intersection").objectReferenceValue=gates[i].Item1;e.FindPropertyRelative("approach").enumValueIndex=gates[i].Item2==0?0:1;e.FindPropertyRelative("stopPoint").objectReferenceValue=gates[i].Item3;e.FindPropertyRelative("exitPoint").objectReferenceValue=gates[i].Item4;}so.ApplyModifiedPropertiesWithoutUndo();}
}}
