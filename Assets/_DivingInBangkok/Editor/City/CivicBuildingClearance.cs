using System;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;
namespace DivingInBangkok.EditorTools{
public static class CivicBuildingClearance{
sealed class LaneBox{public Vector3 p;public Quaternion q;public Bounds bounds;}
static List<LaneBox> lanes;static Transform world;static BoxCollider probe;static readonly Vector3 half=new Vector3(1,.55f,2.25f);
static bool Conflict(Collider a,out Vector3 correction){
correction=Vector3.zero;bool bad=false;
foreach(var b in Physics.OverlapBox(a.bounds.center,a.bounds.extents,Quaternion.identity,~0,QueryTriggerInteraction.Ignore)){
if(a==b||!b.transform.IsChildOf(world)||b.bounds.max.y<.5f||b.transform.IsChildOf(a.transform)||a.transform.IsChildOf(b.transform))continue;
Vector3 direction;float distance;if(Physics.ComputePenetration(a,a.transform.position,a.transform.rotation,b,b.transform.position,b.transform.rotation,out direction,out distance)&&distance>.15f){bad=true;correction+=direction*(distance+.4f);}}
return bad;}
static bool ClearOfLanes(Collider a){
foreach(var lane in lanes){if(!a.bounds.Intersects(lane.bounds))continue;Vector3 direction;float distance;if(Physics.ComputePenetration(a,a.transform.position,a.transform.rotation,probe,lane.p,lane.q,out direction,out distance)&&distance>.02f)return false;}return true;}
public static string Resolve(){
if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");world=GameObject.Find("_World/MapRoot").transform;lanes=new List<LaneBox>();
var ns=new SerializedObject(UnityEngine.Object.FindFirstObjectByType<RoadGraph>()).FindProperty("nodes");
foreach(SerializedProperty n in ns)foreach(SerializedProperty e in n.FindPropertyRelative("exits")){
var points=new List<Vector3>{((Transform)n.FindPropertyRelative("point").objectReferenceValue).position};foreach(SerializedProperty v in e.FindPropertyRelative("via"))points.Add(((Transform)v.objectReferenceValue).position);points.Add(((Transform)e.FindPropertyRelative("destination").objectReferenceValue).position);
for(int i=1;i<points.Count;i++){var d=points[i]-points[i-1];if(d.sqrMagnitude<.001f)continue;int count=Mathf.Max(1,Mathf.CeilToInt(d.magnitude/2));var q=Quaternion.LookRotation(d);var right=q*Vector3.right;var up=q*Vector3.up;var forward=q*Vector3.forward;var ext=new Vector3(Mathf.Abs(right.x)*half.x+Mathf.Abs(up.x)*half.y+Mathf.Abs(forward.x)*half.z,Mathf.Abs(right.y)*half.x+Mathf.Abs(up.y)*half.y+Mathf.Abs(forward.y)*half.z,Mathf.Abs(right.z)*half.x+Mathf.Abs(up.z)*half.y+Mathf.Abs(forward.z)*half.z);
for(int j=0;j<count;j++){var p=Vector3.Lerp(points[i-1],points[i],(float)j/count)+Vector3.up*1.05f;lanes.Add(new LaneBox{p=p,q=q,bounds=new Bounds(p,ext*2)});}}}
var g=new GameObject("Temporary Lane Clearance Probe");probe=g.AddComponent<BoxCollider>();probe.size=half*2;probe.isTrigger=true;
var buildings=world.GetComponentsInChildren<Collider>().Where(c=>c.enabled&&(c.name.StartsWith("BLD_")||c.name=="V5 Custom Architecture")).ToArray();
var random=new System.Random(11911);int moved=0,unresolved=0;
try{foreach(var a in buildings){Vector3 correction;if(!Conflict(a,out correction))continue;var start=a.transform.position;bool success=false;
for(int attempt=0;attempt<90;attempt++){
Vector3 delta;
if(attempt==0)delta=Vector3.ProjectOnPlane(correction,Vector3.up);
else{float angle=(float)random.NextDouble()*Mathf.PI*2;float radius=1+(float)random.NextDouble()*7;delta=new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);}
a.transform.position=start+delta;Physics.SyncTransforms();Vector3 other;
if(Conflict(a,out other)||!ClearOfLanes(a))continue;success=true;moved++;break;}
if(!success){a.transform.position=start;Physics.SyncTransforms();unresolved++;}}
}finally{UnityEngine.Object.DestroyImmediate(g);}
var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "Building clearance moves="+moved+" unresolved="+unresolved;
}
}
}