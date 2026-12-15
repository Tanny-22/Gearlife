using System;using System.IO;using System.Linq;using System.Text;using UnityEngine;using UnityEditor;
namespace DivingInBangkok.Editor {
public static class DriverAnimationAuthoring {
[Serializable] public class Geometry {public string name;public Vector3[] vertices;public int[] triangles;public string[] materials;public int[][] submeshes;}
[Serializable] public class GeometryList {public Geometry[] meshes;}
[MenuItem("Diving in Bangkok/Driver Animations/Export cockpit measurements")]
public static void GeometryExport() {
var taxi=UnityEngine.Object.FindFirstObjectByType<TaxiPowertrain>();var list=new System.Collections.Generic.List<Geometry>();var report=new StringBuilder();
foreach(var mf in taxi.transform.Find("VisualModel").GetComponentsInChildren<MeshFilter>()) {
var m=mf.sharedMesh;var r=mf.GetComponent<MeshRenderer>();var verts=m.vertices.Select(v=>taxi.transform.InverseTransformPoint(mf.transform.TransformPoint(v))).ToArray();
var g=new Geometry{name=mf.name,vertices=verts,triangles=m.triangles,materials=r.sharedMaterials.Select(mat=>mat.name).ToArray()};
list.Add(g);
for(int i=0;i<m.subMeshCount;i++){
var indices=m.GetTriangles(i).Distinct().ToArray();var ps=indices.Select(k=>verts[k]).ToArray();var min=ps.Aggregate(Vector3.Min);var max=ps.Aggregate(Vector3.Max);
report.AppendLine(mf.name+" slot="+i+" "+g.materials[i]+" count="+indices.Length+" min="+min.ToString("F5")+" max="+max.ToString("F5"));
}
}
var dir=Path.Combine(Project,"CharacterPipelineQA","DriverRework");Directory.CreateDirectory(dir);
File.WriteAllText(dir+"/cockpit_geometry.json",JsonUtility.ToJson(new GeometryList{meshes=list.ToArray()}));File.WriteAllText(dir+"/submesh_bounds.txt",report.ToString());
var clip=AssetDatabase.LoadAllAssetsAtPath(CharacterPipeline.Root+"/Shared/Animations/Character_Base@Walk_Loop.fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPipeline.VisualPrefab));
try{var animator=visual.GetComponentInChildren<Animator>();animator.Rebind();animator.SetFloat("Speed",1);animator.SetFloat("WalkRate",1);
foreach(float t in new[]{0,.1f,.25f,.5f}){animator.Play("Locomotion",0,t);animator.Update(0);report.AppendLine("WALK SAMPLE "+t+" leftFoot="+visual.transform.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.LeftFoot).position).ToString("F5")+" rightFoot="+visual.transform.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.RightFoot).position).ToString("F5"));}
}catch(Exception e){report.AppendLine(e.Message);}finally{UnityEngine.Object.DestroyImmediate(visual);}
File.WriteAllText(dir+"/submesh_bounds.txt",report.ToString());Debug.Log("DRIVER_GEOMETRY "+dir);
}

const string Stage="C:/Users/ADMIN/AppData/Local/Temp/DriverRework";
static AnimationClip Clip(string name)=>AssetDatabase.LoadAllAssetsAtPath(CharacterPipeline.Root+"/Shared/Animations/Character_Base@"+name+".fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
[MenuItem("Diving in Bangkok/Driver Animations/Install reworked animations")]
public static void Install(){
if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first");
var backup=Path.Combine(Project,"CharacterPipelineBackups","DriverRework","Unity");Directory.CreateDirectory(backup);
CopyDirectory(Path.Combine(Stage,"UnityBackup"),backup);
foreach(var file in Directory.GetFiles(Stage,"Character_Base@*.fbx")) File.Copy(file,Path.Combine(Project,CharacterPipeline.Root,"Shared/Animations",Path.GetFileName(file)),true);
foreach(var file in Directory.GetFiles(Stage)) if(file.EndsWith(".blend")||file.EndsWith(".py")||file.EndsWith(".json"))File.Copy(file,Path.Combine(Project,"CharacterPipelineTools",Path.GetFileName(file)),true);
AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
File.Copy(Stage+"/Character_Base_FixedRoot.fbx",Path.Combine(Project,CharacterPipeline.Model),true);
AssetDatabase.ImportAsset(CharacterPipeline.Model,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
var mi=(ModelImporter)AssetImporter.GetAtPath(CharacterPipeline.Model);var mapping=mi.humanDescription.human;mi.animationType=ModelImporterAnimationType.Generic;mi.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;mi.preserveHierarchy=true;mi.bakeAxisConversion=true;mi.SaveAndReimport();
var bindModel=AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPipeline.Model);var desc=mi.humanDescription;desc.human=mapping;desc.skeleton=bindModel.GetComponentsInChildren<Transform>(true).Select(t=>new SkeletonBone{name=t.name,position=t.localPosition,rotation=t.localRotation,scale=t.localScale}).ToArray();desc.hasTranslationDoF=true;mi.humanDescription=desc;mi.animationType=ModelImporterAnimationType.Human;mi.SaveAndReimport();
var avatar=AssetDatabase.LoadAllAssetsAtPath(CharacterPipeline.Model).OfType<Avatar>().First();
foreach(var name in new[]{"Idle","Walk_Loop","Driving_Idle","Driving_Steer_Left","Driving_Steer_Right","Driving_Accelerate","Driving_Brake","Driving_Shift_Gear","Driving_Handbrake","Enter_Vehicle","Exit_Vehicle"}){
var path=CharacterPipeline.Root+"/Shared/Animations/Character_Base@"+name+".fbx";var i=(ModelImporter)AssetImporter.GetAtPath(path);
i.animationType=ModelImporterAnimationType.Human;i.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;i.sourceAvatar=avatar;i.bakeAxisConversion=true;i.preserveHierarchy=true;i.importAnimation=true;i.importCameras=false;i.importLights=false;i.materialImportMode=ModelImporterMaterialImportMode.None;i.animationCompression=ModelImporterAnimationCompression.Off;
var clips=i.defaultClipAnimations;clips[0].name=name;clips[0].loopTime=name=="Idle"||name=="Walk_Loop"||name=="Driving_Idle"||name.Contains("Steer")||name=="Driving_Accelerate"||name=="Driving_Brake";clips[0].loopPose=false;clips[0].lockRootPositionXZ=true;clips[0].lockRootHeightY=true;clips[0].lockRootRotation=true;clips[0].keepOriginalOrientation=true;clips[0].keepOriginalPositionXZ=true;clips[0].keepOriginalPositionY=true;i.clipAnimations=clips;i.SaveAndReimport();
}
var wrapper=PrefabUtility.LoadPrefabContents(CharacterPipeline.VisualPrefab);wrapper.GetComponentInChildren<Animator>(true).transform.localRotation=Quaternion.Euler(0,180,0);PrefabUtility.SaveAsPrefabAsset(wrapper,CharacterPipeline.VisualPrefab);PrefabUtility.UnloadPrefabContents(wrapper);
FootCurves();
Controller();
string taxiPath="Assets/_DivingInBangkok/Prefabs/Vehicles/PlayerTaxi.prefab";
var taxiPrefab=PrefabUtility.LoadPrefabContents(taxiPath);try{Anchors(taxiPrefab.GetComponent<TaxiPowertrain>());PrefabUtility.SaveAsPrefabAsset(taxiPrefab,taxiPath);}finally{PrefabUtility.UnloadPrefabContents(taxiPrefab);}
foreach(var path in new[]{CharacterPipeline.Root+"/Player/Prefabs/Player_Character.prefab","Assets/_DivingInBangkok/Prefabs/NPCs/Pedestrian.prefab","Assets/_DivingInBangkok/Prefabs/NPCs/PassengerNPC.prefab"}){
var root=PrefabUtility.LoadPrefabContents(path);try{Tune(root);PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}
}
var taxi=UnityEngine.Object.FindFirstObjectByType<TaxiPowertrain>();Anchors(taxi);
foreach(var cv in UnityEngine.Object.FindObjectsByType<CharacterVisual>(FindObjectsInactive.Include,FindObjectsSortMode.None)){Tune(cv.gameObject);EditorUtility.SetDirty(cv);}
var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
Debug.Log("DRIVER_INSTALL_OK same controller and prefabs; forward corrected from measured stance direction; 30fps 1.2s Walk");
}
static void CopyDirectory(string from,string to){Directory.CreateDirectory(to);foreach(var f in Directory.GetFiles(from)){var dest=Path.Combine(to,Path.GetFileName(f));if(!File.Exists(dest))File.Copy(f,dest);}foreach(var d in Directory.GetDirectories(from))CopyDirectory(d,Path.Combine(to,Path.GetFileName(d)));}
static void Tune(GameObject root){
var cv=root.GetComponent<CharacterVisual>();if(cv){cv.referenceWalkSpeed=.604532f;cv.animator.speed=1;cv.animator.applyRootMotion=false;cv.animator.transform.localRotation=Quaternion.Euler(0,180,0);
var head=cv.animator.GetBoneTransform(HumanBodyBones.Head);
cv.firstPersonHiddenRenderers=cv.visualRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(renderer=>renderer.sharedMesh.boneWeights.All(w=>w.weight0>.99f&&renderer.bones[w.boneIndex0]==head)).Cast<Renderer>().ToArray();
}
var ped=root.GetComponent<PedestrianWalker>();if(ped){var so=new SerializedObject(ped);so.FindProperty("walkSpeed").floatValue=.70f;so.ApplyModifiedPropertiesWithoutUndo();}
var passenger=root.GetComponent<PassengerNPC>();if(passenger){var so=new SerializedObject(passenger);so.FindProperty("walkingSpeed").floatValue=.80f;so.ApplyModifiedPropertiesWithoutUndo();}
var foot=root.GetComponent<DriverOnFootCharacter>();if(foot){
foot.moveSpeed=.70f;var d=root.GetComponent<VehicleDriverAnimation>()??root.AddComponent<VehicleDriverAnimation>();d.locomotion=foot;d.visual=cv;foot.driverAnimation=d;
if(foot.taxi){d.taxi=foot.taxi;d.input=foot.input;d.rig=foot.taxi.GetComponent<DriverRigAnchors>();}
}
}
static Transform Anchor(Transform parent,string name,Vector3 world){
var t=parent.Find(name);if(!t){t=new GameObject(name).transform;t.SetParent(parent,false);}t.position=world;return t;
}
static void Anchors(TaxiPowertrain taxi){
var root=taxi.transform;var a=taxi.GetComponent<DriverRigAnchors>()??taxi.gameObject.AddComponent<DriverRigAnchors>();
var group=root.Find("DriverAnimationAnchors");if(!group){group=new GameObject("DriverAnimationAnchors").transform;group.SetParent(root,false);}
var cockpit=new SerializedObject(taxi.GetComponent<TaxiCockpit>());a.steeringWheel=(Transform)cockpit.FindProperty("steeringWheel").objectReferenceValue;a.steeringAxisLocal=cockpit.FindProperty("steeringAxis").vector3Value;a.steeringCenterLocal=cockpit.FindProperty("steeringPivot").vector3Value;
a.driverSeatAnchor=Anchor(group,"DriverSeatAnchor",root.TransformPoint(new Vector3(.55f,.21f,-.12f)));a.driverSeatAnchor.rotation=root.rotation;
float ground=-.42f;
if(Physics.Raycast(root.TransformPoint(new Vector3(1.4f,1,-.1f)),-root.up,out var hit,5,~0,QueryTriggerInteraction.Ignore))ground=root.InverseTransformPoint(hit.point).y;
a.driverEntryAnchor=Anchor(group,"DriverEntryAnchor",root.TransformPoint(new Vector3(1.40f,ground,-.10f)));a.driverEntryAnchor.rotation=root.rotation*Quaternion.Euler(0,-90,0);
a.driverExitAnchor=Anchor(group,"DriverExitAnchor",root.TransformPoint(new Vector3(1.45f,ground,-.10f)));a.driverExitAnchor.rotation=root.rotation*Quaternion.Euler(0,90,0);
Vector3 center=a.steeringWheel.TransformPoint(a.steeringCenterLocal);
a.steeringGripLeft=Anchor(a.steeringWheel,"SteeringGripLeft",center-root.right*.115f);a.steeringGripRight=Anchor(a.steeringWheel,"SteeringGripRight",center+root.right*.115f);
var pedal=root.Find("VisualModel/Vehicle_RHD/Accelerator");a.acceleratorTarget=Anchor(pedal,"AcceleratorTarget",root.TransformPoint(new Vector3(.5907f,.21f,.22f)));
a.brakeTarget=Anchor(group,"BrakeTarget",root.TransformPoint(new Vector3(.4307f,.21f,.22f)));
a.gearSelectorTarget=Anchor(group,"GearSelectorTarget",root.TransformPoint(new Vector3(.08f,.16f,.08f)));
a.handbrakeTarget=Anchor(group,"HandbrakeTarget",root.TransformPoint(new Vector3(.08f,.16f,-.13f)));
a.leftFootRest=Anchor(group,"LeftFootRest",root.TransformPoint(new Vector3(.40f,.025f,.17f)));
a.doors=taxi.GetComponent<VehicleDoorController>();var camera=new SerializedObject(taxi.GetComponent<TaxiCameraController>());a.driverCamera=(Camera)camera.FindProperty("driverCamera").objectReferenceValue;
a.hasPhysicalBrake=a.hasPhysicalSelector=a.hasPhysicalHandbrake=false;
a.hipHeight=.834723f;a.wristToGrip=.16f;a.steeringRange=136;
}
static void FootCurves(){
var data=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Stage+"/foot_height_curves.json"));
foreach(var name in new[]{"Idle","Walk_Loop"}){
var i=(ModelImporter)AssetImporter.GetAtPath(CharacterPipeline.Root+"/Shared/Animations/Character_Base@"+name+".fbx");var clips=i.clipAnimations;var extra=new System.Collections.Generic.List<ClipAnimationInfoCurve>();
foreach(var side in new[]{"left","right"}){var keys=((Newtonsoft.Json.Linq.JArray)data[name]).Select(row=>new Keyframe((float)row["time"],(float)row[side])).ToArray();var curve=new AnimationCurve(keys);for(int k=0;k<keys.Length;k++){AnimationUtility.SetKeyLeftTangentMode(curve,k,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(curve,k,AnimationUtility.TangentMode.Linear);}extra.Add(new ClipAnimationInfoCurve{name=side=="left"?"LeftFootHeight":"RightFootHeight",curve=curve});}
clips[0].curves=extra.ToArray();i.clipAnimations=clips;i.SaveAndReimport();
}
}
static void Controller(){
var ac=AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(CharacterPipeline.Controller);
void Param(string n,AnimatorControllerParameterType t){if(!ac.parameters.Any(p=>p.name==n))ac.AddParameter(n,t);}
foreach(var n in new[]{"Steering","Throttle","Brake","Pedal","LeftFootHeight","RightFootHeight"})Param(n,AnimatorControllerParameterType.Float);Param("IsDriving",AnimatorControllerParameterType.Bool);
foreach(var n in new[]{"EnterVehicle","ExitVehicle","ShiftGear","Handbrake"})Param(n,AnimatorControllerParameterType.Trigger);
var sm=ac.layers[0].stateMachine;var locomotion=sm.states.First(s=>s.state.name=="Locomotion").state;
locomotion.iKOnFeet=false;
var defaults=ac.parameters;foreach(var parameter in defaults)if(parameter.name=="LeftFootHeight"||parameter.name=="RightFootHeight")parameter.defaultFloat=.0599545f;ac.parameters=defaults;
var walkTree=(UnityEditor.Animations.BlendTree)locomotion.motion;var wc=walkTree.children;wc[0].motion=Clip("Idle");wc[0].threshold=0;wc[1].motion=Clip("Walk_Loop");wc[1].threshold=.25f;walkTree.children=wc;
if(sm.stateMachines.Any(s=>s.stateMachine.name=="Vehicle")){EditorUtility.SetDirty(ac);return;}
var vehicle=sm.AddStateMachine("Vehicle");var enter=vehicle.AddState("Enter_Vehicle");var drive=vehicle.AddState("Driving_Idle");var exit=vehicle.AddState("Exit_Vehicle");vehicle.defaultState=drive;
enter.motion=Clip("Enter_Vehicle");exit.motion=Clip("Exit_Vehicle");
var steer=new UnityEditor.Animations.BlendTree{name="Driving Steering",blendType=UnityEditor.Animations.BlendTreeType.Simple1D,blendParameter="Steering",useAutomaticThresholds=false};AssetDatabase.AddObjectToAsset(steer,ac);
steer.AddChild(Clip("Driving_Steer_Left"),-1);steer.AddChild(Clip("Driving_Idle"),0);steer.AddChild(Clip("Driving_Steer_Right"),1);drive.motion=steer;
foreach(var state in new[]{enter,drive,exit}){state.writeDefaultValues=false;state.iKOnFeet=false;}
void Transition(UnityEditor.Animations.AnimatorState a,UnityEditor.Animations.AnimatorState b,string trigger,bool timed){
var t=a.AddTransition(b);t.hasExitTime=timed;t.exitTime=.99f;t.duration=.12f;t.hasFixedDuration=true;if(trigger!=null)t.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If,0,trigger);
}
Transition(locomotion,enter,"EnterVehicle",false);Transition(enter,drive,null,true);Transition(drive,exit,"ExitVehicle",false);Transition(exit,locomotion,null,true);
AvatarMask Mask(string name,AvatarMaskBodyPart part){var mask=new AvatarMask{name=name};for(int j=0;j<(int)AvatarMaskBodyPart.LastBodyPart;j++)mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)j,false);mask.SetHumanoidBodyPartActive(part,true);AssetDatabase.CreateAsset(mask,CharacterPipeline.Root+"/Shared/AnimatorControllers/"+name+".mask");return mask;}
var arm=new UnityEditor.Animations.AnimatorControllerLayer{name="Driver Left Arm",defaultWeight=0,avatarMask=Mask("AM_Driver_LeftArm",AvatarMaskBodyPart.LeftArm),stateMachine=new UnityEditor.Animations.AnimatorStateMachine{name="Driver Left Arm"}};
AssetDatabase.AddObjectToAsset(arm.stateMachine,ac);ac.AddLayer(arm);
var empty=arm.stateMachine.AddState("Empty");arm.stateMachine.defaultState=empty;
foreach(var pair in new[]{("Driving_Shift_Gear","ShiftGear"),("Driving_Handbrake","Handbrake")}){
var st=arm.stateMachine.AddState(pair.Item1);st.motion=Clip(pair.Item1);st.writeDefaultValues=false;var tr=arm.stateMachine.AddAnyStateTransition(st);tr.hasExitTime=false;tr.duration=.1f;tr.canTransitionToSelf=false;tr.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If,0,pair.Item2);Transition(st,empty,null,true);
}
var leg=new UnityEditor.Animations.AnimatorControllerLayer{name="Driver Right Leg",defaultWeight=0,avatarMask=Mask("AM_Driver_RightLeg",AvatarMaskBodyPart.RightLeg),stateMachine=new UnityEditor.Animations.AnimatorStateMachine{name="Driver Right Leg"}};AssetDatabase.AddObjectToAsset(leg.stateMachine,ac);ac.AddLayer(leg);
var pedalState=leg.stateMachine.AddState("Automatic Pedals");leg.stateMachine.defaultState=pedalState;pedalState.writeDefaultValues=false;
var pedalTree=new UnityEditor.Animations.BlendTree{name="Throttle Brake",blendType=UnityEditor.Animations.BlendTreeType.Simple1D,blendParameter="Pedal",useAutomaticThresholds=false};AssetDatabase.AddObjectToAsset(pedalTree,ac);
pedalTree.AddChild(Clip("Driving_Brake"),-1);pedalTree.AddChild(Clip("Driving_Idle"),0);pedalTree.AddChild(Clip("Driving_Accelerate"),1);pedalState.motion=pedalTree;
EditorUtility.SetDirty(ac);
}

public static string Project=>Directory.GetParent(Application.dataPath).FullName;
[MenuItem("Diving in Bangkok/Driver Animations/Inspect")]
public static void Inspect(){
var taxi=UnityEngine.Object.FindFirstObjectByType<TaxiPowertrain>();var text=new StringBuilder();
foreach(var t in taxi.GetComponentsInChildren<Transform>(true)){
var r=t.GetComponent<Renderer>();
text.AppendLine(PathOf(t,taxi.transform)+" pos="+taxi.transform.InverseTransformPoint(t.position).ToString("F4")+" rot="+(Quaternion.Inverse(taxi.transform.rotation)*t.rotation).eulerAngles.ToString("F3")+" scale="+t.lossyScale.ToString("F4")+(r?" BOUNDS center="+taxi.transform.InverseTransformPoint(r.bounds.center).ToString("F4")+" size="+r.bounds.size.ToString("F4"):""));
}
foreach(var c in taxi.GetComponents<MonoBehaviour>()){
text.AppendLine("COMPONENT "+c.GetType().Name+" "+EditorJsonUtility.ToJson(c));
}
var dir=Path.Combine(Project,"CharacterPipelineQA","DriverRework");Directory.CreateDirectory(dir);File.WriteAllText(dir+"/taxi_inspection.txt",text.ToString());
Debug.Log("DRIVER_INSPECT "+dir);
}
static string PathOf(Transform t,Transform root){return t==root?t.name:PathOf(t.parent,root)+"/"+t.name;}
}
}