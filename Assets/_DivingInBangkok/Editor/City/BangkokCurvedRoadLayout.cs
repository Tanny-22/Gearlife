using System;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;
namespace DivingInBangkok.EditorTools{public static partial class BangkokV5City{
public static Vector3 OrganicRoadPoint(Vector3 p){
float u=(p.x-204)/540f,v=(p.z+36)/588f;if(u<=0||u>=1||v<=0||v>=1)return p;
float envelope=Mathf.Sin(Mathf.PI*u)*Mathf.Sin(Mathf.PI*v);float civic=Mathf.SmoothStep(0,1,Mathf.InverseLerp(68,155,Vector3.ProjectOnPlane(p-CivicCenter,Vector3.up).magnitude));
float dx=48*Mathf.Sin(2*Mathf.PI*v+.32f*Mathf.Sin(Mathf.PI*u))*envelope*civic;
float dz=36*Mathf.Sin(2*Mathf.PI*u+.55f)*envelope*civic;
return p+new Vector3(dx,0,dz);
}
static Quaternion OrganicRoadRotation(Vector3 p,Quaternion old){
var forward=old*Vector3.forward;var mapped=OrganicRoadPoint(p+Vector3.ProjectOnPlane(forward,Vector3.up)) -OrganicRoadPoint(p);
if(mapped.sqrMagnitude<.001f)return old;float delta=Vector3.SignedAngle(Vector3.ProjectOnPlane(forward,Vector3.up),Vector3.ProjectOnPlane(mapped,Vector3.up),Vector3.up);return Quaternion.AngleAxis(delta,Vector3.up)*old;
}
sealed class RoadGeometrySnapshot{public MeshFilter filter;public Vector3[] world;public Vector2[] uv;public int[][] triangles;public bool collision;}
static void BendTriangle(Vector3 a,Vector3 b,Vector3 c,Vector2 ua,Vector2 ub,Vector2 uc,int depth,List<Vector3> vertices,List<Vector2> uvs,List<int> indices,Transform target){
float longest=Mathf.Max((a-b).sqrMagnitude,Mathf.Max((a-c).sqrMagnitude,(b-c).sqrMagnitude));
if(depth>0&&longest>49){
var ab=(a+b)*.5f;var ac=(a+c)*.5f;var bc=(b+c)*.5f;var uab=(ua+ub)*.5f;var uac=(ua+uc)*.5f;var ubc=(ub+uc)*.5f;
BendTriangle(a,ab,ac,ua,uab,uac,depth-1,vertices,uvs,indices,target);BendTriangle(ab,b,bc,uab,ub,ubc,depth-1,vertices,uvs,indices,target);BendTriangle(ac,bc,c,uac,ubc,uc,depth-1,vertices,uvs,indices,target);BendTriangle(ab,bc,ac,uab,ubc,uac,depth-1,vertices,uvs,indices,target);return;}
int n=vertices.Count;vertices.Add(target.InverseTransformPoint(OrganicRoadPoint(a)));vertices.Add(target.InverseTransformPoint(OrganicRoadPoint(b)));vertices.Add(target.InverseTransformPoint(OrganicRoadPoint(c)));uvs.Add(ua);uvs.Add(ub);uvs.Add(uc);indices.Add(n);indices.Add(n+1);indices.Add(n+2);
}
public static string CurveCityRoads(){
if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");var world=GameObject.Find("_World/MapRoot").transform;var c=world.Find("Bangkok V5 City");if(c.Find("Curved Road Layout Applied"))throw new Exception("Road layout already transformed");
var all=world.GetComponentsInChildren<Transform>();var rigid=new HashSet<Transform>();
foreach(var t in all){
if(PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)||t.GetComponent<IntersectionController>()||t.GetComponent<CrosswalkController>()||t.GetComponents<Component>().Any(x=>x&&x.GetType().Name.Contains("TextMeshPro"))){rigid.Add(t);continue;}
var r=t.GetComponent<Renderer>();if(r&&r.bounds.size.magnitude<8)rigid.Add(t);
if(t.childCount>0&&t.childCount<9&&t.GetComponentsInChildren<Light>().Length==1&&t.GetComponentsInChildren<Renderer>().Length>1)rigid.Add(t);
}
Func<Transform,bool> hasRigidParent=t=>{for(var p=t.parent;p&&p!=world;p=p.parent)if(rigid.Contains(p))return true;return false;};
var targets=all.Where(t=>!hasRigidParent(t)&&!t.name.Contains("Ground")).ToArray();
var positions=targets.ToDictionary(t=>t,t=>t.position);var rotations=targets.ToDictionary(t=>t,t=>t.rotation);
var geometry=new List<RoadGeometrySnapshot>();
foreach(var t in targets){if(rigid.Contains(t))continue;var f=t.GetComponent<MeshFilter>();if(!f||!f.sharedMesh||!f.sharedMesh.isReadable)continue;var m=f.sharedMesh;var points=m.vertices.Select(t.TransformPoint).ToArray();if(points.All(p=>Vector3.Distance(p,OrganicRoadPoint(p))<.0001f))continue;
var tris=new int[m.subMeshCount][];for(int k=0;k<tris.Length;k++)tris[k]=m.GetTriangles(k);
geometry.Add(new RoadGeometrySnapshot{filter=f,world=points,uv=m.uv,triangles=tris,collision=t.GetComponents<Collider>().Any(x=>x.enabled&&!x.isTrigger)});
}
foreach(var t in targets)t.SetPositionAndRotation(OrganicRoadPoint(positions[t]),OrganicRoadRotation(positions[t],rotations[t]));
Folder(Generated+"/ReferenceCity");string file=Generated+"/ReferenceCity/Curved Road Geometry.asset";var container=new Mesh{name="Curved City Geometry Library"};AssetDatabase.CreateAsset(container,file);
int changed=0;
foreach(var entry in geometry){
var v=new List<Vector3>();var uv=new List<Vector2>();var sub=new List<int[]>();
foreach(var triangles in entry.triangles){var indices=new List<int>();for(int k=0;k<triangles.Length;k+=3){int a=triangles[k],b=triangles[k+1],d=triangles[k+2];BendTriangle(entry.world[a],entry.world[b],entry.world[d],entry.uv.Length> a?entry.uv[a]:Vector2.zero,entry.uv.Length>b?entry.uv[b]:Vector2.zero,entry.uv.Length>d?entry.uv[d]:Vector2.zero,5,v,uv,indices,entry.filter.transform);}sub.Add(indices.ToArray());}
var mesh=new Mesh{name="Curved "+entry.filter.name};mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.subMeshCount=sub.Count;for(int k=0;k<sub.Count;k++)mesh.SetTriangles(sub[k],k);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.AddObjectToAsset(mesh,container);entry.filter.sharedMesh=mesh;
if(entry.collision){foreach(var collider in entry.filter.GetComponents<Collider>())if(!collider.isTrigger)collider.enabled=false;var mc=entry.filter.GetComponent<MeshCollider>();if(!mc)mc=entry.filter.gameObject.AddComponent<MeshCollider>();mc.sharedMesh=mesh;mc.convex=false;mc.enabled=true;}changed++;
}
foreach(var signal in UnityEngine.Object.FindObjectsByType<IntersectionController>(FindObjectsSortMode.None)){var so=new SerializedObject(signal);var prop=so.FindProperty("conflictHalfSize");var s=prop.vector3Value;s.x*=1.2f;s.z*=1.2f;prop.vector3Value=s;so.ApplyModifiedPropertiesWithoutUndo();}
Group("Curved Road Layout Applied",c);Physics.SyncTransforms();CommitReference();return "Transformed points/groups="+targets.Length+" deformed road/bridge/landscape meshes="+changed;
}
}}