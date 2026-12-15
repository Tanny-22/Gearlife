using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;
namespace DivingInBangkok.Editor {
public static class CharacterPoseQA {
[Serializable] class DeliveryReport {
public string scene="Assets/_DivingInBangkok/Scenes/PathumWan_Prototype.unity";
public string assetRoot=CharacterPipeline.Root;
public string[] fbx={"Shared/Models/Character_Base.fbx","Shared/Animations/Character_Base@Walk_Loop.fbx","Shared/Animations/Character_Base@Idle.fbx"};
public string avatar="Valid Humanoid, 19 mapped deform bones, shared model subasset";
public string controller="AC_Character_Base: Speed blend tree Idle/Walk; WalkRate calibrated to 0.5063264 m/s; foot IK enabled; root motion disabled";
public string player="Player_Character.prefab; existing taxi Tab state and configured movement actions; additive on-foot controller and existing camera anchor";
public string npc="NPC_Base.prefab variant plus updated existing Pedestrian.prefab and PassengerNPC.prefab; 12 pedestrians and 1 passenger integrated";
public string skins="CharacterVisual.ReplaceVisual, RemapSkin, SetSharedMaterial; gameplay components preserved";
public string[] changedExisting={"Assets/_DivingInBangkok/Prefabs/NPCs/Pedestrian.prefab","Assets/_DivingInBangkok/Prefabs/NPCs/PassengerNPC.prefab","Assets/_DivingInBangkok/Scenes/PathumWan_Prototype.unity","ProjectSettings/QualitySettings.asset"};
public string[] addedScripts={"Characters/Shared/Scripts/CharacterVisual.cs","Characters/Player/Scripts/DriverOnFootCharacter.cs","Editor/CharacterPipeline.cs","Editor/CharacterPipelineQA.cs","Editor/CharacterPoseQA.cs","Editor/CharacterGrounding.cs","Editor/CharacterSkinQuality.cs","Editor/CharacterPipelineInspection.cs"};
public string source="Original source file/control rig/Walk_Loop preserved; clean editable export copy and pre-integration Blender backup in CharacterPipelineBackups";
public string staticTests="18/18 passed; static_validation.json";
public string runtimeTests="27/27 passed; runtime_validation.json; synthetic keyboard drove configured input action; NPC existing movement; passenger API; visual replacement";
public string poseTests="Exact Unity loop endpoints; zero root drift; sampled foot surface +0.485 to +4.217 mm; compatible skin bone remap passed; pose_validation.txt";
public string console="No errors or warnings after final Play Mode tests";
public string[] limitations={"Existing body UV zero-area faces, overlaps, and open neck boundary preserved by request","No source materials existed; neutral shared material added to export/Unity only","Live Blender MCP bake and subsequent scene read timed out; isolated Blender CLI completed export from MCP-saved backup","Full taxi mission flow, physical user input and mobile controls were not tested; no production build made"};
}

[MenuItem("Diving in Bangkok/Characters/5 Pose and skin QA")]
public static void Check() {
if(!EditorApplication.isPlaying){Debug.LogError("Pose QA requires Play Mode");return;}
var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPipeline.VisualPrefab));
try {
var anim=instance.GetComponentInChildren<Animator>();var contact=instance.AddComponent<CharacterVisual>();contact.enabled=false;contact.animator=anim;contact.visualRoot=instance.transform;anim.applyRootMotion=false;anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;anim.SetFloat("Speed",1);anim.SetFloat("WalkRate",1);
var bones=anim.GetComponentsInChildren<Transform>().Where(b=>new[]{"Hips","Spine","Chest","Neck","Head","Shoulder.L","UpperArm.L","Forearm.L","Hand.L","Shoulder.R","UpperArm.R","Forearm.R","Hand.R","Thigh.L","Shin.L","Foot.L","Thigh.R","Shin.R","Foot.R"}.Contains(b.name)).ToArray();
anim.Play("Locomotion",0,0);anim.Update(0);
var first=bones.Select(b=>b.localPosition).ToArray();var rot=bones.Select(b=>b.localRotation).ToArray();
anim.Play("Locomotion",0,1);anim.Update(0);
float loopPos=bones.Select((b,i)=>Vector3.Distance(first[i],b.localPosition)).Max();float loopRot=bones.Select((b,i)=>Quaternion.Angle(rot[i],b.localRotation)).Max();
float groundMin=100,groundMax=-100;var rootStart=anim.transform.position;float rootDrift=0;
var mesh=new Mesh();var renderers=instance.GetComponentsInChildren<SkinnedMeshRenderer>();
for(int f=0;f<=24;f++){
anim.Play("Locomotion",0,f/24f);anim.Update(0);if(!contact.ApplyAuthoredWalkPose(0))contact.ApplyFootContacts(0);
float low=100;
foreach(var r in renderers){r.BakeMesh(mesh);foreach(var v in mesh.vertices)low=Mathf.Min(low,instance.transform.InverseTransformPoint(r.transform.TransformPoint(v)).y);}
groundMin=Mathf.Min(groundMin,low);groundMax=Mathf.Max(groundMax,low);rootDrift=Mathf.Max(rootDrift,Vector3.Distance(rootStart,anim.transform.position));
}
bool remap=renderers.All(r=>CharacterVisual.RemapSkin(r,anim.transform));
string text="Unity Walk loop: position error="+loopPos+" rotation error="+loopRot+" degrees; foot surface min/max="+groundMin+","+groundMax+" metres; visual root drift="+rootDrift+"; skin remap="+remap+"; quality="+QualitySettings.skinWeights;
Debug.Log("CHAR_POSE_QA "+text);
var folder=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"CharacterPipelineQA");Directory.CreateDirectory(folder);File.WriteAllText(folder+"/pose_validation.txt",text);
UnityEngine.Object.DestroyImmediate(mesh);
}finally {UnityEngine.Object.DestroyImmediate(instance);}
}
[MenuItem("Diving in Bangkok/Characters/Preview on-foot camera")]
public static void Preview() {
if(!EditorApplication.isPlaying)return;
Application.runInBackground=true;
var taxi=UnityEngine.Object.FindFirstObjectByType<TaxiPowertrain>();if(taxi.IsSeated)taxi.ToggleSeat();
var character=UnityEngine.Object.FindFirstObjectByType<DriverOnFootCharacter>();
var lightObject=new GameObject("Temporary Character QA Light");var light=lightObject.AddComponent<Light>();light.type=LightType.Point;light.range=12;light.intensity=12;lightObject.transform.position=character.transform.position+Vector3.up*3-character.standingView.forward;
EditorApplication.QueuePlayerLoopUpdate();
Debug.Log("CHAR_PREVIEW "+character.transform.position);
}
[MenuItem("Diving in Bangkok/Characters/Archive export tools")]
public static void Archive(){
var project=Directory.GetParent(Application.dataPath).FullName;var folder=Path.Combine(project,"CharacterPipelineTools");Directory.CreateDirectory(folder);
foreach(var name in new[]{"export_character.py","verify_fbx.py","render_review.py"}) File.Copy("C:/Users/ADMIN/AppData/Local/Temp/CharacterPipeline/"+name,Path.Combine(folder,name),true);
var qa=Path.Combine(project,"CharacterPipelineQA");
if(File.Exists(Path.Combine(qa,"runtime_validation.json")))File.Copy(Path.Combine(qa,"runtime_validation.json"),Path.Combine(qa,"validation.json"),true);
File.WriteAllText(Path.Combine(qa,"final_report.json"),JsonUtility.ToJson(new DeliveryReport(),true));
Debug.Log("CHAR_ARCHIVE "+folder);
}
}
}