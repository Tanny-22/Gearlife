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
        private const string Base="Assets/_DivingInBangkok";
        private static readonly float[] X={-48,0,48,102,150,204};
        private static readonly float[] Z={102,150,198,246,298,352};
        private static readonly Vector3[] Direction={Vector3.forward,Vector3.right,Vector3.back,Vector3.left};
        private sealed class Junction
        {
            public Vector3 p;public bool existing;public Transform[] incoming=new Transform[4],outgoing=new Transform[4];
            public IntersectionController signal;
        }
        private static readonly Dictionary<Vector2,Junction> junctions=new Dictionary<Vector2,Junction>();
        private static readonly List<Tuple<Junction,Junction,bool>> segments=new List<Tuple<Junction,Junction,bool>>();
        private static RoadGraph graph;private static SerializedObject graphData;private static Transform world,expansion,roadRoot,nodeRoot,markRoot;
        private static Material asphalt,sidewalk,linePaint,ground;
        public static Transform Expansion=>GameObject.Find("_World/MapRoot/City Expansion 3x - Provisional").transform;
        private static Vector2 Key(Vector3 p)=>new Vector2(p.x,p.z);
        private static Transform Group(string name,Transform parent){var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}
        private static GameObject Cube(string name,Vector3 p,Vector3 size,Material mat,Transform parent,bool collision=true)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.position=p;go.transform.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=mat;go.isStatic=true;if(!collision)UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());return go;
        }
        private static Transform Point(string name,Vector3 p,Transform parent){var t=Group(name,parent);t.position=p;return t;}
        private static bool LinkExists(Transform from,Transform to)
        {var n=FindNode(from);var exits=n.FindPropertyRelative("exits");for(int i=0;i<exits.arraySize;i++)if(exits.GetArrayElementAtIndex(i).FindPropertyRelative("destination").objectReferenceValue==to)return true;return false;}
        private static SerializedProperty FindNode(Transform point)
        {var nodes=graphData.FindProperty("nodes");for(int i=0;i<nodes.arraySize;i++)if(nodes.GetArrayElementAtIndex(i).FindPropertyRelative("point").objectReferenceValue==point)return nodes.GetArrayElementAtIndex(i);throw new InvalidOperationException("GPS node not registered: "+point.name);}
        private static void Register(Transform point)
        {var nodes=graphData.FindProperty("nodes");int index=nodes.arraySize;nodes.arraySize++;var item=nodes.GetArrayElementAtIndex(index);item.FindPropertyRelative("point").objectReferenceValue=point;item.FindPropertyRelative("exits").arraySize=0;}
        private static void Link(Transform from,Transform to,Vector3[] via,RoadGraph.Turn turn,string road)
        {
            if(LinkExists(from,to))return;var exits=FindNode(from).FindPropertyRelative("exits");int index=exits.arraySize;exits.arraySize++;
            var e=exits.GetArrayElementAtIndex(index);e.FindPropertyRelative("destination").objectReferenceValue=to;e.FindPropertyRelative("turn").enumValueIndex=(int)turn;e.FindPropertyRelative("roadName").stringValue=road;
            var values=e.FindPropertyRelative("via");values.arraySize=via.Length;
            for(int i=0;i<via.Length;i++)values.GetArrayElementAtIndex(i).objectReferenceValue=Point("Curve "+road+" "+i,via[i],nodeRoot);
        }
        private static Transform Port(Vector3 p,string name)
        {
            var nodes=graphData.FindProperty("nodes");for(int i=0;i<nodes.arraySize;i++){var t=(Transform)nodes.GetArrayElementAtIndex(i).FindPropertyRelative("point").objectReferenceValue;if((t.position-p).sqrMagnitude<.01f)return t;}
            var result=Point(name,p,nodeRoot);Register(result);return result;
        }
        private static Junction JunctionAt(float x,float z,bool existing=false)
        {var key=new Vector2(x,z);if(!junctions.TryGetValue(key,out var j)){j=new Junction{p=new Vector3(x,0,z),existing=existing};junctions.Add(key,j);}return j;}
        private static void Connect(Junction a,Junction b,bool old=false)
        {
            var direction=(b.p-a.p).normalized;int d=Array.FindIndex(Direction,v=>Vector3.Dot(v,direction)>.99f);int reverse=(d+2)%4;
            foreach(var pair in new[]{Tuple.Create(a,d),Tuple.Create(b,reverse)})
            {
                var j=pair.Item1;int arm=pair.Item2;var away=Direction[arm];var left=Vector3.Cross(away,Vector3.up);
                j.incoming[arm]=Port(j.p+away*8.4f-left*2.85f,"3x In "+j.p+" "+arm);
                j.outgoing[arm]=Port(j.p+away*8.4f+left*2.85f,"3x Out "+j.p+" "+arm);
            }
            Link(a.outgoing[d],b.incoming[reverse],Array.Empty<Vector3>(),RoadGraph.Turn.None,"Northbank Avenue");
            Link(b.outgoing[reverse],a.incoming[d],Array.Empty<Vector3>(),RoadGraph.Turn.None,"Northbank Avenue");
            segments.Add(Tuple.Create(a,b,old));
            if(old)return;
            var mid=(a.p+b.p)*.5f;float length=Vector3.Distance(a.p,b.p)-12;bool north=Mathf.Abs(direction.z)>.5f;
            Cube("Drivable Road "+a.p+" - "+b.p,mid+Vector3.down*.1f,north?new Vector3(12,.2f,length):new Vector3(length,.2f,12),asphalt,roadRoot);
            var lateral=north?Vector3.right:Vector3.forward;
            foreach(int side in new[]{-1,1})Cube("Sidewalk",mid+lateral*(side*7.5f)+Vector3.down*.02f,north?new Vector3(3,.32f,length):new Vector3(length,.32f,3),sidewalk,roadRoot);
            for(float along=-length*.5f+3;along<length*.5f-1;along+=6)
                Cube("Centre Dash",mid+direction*along+Vector3.up*.012f,north?new Vector3(.12f,.012f,2.8f):new Vector3(2.8f,.012f,.12f),linePaint,markRoot,false);
        }
        private static Vector3[] TurnCurve(Transform input,Transform output,Vector3 inHeading,Vector3 outHeading)
        {
            if(Vector3.Dot(inHeading,outHeading)>.99f)return Array.Empty<Vector3>();
            var p=input.position;var q=output.position;var c1=p+inHeading*6;var c2=q-outHeading*6;var result=new Vector3[9];
            for(int k=1;k<=9;k++){float t=k/10f,u=1-t;result[k-1]=u*u*u*p+3*u*u*t*c1+3*u*t*t*c2+t*t*t*q;}return result;
        }
        [MenuItem("Diving in Bangkok/City Expansion/1 - Roads and GPS")]
        public static void RoadsAndGraph()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            world=GameObject.Find("_World/MapRoot").transform;if(world.Find("City Expansion 3x - Provisional"))throw new InvalidOperationException("Expansion already authored.");
            graph=UnityEngine.Object.FindFirstObjectByType<RoadGraph>();graphData=new SerializedObject(graph);
            expansion=Group("City Expansion 3x - Provisional",world);roadRoot=Group("Roads and Sidewalks",expansion);nodeRoot=Group("GPS Nodes",expansion);markRoot=Group("Road Markings",expansion);
            asphalt=world.Find("Roads").GetComponentInChildren<Renderer>().sharedMaterial;sidewalk=world.Find("Sidewalks").GetComponentInChildren<Renderer>().sharedMaterial;
            ground=world.Find("EnvironmentBoundaries/Continuous Ground").GetComponent<Renderer>().sharedMaterial;
            linePaint=world.Find("RoadMarkings").GetComponentsInChildren<Renderer>().First(r=>r.name.Contains("Line")||r.name.Contains("Dash")).sharedMaterial;
            Cube("Expanded Ground",new Vector3(77,-.32f,207),new Vector3(270,.4f,306),ground,expansion);
            // These former outer barriers are now internal seams, not obstacles across new roads.
            foreach(string path in new[]{"EnvironmentBoundaries/North Boundary","North Extension/Perimeter/North Boundary","North Extension/Perimeter/Avenue Perimeter"})
                foreach(var t in world.GetComponentsInChildren<Transform>(true).Where(t=>t.name==path.Split('/').Last()&&t.parent&&(path.Contains("EnvironmentBoundaries")?t.parent.name=="EnvironmentBoundaries":t.parent.name=="Perimeter")))t.gameObject.SetActive(false);
            junctions.Clear();segments.Clear();
            for(int zi=0;zi<Z.Length;zi++)for(int xi=0;xi<X.Length;xi++)JunctionAt(X[xi],Z[zi],zi==0&&xi>=1&&xi<=3);
            var westSeam=JunctionAt(-48,48,true);Connect(westSeam,JunctionAt(-48,102));
            for(int zi=0;zi<Z.Length;zi++)for(int xi=0;xi<X.Length-1;xi++)Connect(JunctionAt(X[xi],Z[zi]),JunctionAt(X[xi+1],Z[zi]),zi==0&&xi>=1&&xi<=2);
            for(int zi=0;zi<Z.Length-1;zi++)for(int xi=0;xi<X.Length;xi++)Connect(JunctionAt(X[xi],Z[zi]),JunctionAt(X[xi],Z[zi+1]));
            // Include all original approach ports at the four connection junctions.
            foreach(var j in junctions.Values.Where(j=>j.existing))for(int arm=0;arm<4;arm++)
            {
                var d=Direction[arm];var left=Vector3.Cross(d,Vector3.up);var nodes=graphData.FindProperty("nodes");
                for(int i=0;i<nodes.arraySize;i++){var t=(Transform)nodes.GetArrayElementAtIndex(i).FindPropertyRelative("point").objectReferenceValue;
                    if((t.position-(j.p+d*8.4f-left*2.85f)).sqrMagnitude<.01f)j.incoming[arm]=t;
                    if((t.position-(j.p+d*8.4f+left*2.85f)).sqrMagnitude<.01f)j.outgoing[arm]=t;}
            }
            var signalRoot=Group("Intersection Signals",expansion);
            var template=world.Find("Traffic Lights/North Intersection Signals").gameObject;
            foreach(var j in junctions.Values)
            {
                if(!j.existing)Cube("Junction "+j.p,j.p+Vector3.down*.1f,new Vector3(12,.2f,12),asphalt,roadRoot);
                for(int incoming=0;incoming<4;incoming++)if(j.incoming[incoming])for(int outgoing=0;outgoing<4;outgoing++)if(j.outgoing[outgoing]&&incoming!=outgoing)
                {
                    var heading=-Direction[incoming];var exit=Direction[outgoing];float side=Vector3.Cross(heading,exit).y;
                    var turn=Vector3.Dot(heading,exit)>.99f?RoadGraph.Turn.None:side<0?RoadGraph.Turn.Left:RoadGraph.Turn.Right;
                    Link(j.incoming[incoming],j.outgoing[outgoing],TurnCurve(j.incoming[incoming],j.outgoing[outgoing],heading,exit),turn,"Northbank District");
                }
                if(j.incoming.Count(p=>p)>=3)
                {
                    var signals=UnityEngine.Object.Instantiate(template,signalRoot);signals.name="Signals "+j.p;signals.transform.position=j.p;
                    j.signal=signals.GetComponent<IntersectionController>();var so=new SerializedObject(j.signal);so.FindProperty("crosswalk").objectReferenceValue=null;so.ApplyModifiedPropertiesWithoutUndo();
                    foreach(var signal in signals.GetComponentsInChildren<TrafficLight>())
                    {string n=signal.name;int arm=n.StartsWith("North")?2:n.StartsWith("South")?0:n.StartsWith("East")?3:1;if(!j.incoming[arm])signal.gameObject.SetActive(false);}
                }
            }
            graphData.ApplyModifiedPropertiesWithoutUndo();
            // Save before traffic/building phases, preserving all old graph nodes and mission stop bindings.
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("3x roads/GPS: "+segments.Count(s=>!s.Item3)+" road segments, "+junctions.Count+" junctions; original nodes preserved.");
        }
    }
}
