using System;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
namespace DivingInBangkok.EditorTools{public static partial class BangkokV5City{
static Rect ScatterLot(Vector3 p){
if(p.x>=204){int xi=0,zi=0;while(xi<5&&p.x>CX[xi+1])xi++;while(zi<5&&p.z>CZ[zi+1]+(zi+1==5?36:0))zi++;
float z0=CZ[zi]+17,z1=CZ[zi+1]-17;if(zi==5&&xi>=2&&xi<=5)z0+=36;
return new Rect(CX[xi]+17,z0,CX[xi+1]-CX[xi]-34,z1-z0);}
float[] xs={-48,0,48,102,150,204},zs={-48,0,48,102,150,198,246,298,352,446,552};int x=0,z=0;while(x<4&&p.x>xs[x+1])x++;while(z<9&&p.z>zs[z+1])z++;
return new Rect(xs[x]+11,zs[z]+11,xs[x+1]-xs[x]-22,zs[z+1]-zs[z]-22);}
public static string OrganicScatter(){
if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");InitReference();if(refRoot.Find("Organic Scatter Applied"))throw new Exception("Scatter already applied");
var world=GameObject.Find("_World/MapRoot").transform;var rng=new System.Random(290117);
var buildings=world.GetComponentsInChildren<Transform>().Where(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject).Contains("BangkokV5/Buildings")).OrderBy(t=>rng.Next()).ToArray();
var stops=UnityEngine.Object.FindObjectsByType<MissionTrigger>(FindObjectsSortMode.None);int moved=0,protectedCount=0,unchanged=0;
foreach(var t in buildings){var original=t.position;var rotation=t.rotation;var lot=ScatterLot(original);
if(stops.Any(s=>Vector3.Distance(s.transform.position,original)<24)||InPark(original)||lot.width<15||lot.height<15){protectedCount++;continue;}
bool success=false;var baseBounds=BoundsOf(t.gameObject);float angleRange=baseBounds.size.y>25?12:22;
for(int attempt=0;attempt<35&&!success;attempt++){
float dx=(float)(rng.NextDouble()-.5)*22,dz=(float)(rng.NextDouble()-.5)*22;
if(attempt<10){dx=(float)(rng.NextDouble()-.5)*lot.width*.8f;dz=(float)(rng.NextDouble()-.5)*lot.height*.8f;}
t.SetPositionAndRotation(original+new Vector3(dx,0,dz),Quaternion.Euler(0,(float)(rng.NextDouble()-.5)*angleRange*2,0)*rotation);Physics.SyncTransforms();
var b=BoundsOf(t.gameObject);if(b.min.x<lot.xMin||b.max.x>lot.xMax||b.min.z<lot.yMin||b.max.z>lot.yMax||Reserved(b))continue;
var ext=b.extents+new Vector3(.4f,-.4f,.4f);ext.y=Mathf.Max(.1f,ext.y);
var hits=Physics.OverlapBox(b.center+Vector3.up*.3f,ext,Quaternion.identity,~0,QueryTriggerInteraction.Collide);
if(hits.Any(c=>!c.transform.IsChildOf(t)&&(c.isTrigger||c.bounds.max.y>.5f)))continue;
success=true;moved++;EditorUtility.SetDirty(t);
}
if(!success){t.SetPositionAndRotation(original,rotation);Physics.SyncTransforms();unchanged++;}
}
var parks=refRoot.Find("Northbank Garden District");int trees=0;
foreach(Transform parcel in parks){var lawn=parcel.Find("Park Lawn").GetComponent<Renderer>().bounds;var center=lawn.center;bool lake=parcel.name.Contains("Lake");var treeObjects=parcel.GetComponentsInChildren<Transform>().Where(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)&&t.name.Contains("Tree")).ToArray();var placed=new List<Vector3>();var seats=parcel.GetComponentsInChildren<Transform>().Where(t=>t.name.Contains("Bench")||t.name=="Park Lamp").Select(t=>t.position).ToArray();
foreach(var t in treeObjects){for(int a=0;a<100;a++){float x=lawn.min.x+2+(float)rng.NextDouble()*(lawn.size.x-4),z=lawn.min.z+2+(float)rng.NextDouble()*(lawn.size.z-4);var p=new Vector3(x,0,z);
float nx=(x-center.x)/(lawn.size.x*.28f),nz=(z-center.z)/(lawn.size.z*.28f),rad=Mathf.Sqrt(nx*nx+nz*nz);
if(lake&&rad<1.55f)continue;if(!lake&&(rad>.77f&&rad<1.35f||Vector3.Distance(p,new Vector3(center.x,0,center.z))<9||Mathf.Abs(z-center.z)<2.8f))continue;
if(Mathf.Abs(x-center.x)<2.6f||placed.Any(o=>Vector3.Distance(p,o)<3.8f)||seats.Any(o=>Vector3.Distance(p,o)<2.3f))continue;
t.position=p;t.rotation=Quaternion.Euler(0,(float)rng.NextDouble()*360,0);placed.Add(p);trees++;break;}}
}
Group("Organic Scatter Applied",refRoot);Physics.SyncTransforms();CommitReference();
return "Buildings shifted/rotated="+moved+" protected="+protectedCount+" retained after clearance checks="+unchanged+" trees redistributed="+trees;
}
}}