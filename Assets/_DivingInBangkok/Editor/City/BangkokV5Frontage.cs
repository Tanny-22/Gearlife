using System;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
namespace DivingInBangkok.EditorTools{public static partial class BangkokV5City{
public static void FrontageAndCrossings(){
RecoverSurfaceState();if(city.Find("Bangkok Frontage"))throw new Exception("Frontage exists");var root=Group("Bangkok Frontage",city);int count=0;Physics.SyncTransforms();
foreach(var segment in ss.Where(s=>!s.a.old&&!s.b.old).OrderBy(s=>s.center[0].z)){if(count>=100)break;
for(int k=3;k<segment.center.Count-3;k+=4){if(count>=100)break;foreach(int side in new[]{-1,1}){if(count>=100)break;var tangent=Tangent(segment.center,k);var p=segment.center[k]+Vector3.Cross(tangent,Vector3.up).normalized*(side*(segment.width*.5f+9));string zone=District(p.x,p.z);string type=zone=="Industrial"?"BLD_COM_Repair_01":zone=="Residential"?(count%2==0?"BLD_RES_ConcreteHouse_01":"BLD_RES_ShopHouse_01"):zone=="Public Services"?"BLD_COM_Pharmacy_01":count%3==0?"BLD_COM_NoodleShop_01":count%3==1?"BLD_COM_Cafe_01":"BLD_COM_Convenience_01";
float yaw=Quaternion.LookRotation(tangent).eulerAngles.y+(side==1?-90:90);var go=Place(type,p,yaw,root);var b=BoundsOf(go);bool invalid=Reserved(b);Physics.SyncTransforms();
if(!invalid)foreach(var c in Physics.OverlapBox(b.center,b.extents+new Vector3(.4f,0,.4f),Quaternion.identity,~0,QueryTriggerInteraction.Ignore)){if(c.transform.IsChildOf(go.transform)||c.bounds.max.y<.35f||c.attachedRigidbody)continue;invalid=true;break;}
if(invalid){UnityEngine.Object.DestroyImmediate(go);continue;}count++;
}}}
SessionState.SetInt("V5ExtraFrontage",count);
var src=UnityEngine.Object.FindObjectsByType<CrosswalkController>(FindObjectsSortMode.None).First(c=>c.name=="Central West Crosswalk");var walkers=UnityEngine.Object.FindObjectsByType<PedestrianWalker>(FindObjectsSortMode.None).Where(p=>p.name.StartsWith("Crossing Pedestrian")).ToArray();
var crossings=Group("New District Pedestrian Crossings",city);
foreach(var def in new[]{new Vector3(358,8,150),new Vector3(532,7,246),new Vector3(624,12,352)}){
var j=At(def.x,def.z);float ratio=def.y/6.5f;var target=j.p+Vector3.left*10.5f;var copy=UnityEngine.Object.Instantiate(src.gameObject,crossings);copy.name="District Crosswalk";copy.transform.position=target;copy.transform.localScale=new Vector3(1,1,ratio);var controller=copy.GetComponent<CrosswalkController>();var co=new SerializedObject(controller);co.FindProperty("clearance").vector3Value=new Vector3(1,.85f,6.2f*ratio);co.ApplyModifiedPropertiesWithoutUndo();var so=new SerializedObject(j.signal);so.FindProperty("crosswalk").objectReferenceValue=controller;so.ApplyModifiedPropertiesWithoutUndo();
foreach(var source in walkers){var person=UnityEngine.Object.Instantiate(source.gameObject,crossings);person.name="District "+source.name;person.transform.position=target+Vector3.Scale(source.transform.position-src.transform.position,new Vector3(1,1,ratio));var a=new SerializedObject(source);var b=new SerializedObject(person.GetComponent<PedestrianWalker>());b.FindProperty("crosswalk").objectReferenceValue=controller;foreach(string field in new[]{"nearRouteEnd","farRouteEnd"}){var old=(Transform)a.FindProperty(field).objectReferenceValue;var anchor=Point(field,target+Vector3.Scale(old.position-src.transform.position,new Vector3(1,1,ratio)),copy.transform);b.FindProperty(field).objectReferenceValue=anchor;}b.ApplyModifiedPropertiesWithoutUndo();}
}
Label("EXPRESSWAY / NORTHBOUND",new Vector3(459,3,-28),city);Label("EXPRESSWAY / CITY EXIT",new Vector3(736,3,529),city);
AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());Debug.Log("V5 frontage buildings added: "+count);
}
}}
