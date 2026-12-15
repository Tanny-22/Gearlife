using System;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
namespace DivingInBangkok.EditorTools{public static partial class BangkokV5City{
static readonly Vector3 CivicCenter=new Vector3(358,0,246);
static Vector3 Radial(float angle,float radius,float y=0){return CivicCenter+new Vector3(Mathf.Sin(angle)*radius,y,Mathf.Cos(angle)*radius);}
static int Arm(Vector3 p){var d=p-CivicCenter;return Mathf.Abs(d.x)>Mathf.Abs(d.z)?(d.x>0?1:3):(d.z>0?0:2);}
static List<Vector3> CivicPath(Transform from,Transform to){
int a=Arm(from.position),b=Arm(to.position);float entry=a*Mathf.PI*.5f+.32f,exit=b*Mathf.PI*.5f-.32f;while(exit<=entry)exit+=Mathf.PI*2;
var p=Radial(entry,32);var q=Radial(exit,32);var tangentIn=new Vector3(Mathf.Cos(entry),0,-Mathf.Sin(entry));var tangentOut=new Vector3(Mathf.Cos(exit),0,-Mathf.Sin(exit));
var curve=Bezier(from.position,from.position-D[a]*11,p-tangentIn*8,p,12);
int steps=Mathf.CeilToInt((exit-entry)*32/2);for(int i=1;i<=steps;i++)curve.Add(Radial(Mathf.Lerp(entry,exit,(float)i/steps),32));
curve.AddRange(Bezier(q,q+tangentOut*8,to.position-D[b]*11,to.position,12).Skip(1));return curve;
}
static GameObject CivicAnnulus(string name,float inner,float outer,float y,Material mat,Transform parent,bool collision){
int count=192;var v=new List<Vector3>();var tr=new List<int>();
if(inner<=0){v.Add(CivicCenter+Vector3.up*y);for(int i=0;i<count;i++)v.Add(Radial(i*Mathf.PI*2/count,outer,y));for(int i=0;i<count;i++){tr.Add(0);tr.Add(i+1);tr.Add((i+1)%count+1);}}
else{for(int i=0;i<count;i++){float a=i*Mathf.PI*2/count;v.Add(Radial(a,inner,y));v.Add(Radial(a,outer,y));}for(int i=0;i<count;i++){int a=i*2,b=(i+1)%count*2;tr.Add(a);tr.Add(a+1);tr.Add(b+1);tr.Add(a);tr.Add(b+1);tr.Add(b);}}
return RefMesh(name,v.ToArray(),tr.ToArray(),mat,parent,collision);
}
static GameObject CivicCylinder(string name,Vector3 p,float radius,float height,Material m,Transform parent){var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);g.name=name;g.transform.SetParent(parent,false);g.transform.position=p+Vector3.up*height*.5f;g.transform.localScale=new Vector3(radius*2,height*.5f,radius*2);g.GetComponent<Renderer>().sharedMaterial=m;g.isStatic=true;return g;}
public static string BuildCivicRoundabout(){
if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");RecoverSurfaceState();if(city.Find("Civic Roundabout"))throw new Exception("Roundabout already authored");
var root=Group("Civic Roundabout",city);var baseMat=Mat("Civic Limestone",new Color(.65f,.63f,.54f));var green=Mat("Civic Garden Green",new Color(.18f,.32f,.13f));int retired=0;
foreach(var t in city.GetComponentsInChildren<Transform>().ToArray()){
if(!t.gameObject.activeInHierarchy||!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))continue;
if(!PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject).Contains("BangkokV5/Buildings"))continue;
var b=BoundsOf(t.gameObject);var near=b.ClosestPoint(CivicCenter);near.y=0;if(Vector3.Distance(near,CivicCenter)<57){t.gameObject.SetActive(false);retired++;}}
foreach(var group in new[]{markRoot,city.Find("Junction Stop Lines"),city.Find("District Environment Details"),lightsRoot,city.Find("Bangkok Frontage")}){
if(!group)continue;foreach(Transform t in group)if(Vector3.ProjectOnPlane(t.position-CivicCenter,Vector3.up).magnitude<54&&t!=root)t.gameObject.SetActive(false);}
var signal=UnityEngine.Object.FindObjectsByType<IntersectionController>(FindObjectsSortMode.None).First(s=>Vector3.Distance(s.transform.position,CivicCenter)<1);
foreach(var route in UnityEngine.Object.FindObjectsByType<TrafficRoute>(FindObjectsSortMode.None)){var so=new SerializedObject(route);var gates=so.FindProperty("signalStops");for(int i=gates.arraySize-1;i>=0;i--)if(gates.GetArrayElementAtIndex(i).FindPropertyRelative("intersection").objectReferenceValue==signal)gates.DeleteArrayElementAtIndex(i);so.ApplyModifiedPropertiesWithoutUndo();}
signal.gameObject.SetActive(false);
foreach(var f in roadRoot.GetComponentsInChildren<MeshFilter>()){
if(f.name=="V5 Junction"&&Vector3.Distance(f.GetComponent<Renderer>().bounds.center,CivicCenter)<1){f.gameObject.SetActive(false);continue;}
if(f.name!="Surface avenue"&&f.name!="V5 Sidewalk")continue;var v=f.sharedMesh.vertices;if(v.Length<4)continue;
var start=(f.transform.TransformPoint(v[0])+f.transform.TransformPoint(v[1]))*.5f;
var end=(f.transform.TransformPoint(v[v.Length-2])+f.transform.TransformPoint(v[v.Length-1]))*.5f;
if(Mathf.Min(Vector3.ProjectOnPlane(start-CivicCenter,Vector3.up).magnitude,Vector3.ProjectOnPlane(end-CivicCenter,Vector3.up).magnitude)<18)f.gameObject.SetActive(false);}
foreach(var s in ss.Where(s=>Vector3.Distance(s.a.p,CivicCenter)<1||Vector3.Distance(s.b.p,CivicCenter)<1)){
var a=s.center[0];var b=s.center.Last();if(Vector3.Distance(a,CivicCenter)<18)a=CivicCenter+(a-CivicCenter).normalized*54;if(Vector3.Distance(b,CivicCenter)<18)b=CivicCenter+(b-CivicCenter).normalized*54;
var p=Bezier(a,Vector3.Lerp(a,b,.33f),Vector3.Lerp(a,b,.67f),b,Mathf.Max(8,Mathf.CeilToInt(Vector3.Distance(a,b)/3)));
Strip("Civic Approach Road",p,s.width,asphalt,root);
foreach(int side in new[]{-1,1})Strip("Civic Approach Footpath",Offset(p,side*(s.width*.5f+1.5f)).Select(x=>x+Vector3.up*.14f).ToList(),3,walk,root);
Dashes(p,0);
}
CivicAnnulus("Roundabout Pavement",25.8f,38,0,asphalt,root,true);
CivicAnnulus("Raised Garden Island",0,25.6f,.16f,green,root,true);
CivicAnnulus("Island Kerb",25.6f,26.3f,.18f,baseMat,root,true);
for(int a=0;a<4;a++){
float angle=a*Mathf.PI*.5f;
foreach(int offset in new[]{-1,1}){float start=angle+.22f,end=angle+Mathf.PI*.5f-.22f;if(offset<0)continue;var arc=new List<Vector3>();for(int i=0;i<=30;i++)arc.Add(Radial(Mathf.Lerp(start,end,(float)i/30),40,.14f));Strip("Roundabout Outer Walk",arc,3,walk,root);}
}
var nodes=graphSO.FindProperty("nodes");var ports=new List<Transform>();var incoming=new List<Transform>();var outgoingPorts=new List<Transform>();
for(int i=0;i<nodes.arraySize;i++){var n=nodes.GetArrayElementAtIndex(i);var p=(Transform)n.FindPropertyRelative("point").objectReferenceValue;if(Vector3.Distance(p.position,CivicCenter)>16)continue;int arm=Arm(p.position);var old=p.position-CivicCenter;var lateral=old-D[arm]*14;p.position=CivicCenter+D[arm]*54+lateral;ports.Add(p);if(n.FindPropertyRelative("exits").arraySize>1)incoming.Add(p);else outgoingPorts.Add(p);}
for(int i=0;i<nodes.arraySize;i++){
var n=nodes.GetArrayElementAtIndex(i);var from=(Transform)n.FindPropertyRelative("point").objectReferenceValue;var exits=n.FindPropertyRelative("exits");
for(int j=0;j<exits.arraySize;j++){var edge=exits.GetArrayElementAtIndex(j);var to=(Transform)edge.FindPropertyRelative("destination").objectReferenceValue;bool src=ports.Contains(from),dst=ports.Contains(to);if(!src&&!dst)continue;
var via=edge.FindPropertyRelative("via");List<Vector3> points;
if(src&&dst){points=CivicPath(from,to).Skip(1).Reverse().Skip(1).Reverse().ToList();edge.FindPropertyRelative("roadName").stringValue="Civic Monument Roundabout";}
else{points=new List<Vector3>();for(int k=0;k<via.arraySize;k++){var p=(Transform)via.GetArrayElementAtIndex(k).objectReferenceValue;if(Vector3.Distance(p.position,CivicCenter)>=54)points.Add(p.position);}}
via.arraySize=points.Count;for(int k=0;k<points.Count;k++)via.GetArrayElementAtIndex(k).objectReferenceValue=Point("Civic Route Curve",points[k],graphRoot);
}}
graphSO.ApplyModifiedPropertiesWithoutUndo();
foreach(var from in incoming)foreach(var to in outgoingPorts.Where(t=>Arm(t.position)!=Arm(from.position))){
var p=CivicPath(from,to);if((Arm(to.position)-Arm(from.position)+4)%4==1){Strip("Roundabout Entry",p.Take(13).ToList(),7,asphalt,root);Strip("Roundabout Exit",p.Skip(p.Count-13).ToList(),7,asphalt,root);}
}
CivicCylinder("Monument Plaza",CivicCenter,11,.25f,baseMat,root);CivicCylinder("Monument Base",CivicCenter+Vector3.up*.25f,5,1,baseMat,root);
Cube("Civic Monument Column",CivicCenter+Vector3.up*11,new Vector3(1.9f,19,1.9f),baseMat,root);
for(int i=0;i<4;i++){var p=Radial(i*Mathf.PI*.5f+Mathf.PI*.25f,4.4f);Cube("Monument Pedestal Wing",p+Vector3.up*3,new Vector3(1.6f,5,1.6f),baseMat,root);}
CivicCylinder("Monument Crown",CivicCenter+Vector3.up*20.5f,1.4f,.6f,baseMat,root);
for(int i=0;i<24;i++){float a=i*Mathf.PI*2/24;var p=Radial(a,32,.025f);var tangent=new Vector3(Mathf.Cos(a),0,-Mathf.Sin(a));var dash=Cube("Clockwise Circulation Dash",p,new Vector3(.16f,.015f,1.8f),paint,root,false);dash.transform.rotation=Quaternion.LookRotation(tangent);}
var template=GameObject.Find("_World/MapRoot/Night Lighting/Street Light 01");var lighting=new SerializedObject(UnityEngine.Object.FindFirstObjectByType<LightingController>());
for(int i=0;i<12;i++){float a=(i+.5f)*Mathf.PI/6;var lamp=UnityEngine.Object.Instantiate(template,root);lamp.name="Civic Streetlight";lamp.transform.position=Radial(a,43,.14f);lamp.transform.rotation=Quaternion.Euler(0,a*Mathf.Rad2Deg+180,0);var l=lamp.GetComponentInChildren<Light>();l.shadows=LightShadows.None;Append(lighting.FindProperty("streetLights"),l);var lens=lamp.transform.Find("Lamp Lens");if(lens)Append(lighting.FindProperty("litFixtures"),lens.GetComponent<Renderer>());}lighting.ApplyModifiedPropertiesWithoutUndo();
var trafficRoot=Group("Civic Circulation Traffic",root);var routeObj=Group("Clockwise Civic Circulation",trafficRoot);var routeComponent=routeObj.gameObject.AddComponent<TrafficRoute>();var waypoints=new List<Transform>();var spawn=new List<Transform>();for(int i=0;i<128;i++){var p=Point("Circulation Lane",Radial(i*Mathf.PI*2/128,32,.58f),routeObj);waypoints.Add(p);if(i%32==0)spawn.Add(p);}
WriteRoute(routeComponent,waypoints,spawn,new List<Tuple<IntersectionController,int,Transform,Transform>>());
var tm=new SerializedObject(UnityEngine.Object.FindFirstObjectByType<TrafficManager>());Append(tm.FindProperty("routes"),routeComponent);tm.ApplyModifiedPropertiesWithoutUndo();
var weather=new SerializedObject(UnityEngine.Object.FindFirstObjectByType<WeatherController>());foreach(var r in root.GetComponentsInChildren<Renderer>())if(r.name=="Roundabout Pavement"||r.name=="Civic Approach Road"||r.name=="Roundabout Entry"||r.name=="Roundabout Exit")Append(weather.FindProperty("roadRenderers"),r);weather.ApplyModifiedPropertiesWithoutUndo();
Physics.SyncTransforms();CommitReference();return "Roundabout authored: 4 approaches, 12 routed movements, clockwise radius32m, retired buildings="+retired;
}
}}