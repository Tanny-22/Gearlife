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
        private static void ReloadNetwork()
        {
            expansion=Expansion;world=expansion.parent;nodeRoot=expansion.Find("GPS Nodes");graph=UnityEngine.Object.FindFirstObjectByType<RoadGraph>();graphData=new SerializedObject(graph);
            junctions.Clear();foreach(float z in Z)foreach(float x in X)JunctionAt(x,z);JunctionAt(-48,48);
            var nodes=graphData.FindProperty("nodes");foreach(var j in junctions.Values)
            {
                for(int arm=0;arm<4;arm++){var d=Direction[arm];var left=Vector3.Cross(d,Vector3.up);for(int i=0;i<nodes.arraySize;i++){var t=(Transform)nodes.GetArrayElementAtIndex(i).FindPropertyRelative("point").objectReferenceValue;
                    if((t.position-(j.p+d*8.4f-left*2.85f)).sqrMagnitude<.01f)j.incoming[arm]=t;
                    if((t.position-(j.p+d*8.4f+left*2.85f)).sqrMagnitude<.01f)j.outgoing[arm]=t;}}
                j.signal=expansion.GetComponentsInChildren<IntersectionController>().FirstOrDefault(c=>(c.transform.position-j.p).sqrMagnitude<.01f);
            }
        }
        private sealed class Gate {public IntersectionController signal;public IntersectionController.Axis axis;public Transform entry,exit;}
        [MenuItem("Diving in Bangkok/City Expansion/2 - Traffic lanes")]
        public static void TrafficLanes()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");ReloadNetwork();
            if(expansion.Find("Traffic Routes"))throw new InvalidOperationException("Traffic expansion already authored.");
            var root=Group("Traffic Routes",expansion);var existing=UnityEngine.Object.FindObjectsByType<TrafficRoute>(FindObjectsSortMode.None);
            var outer=new List<Junction>();
            foreach(float z in Z)outer.Add(junctions[new Vector2(-48,z)]);
            foreach(float x in X.Skip(1))outer.Add(junctions[new Vector2(x,Z.Last())]);
            foreach(float z in Z.Reverse().Skip(1))outer.Add(junctions[new Vector2(X.Last(),z)]);
            foreach(float x in X.Reverse().Skip(1).Take(X.Length-2))outer.Add(junctions[new Vector2(x,Z[0])]);
            var first=CreateRoute("Route E - Northbank Outer",outer,root);
            var inner=new List<Junction>();foreach(float z in Z.Take(5))inner.Add(junctions[new Vector2(48,z)]);
            foreach(float x in new[]{102f,150f})inner.Add(junctions[new Vector2(x,298)]);
            foreach(float z in new[]{246f,198f,150f,102f})inner.Add(junctions[new Vector2(150,z)]);
            inner.Add(junctions[new Vector2(102,102)]);
            inner.Reverse();var second=CreateRoute("Route F - Commerce Loop",inner,root);
            foreach(var route in existing)InjectStops(route);
            var manager=UnityEngine.Object.FindFirstObjectByType<TrafficManager>();var so=new SerializedObject(manager);var routes=so.FindProperty("routes");int count=routes.arraySize;routes.arraySize+=2;
            routes.GetArrayElementAtIndex(count).objectReferenceValue=first;routes.GetArrayElementAtIndex(count+1).objectReferenceValue=second;
            so.FindProperty("targetVehicles").intValue=12;so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
        private static TrafficRoute CreateRoute(string name,List<Junction> cycle,Transform parent)
        {
            var root=Group(name,parent);var component=root.gameObject.AddComponent<TrafficRoute>();
            var points=new List<Transform>();var spawns=new List<Transform>();var gates=new List<Gate>();
            Func<Vector3,Transform> add=p=>{var t=Point("Lane "+points.Count,p+Vector3.up*.58f,root);points.Add(t);return t;};
            for(int i=0;i<cycle.Count;i++)
            {
                var a=cycle[i];var b=cycle[(i+1)%cycle.Count];var next=cycle[(i+2)%cycle.Count];
                int arm=Array.FindIndex(Direction,d=>Vector3.Dot(d,(b.p-a.p).normalized)>.99f);int back=(arm+2)%4;
                int exit=Array.FindIndex(Direction,d=>Vector3.Dot(d,(next.p-b.p).normalized)>.99f);
                if(!a.outgoing[arm]||!b.incoming[back]||!b.outgoing[exit])throw new InvalidOperationException("Disconnected traffic loop at "+b.p);
                if(i==0)add(a.outgoing[arm].position);
                spawns.Add(add((a.outgoing[arm].position+b.incoming[back].position)*.5f));
                var entry=add(b.incoming[back].position);foreach(var p in TurnCurve(b.incoming[back],b.outgoing[exit],Direction[arm],Direction[exit]))add(p);
                var output=add(b.outgoing[exit].position);
                if(b.signal)gates.Add(new Gate{signal=b.signal,axis=arm%2==0?IntersectionController.Axis.NorthSouth:IntersectionController.Axis.EastWest,entry=entry,exit=output});
            }
            // Last point repeats the first outgoing pose; remove it to avoid zero-length loop segments.
            if((points.Last().position-points[0].position).sqrMagnitude<.001f){var last=points.Last();foreach(var gate in gates)if(gate.exit==last)gate.exit=points[0];points.RemoveAt(points.Count-1);UnityEngine.Object.DestroyImmediate(last.gameObject);}
            WriteRoute(component,points,spawns,gates);return component;
        }
        private static void WriteRoute(TrafficRoute route,List<Transform> points,List<Transform> spawns,List<Gate> gates)
        {
            var so=new SerializedObject(route);var a=so.FindProperty("waypoints");a.arraySize=points.Count;for(int i=0;i<points.Count;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=points[i];
            a=so.FindProperty("spawnPoints");a.arraySize=spawns.Count;for(int i=0;i<spawns.Count;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=spawns[i];
            a=so.FindProperty("signalStops");a.arraySize=gates.Count;for(int i=0;i<gates.Count;i++){var e=a.GetArrayElementAtIndex(i);e.FindPropertyRelative("intersection").objectReferenceValue=gates[i].signal;e.FindPropertyRelative("approach").enumValueIndex=(int)gates[i].axis;e.FindPropertyRelative("stopPoint").objectReferenceValue=gates[i].entry;e.FindPropertyRelative("exitPoint").objectReferenceValue=gates[i].exit;}so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void InjectStops(TrafficRoute route)
        {
            var so=new SerializedObject(route);var a=so.FindProperty("waypoints");var points=new List<Transform>();for(int i=0;i<a.arraySize;i++)points.Add((Transform)a.GetArrayElementAtIndex(i).objectReferenceValue);
            var spawns=new List<Transform>();a=so.FindProperty("spawnPoints");for(int i=0;i<a.arraySize;i++)spawns.Add((Transform)a.GetArrayElementAtIndex(i).objectReferenceValue);
            var gates=new List<Gate>();a=so.FindProperty("signalStops");for(int i=0;i<a.arraySize;i++){var e=a.GetArrayElementAtIndex(i);gates.Add(new Gate{signal=(IntersectionController)e.FindPropertyRelative("intersection").objectReferenceValue,axis=(IntersectionController.Axis)e.FindPropertyRelative("approach").enumValueIndex,entry=(Transform)e.FindPropertyRelative("stopPoint").objectReferenceValue,exit=(Transform)e.FindPropertyRelative("exitPoint").objectReferenceValue});}
            foreach(var j in junctions.Values.Where(j=>j.signal))
            {
                if(gates.Any(g=>g.signal==j.signal))continue;int nearest=-1;float best=5;
                for(int i=0;i<points.Count;i++){float distance=Vector2.Distance(new Vector2(points[i].position.x,points[i].position.z),Key(j.p));if(distance<best){nearest=i;best=distance;}}
                if(nearest<0)continue;
                int before=nearest,after=nearest;for(int k=0;k<points.Count;k++){int index=(before-1+points.Count)%points.Count;if(FlatDistance(points[index].position,j.p)>8.87f)break;before=index;}
                for(int k=0;k<points.Count;k++){int index=(after+1)%points.Count;if(FlatDistance(points[index].position,j.p)>8.87f)break;after=index;}
                int previous=(before-1+points.Count)%points.Count,next=(after+1)%points.Count;
                var entryPos=CircleBoundary(points[previous].position,points[before].position,j.p,8.87f);
                var exitPos=CircleBoundary(points[next].position,points[after].position,j.p,8.87f);
                var entry=Point("Expansion Stop",entryPos,route.transform);var output=Point("Expansion Exit",exitPos,route.transform);
                var direction=(points[before].position-points[previous].position).normalized;
                var entryNext=points[before];points.Insert(after+1,output);int insert=points.IndexOf(entryNext);points.Insert(insert,entry);
                gates.Add(new Gate{signal=j.signal,axis=Mathf.Abs(direction.z)>Mathf.Abs(direction.x)?IntersectionController.Axis.NorthSouth:IntersectionController.Axis.EastWest,entry=entry,exit=output});
            }
            WriteRoute(route,points,spawns,gates);
        }
        private static float FlatDistance(Vector3 a,Vector3 b)=>Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
        private static Vector3 CircleBoundary(Vector3 outside,Vector3 inside,Vector3 center,float radius)
        {float low=0,high=1;for(int i=0;i<20;i++){float mid=(low+high)*.5f;if(FlatDistance(Vector3.Lerp(outside,inside,mid),center)>radius)low=mid;else high=mid;}return Vector3.Lerp(outside,inside,(low+high)*.5f);}
    }
}
