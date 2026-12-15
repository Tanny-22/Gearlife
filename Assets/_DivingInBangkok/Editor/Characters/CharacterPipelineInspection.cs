using System; using System.Linq; using UnityEngine; using UnityEditor;
namespace DivingInBangkok.Editor {
public static class CharacterPipelineInspection {
[MenuItem("Diving in Bangkok/Characters/Inspect")]
public static void Inspect() {
var objs=UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None);
foreach(var c in objs.Where(c=>c && (c is TaxiPowertrain || c is TaxiCameraController || c is PassengerNPC || c is PedestrianWalker))) {
var so=new SerializedObject(c); var p=so.GetIterator(); string refs="";
while(p.NextVisible(true)) if(p.propertyType==SerializedPropertyType.ObjectReference && p.objectReferenceValue) refs+=p.propertyPath+"="+p.objectReferenceValue.name+";";
Debug.Log("CHAR_INSPECT "+c.GetType().Name+" "+c.name+" pos="+c.transform.position+" prefab="+PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(c.gameObject)+" refs="+refs);
}
}
}
}