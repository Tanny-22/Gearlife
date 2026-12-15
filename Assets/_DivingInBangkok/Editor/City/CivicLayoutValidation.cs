using System;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;
namespace DivingInBangkok.EditorTools{
public static class CivicLayoutValidation{
public static string Geometry(){
var world=GameObject.Find("_World/MapRoot").transform;var graph=UnityEngine.Object.FindFirstObjectByType<RoadGraph>();var so=new SerializedObject(graph);var nodes=so.FindProperty("nodes");int samples=0,blocked=0,unsupported=0;var details=new Dictionary<string,int>();Physics.SyncTransforms();
for(int k=0;k<nodes.arraySize;k++){var node=nodes.GetArrayElementAtIndex(k);var a=(Transform)node.FindPropertyRelative("point").objectReferenceValue;var links=node.FindPropertyRelative("exits");
for(int e=0;e<links.arraySize;e++){var edge=links.GetArrayElementAtIndex(e);var pts=new List<Vector3>{a.position};var via=edge.FindPropertyRelative("via");for(int v=0;v<via.arraySize;v++)pts.Add(((Transform)via.GetArrayElementAtIndex(v).objectReferenceValue).position);pts.Add(((Transform)edge.FindPropertyRelative("destination").objectReferenceValue).position);
for(int i=1;i<pts.Count;i++){var d=pts[i]-pts[i-1];if(d.sqrMagnitude<.0001f)continue;int n=Mathf.Max(1,Mathf.CeilToInt(d.magnitude/2));
for(int j=0;j<n;j++){samples++;var p=Vector3.Lerp(pts[i-1],pts[i],(float)j/n);var hits=Physics.OverlapBox(p+Vector3.up*1.05f,new Vector3(1,.55f,2.25f),Quaternion.LookRotation(d),~0,QueryTriggerInteraction.Ignore).Where(c=>c.transform.IsChildOf(world)&&c.bounds.max.y>p.y+.4f).ToArray();
if(hits.Length>0){blocked++;foreach(var h in hits){var name=h.name+" ["+h.GetInstanceID()+"]";if(!details.ContainsKey(name))details[name]=0;details[name]++;}}
var support=Physics.RaycastAll(p+Vector3.up*.35f,Vector3.down,.75f,~0,QueryTriggerInteraction.Ignore).Any(h=>h.collider.transform.IsChildOf(world)&&Mathf.Abs(h.point.y-p.y)<.28f);if(!support){unsupported++;var key="UNSUPPORTED "+edge.FindPropertyRelative("roadName").stringValue+" "+p;if(!details.ContainsKey(key))details[key]=0;details[key]++;}
}}}}
return "Samples="+samples+" blocked="+blocked+" unsupported="+unsupported+"\n"+string.Join("\n",details.OrderByDescending(x=>x.Value).Take(30).Select(x=>x.Key+" count="+x.Value));}
public static string Connectivity(){
var g=UnityEngine.Object.FindFirstObjectByType<RoadGraph>();var so=new SerializedObject(g);int nodes=so.FindProperty("nodes").arraySize;var seen=new HashSet<int>{0};var q=new Queue<int>();q.Enqueue(0);while(q.Count>0){int n=q.Dequeue();foreach(var e in g.Edges.Where(e=>e.From==n))if(seen.Add(e.To))q.Enqueue(e.To);}
var stops=so.FindProperty("stops");int pass=0,fail=0;for(int i=0;i<stops.arraySize;i++)for(int j=0;j<stops.arraySize;j++){if(i==j)continue;var a=(Transform)stops.GetArrayElementAtIndex(i).FindPropertyRelative("missionPoint").objectReferenceValue;var b=(Transform)stops.GetArrayElementAtIndex(j).FindPropertyRelative("missionPoint").objectReferenceValue;int dest;Vector3 pos;RoadGraph.RoadSnap snap;var path=new List<Vector3>();RoadGraph.Turn turn;float tm,total;if(g.TrySnap(a.position,a.forward,60,0,out snap)&&g.TryGetDestination(b,out dest,out pos)&&g.TryPlan(snap,dest,path,out turn,out tm,out total))pass++;else fail++;}
return "Nodes="+nodes+" reachable="+seen.Count+" edges="+g.Edges.Count+" missionPairs="+pass+" failed="+fail;}
}
}