using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
namespace DivingInBangkok.Editor {
public static class CharacterPipeline {
public const string Root="Assets/_DivingInBangkok/Characters";
const string Stage="C:/Users/ADMIN/AppData/Local/Temp/CharacterPipeline/output";
public const string Model=Root+"/Shared/Models/Character_Base.fbx";
public const string Controller=Root+"/Shared/AnimatorControllers/AC_Character_Base.controller";
public const string VisualPrefab=Root+"/Shared/Prefabs/Character_Visual.prefab";
const float ReferenceSpeed=.5063264f;
static string Project=>Directory.GetParent(Application.dataPath).FullName;
static string Abs(string path)=>Path.Combine(Project,path);
static void Folder(string path){Directory.CreateDirectory(Abs(path));}
static T Load<T>(string path) where T:UnityEngine.Object=>AssetDatabase.LoadAssetAtPath<T>(path);
static Avatar Avatar=>AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Avatar>().FirstOrDefault();
static AnimationClip Clip(string name)=>AssetDatabase.LoadAllAssetsAtPath(Root+"/Shared/Animations/Character_Base@"+name+".fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));
[MenuItem("Diving in Bangkok/Characters/1 Import and validate")]
public static void Import() {
if(EditorApplication.isPlaying)return;
try {
foreach(var dir in new[]{"Shared/Models","Shared/Materials","Shared/Animations","Shared/Avatars","Shared/AnimatorControllers","Shared/Prefabs","Player/Prefabs","NPC/Prefabs"}) Folder(Root+"/"+dir);
foreach(var name in new[]{"Character_Base.fbx","Character_Base@Walk_Loop.fbx","Character_Base@Idle.fbx"}) {
var dest=name.Contains("@")?Root+"/Shared/Animations/"+name:Model;
if(File.Exists(Abs(dest))) throw new Exception("Refusing to overwrite existing asset "+dest);
File.Copy(Stage+"/"+name,Abs(dest));
}
var backup=Path.Combine(Project,"CharacterPipelineBackups",DateTime.Now.ToString("yyyyMMdd_HHmmss"));
Directory.CreateDirectory(backup);
foreach(var file in Directory.GetFiles(Stage)) if(!file.EndsWith(".blend1")) File.Copy(file,Path.Combine(backup,Path.GetFileName(file)),true);
File.WriteAllText(Abs(Root+"/Shared/Avatars/Avatar_Source.txt"),"Shared Avatar is the validated Humanoid subasset in Character_Base.fbx. Animation-only FBX importers copy this Avatar; no duplicate Avatar asset is generated.");
AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
var importer=(ModelImporter)AssetImporter.GetAtPath(Model);
Common(importer); importer.importAnimation=false; importer.animationType=ModelImporterAnimationType.Generic; importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel; importer.SaveAndReimport();
var model=Load<GameObject>(Model);
var mapping=new Dictionary<string,string>{{"Hips","Hips"},{"Spine","Spine"},{"Chest","Chest"},{"Neck","Neck"},{"Head","Head"}};
foreach(var side in new[]{"Left","Right"}) {
string suffix=side=="Left"?".L":".R";
mapping[side+"Shoulder"]="Shoulder"+suffix; mapping[side+"UpperArm"]="UpperArm"+suffix; mapping[side+"LowerArm"]="Forearm"+suffix;mapping[side+"Hand"]="Hand"+suffix;
mapping[side+"UpperLeg"]="Thigh"+suffix;mapping[side+"LowerLeg"]="Shin"+suffix;mapping[side+"Foot"]="Foot"+suffix;
}
var transforms=model.GetComponentsInChildren<Transform>(true);
var desc=importer.humanDescription;
desc.human=mapping.Select(kv=>new HumanBone{humanName=kv.Key,boneName=kv.Value,limit=new HumanLimit{useDefaultValues=true}}).ToArray();
desc.skeleton=transforms.Select(t=>new SkeletonBone{name=t.name,position=t.localPosition,rotation=t.localRotation,scale=t.localScale}).ToArray();
desc.upperArmTwist=.5f;desc.lowerArmTwist=.5f;desc.upperLegTwist=.5f;desc.lowerLegTwist=.5f;desc.armStretch=.05f;desc.legStretch=.05f;desc.feetSpacing=0;
importer.humanDescription=desc;importer.animationType=ModelImporterAnimationType.Human;importer.autoGenerateAvatarMappingIfUnspecified=false;importer.SaveAndReimport();
if(!Avatar || !Avatar.isValid || !Avatar.isHuman) throw new Exception("Humanoid Avatar invalid. Inspect actual mapping before continuing.");
foreach(var name in new[]{"Walk_Loop","Idle"}) {
var path=Root+"/Shared/Animations/Character_Base@"+name+".fbx";
var ai=(ModelImporter)AssetImporter.GetAtPath(path);Common(ai);ai.importAnimation=true;ai.animationType=ModelImporterAnimationType.Human;ai.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;ai.sourceAvatar=Avatar;
var clips=ai.defaultClipAnimations;
if(clips.Length!=1) throw new Exception("Expected one animation take: "+path);
clips[0].name=name;clips[0].loopTime=true;clips[0].loopPose=false;clips[0].lockRootRotation=true;clips[0].lockRootPositionXZ=true;clips[0].lockRootHeightY=true;clips[0].keepOriginalOrientation=true;clips[0].keepOriginalPositionXZ=true;clips[0].keepOriginalPositionY=true;
ai.clipAnimations=clips;ai.SaveAndReimport();
}
var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="M_Character_Base_Neutral"};
material.SetColor("_BaseColor",new Color(.55f,.55f,.55f,1));material.SetFloat("_Smoothness",.35f);AssetDatabase.CreateAsset(material,Root+"/Shared/Materials/M_Character_Base_Neutral.mat");
var ac=AnimatorController.CreateAnimatorControllerAtPath(Controller);
ac.AddParameter("Speed",AnimatorControllerParameterType.Float);ac.AddParameter("WalkRate",AnimatorControllerParameterType.Float);
var pars=ac.parameters;pars[1].defaultFloat=1;ac.parameters=pars;
var sm=ac.layers[0].stateMachine;var state=sm.AddState("Locomotion");sm.defaultState=state;
var tree=new BlendTree{name="Idle_Walk",blendType=BlendTreeType.Simple1D,blendParameter="Speed",useAutomaticThresholds=false};
AssetDatabase.AddObjectToAsset(tree,ac);tree.AddChild(Clip("Idle"),0);tree.AddChild(Clip("Walk_Loop"),.12f);
state.motion=tree;state.speedParameter="WalkRate";state.speedParameterActive=true;state.writeDefaultValues=false;
var wrapper=new GameObject("Character_Visual");var inst=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Model));inst.name="Character_Model";inst.transform.SetParent(wrapper.transform,false);
var animator=inst.GetComponent<Animator>()??inst.AddComponent<Animator>();animator.avatar=Avatar;animator.runtimeAnimatorController=ac;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
foreach(var renderer in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
renderer.sharedMaterials=Enumerable.Repeat(material,renderer.sharedMaterials.Length).ToArray();renderer.quality=SkinQuality.Auto;
}
PrefabUtility.SaveAsPrefabAsset(wrapper,VisualPrefab);UnityEngine.Object.DestroyImmediate(wrapper);AssetDatabase.SaveAssets();
Debug.Log("CHAR_IMPORT_OK avatarValid="+Avatar.isValid+" humanoid="+Avatar.isHuman+" clips="+Clip("Walk_Loop").length+","+Clip("Idle").length+" bones="+mapping.Count+" backup="+backup);
} catch(Exception e){Debug.LogException(e);}
}
static void Common(ModelImporter i) {
i.globalScale=1;i.useFileUnits=true;i.bakeAxisConversion=true;i.importCameras=false;i.importLights=false;i.importConstraints=false;i.materialImportMode=ModelImporterMaterialImportMode.None;i.optimizeGameObjects=false;i.preserveHierarchy=true;i.meshCompression=ModelImporterMeshCompression.Off;i.animationCompression=ModelImporterAnimationCompression.Off;i.importNormals=ModelImporterNormals.Import;i.skinWeights=ModelImporterSkinWeights.Custom;i.maxBonesPerVertex=8;i.minBoneWeight=0;i.weldVertices=false;
}
static string backupDir;
static void Backup(string asset) {
var path=Abs(asset);
if(!File.Exists(path))return;
var dest=Path.Combine(backupDir,asset.Replace('/','_'));File.Copy(path,dest,true);
if(File.Exists(path+".meta"))File.Copy(path+".meta",dest+".meta",true);
}
static CharacterVisual Attach(GameObject go,Transform container=null) {
var cv=go.GetComponent<CharacterVisual>();
if(cv && cv.animator)return cv;
cv=cv??go.AddComponent<CharacterVisual>();
if(!container) {
var child=new GameObject("Visual");child.transform.SetParent(go.transform,false);container=child.transform;
}
var visual=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(VisualPrefab));visual.transform.SetParent(container,false);
cv.visualRoot=container;cv.animator=visual.GetComponentInChildren<Animator>(true);cv.referenceWalkSpeed=ReferenceSpeed;
return cv;
}
static void NPC(GameObject go) {
if(go.GetComponent<CharacterVisual>())return;
Transform container=null;
var passenger=go.GetComponent<PassengerNPC>();
if(passenger) {
var so=new SerializedObject(passenger);var p=so.FindProperty("visual");var old=(GameObject)p.objectReferenceValue;
container=old.transform;
foreach(var r in old.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
container.localPosition=Vector3.zero;container.localRotation=Quaternion.identity;container.localScale=Vector3.one;
} else {
foreach(var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
}
Attach(go,container);
if(!go.transform.Find("GroundCheck")) {var g=new GameObject("GroundCheck");g.transform.SetParent(go.transform,false);}
}
[MenuItem("Diving in Bangkok/Characters/2 Integrate existing scene")]
public static void Integrate() {
if(EditorApplication.isPlaying || GameObject.Find("Player_Character")) {Debug.Log("Character integration already present, or editor is playing.");return;}
try {
if(!Avatar || !Avatar.isValid || !Load<GameObject>(VisualPrefab)) throw new Exception("Run validated import first.");
backupDir=Path.Combine(Project,"CharacterPipelineBackups",DateTime.Now.ToString("yyyyMMdd_HHmmss")+"_Integration");Directory.CreateDirectory(backupDir);
var scene=EditorSceneManager.GetActiveScene();Backup(scene.path);
foreach(var path in new[]{"Assets/_DivingInBangkok/Prefabs/NPCs/Pedestrian.prefab","Assets/_DivingInBangkok/Prefabs/NPCs/PassengerNPC.prefab"}) {
Backup(path);var root=PrefabUtility.LoadPrefabContents(path);try {NPC(root);PrefabUtility.SaveAsPrefabAsset(root,path);} finally {PrefabUtility.UnloadPrefabContents(root);}
}
var pedestrian=Load<GameObject>("Assets/_DivingInBangkok/Prefabs/NPCs/Pedestrian.prefab");
var variant=(GameObject)PrefabUtility.InstantiatePrefab(pedestrian);variant.name="NPC_Base";PrefabUtility.SaveAsPrefabAsset(variant,Root+"/NPC/Prefabs/NPC_Base.prefab");UnityEngine.Object.DestroyImmediate(variant);
foreach(var p in UnityEngine.Object.FindObjectsByType<PedestrianWalker>(FindObjectsInactive.Include,FindObjectsSortMode.None))NPC(p.gameObject);
foreach(var p in UnityEngine.Object.FindObjectsByType<PassengerNPC>(FindObjectsInactive.Include,FindObjectsSortMode.None))NPC(p.gameObject);
var player=new GameObject("Player_Character");var capsule=player.AddComponent<CharacterController>();capsule.height=1.75f;capsule.radius=.24f;capsule.center=Vector3.up*.875f;capsule.stepOffset=.25f;capsule.skinWidth=.025f;
var visual=Attach(player);var driver=player.AddComponent<DriverOnFootCharacter>();driver.visual=visual;
var ground=new GameObject("GroundCheck");ground.transform.SetParent(player.transform,false);
var prefab=PrefabUtility.SaveAsPrefabAsset(player,Root+"/Player/Prefabs/Player_Character.prefab");UnityEngine.Object.DestroyImmediate(player);
var taxi=UnityEngine.Object.FindFirstObjectByType<TaxiPowertrain>();if(!taxi)throw new Exception("Existing player taxi not found");
var camera=taxi.GetComponent<TaxiCameraController>();var cameraSO=new SerializedObject(camera);
var standing=(Transform)cameraSO.FindProperty("standingView").objectReferenceValue;
var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);instance.transform.position=standing.position;
var d=instance.GetComponent<DriverOnFootCharacter>();d.taxi=taxi;d.input=taxi.GetComponent<TaxiInput>();d.standingView=standing;
PrefabUtility.RecordPrefabInstancePropertyModifications(d);
EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
Debug.Log("CHAR_INTEGRATION_OK pedestrians="+UnityEngine.Object.FindObjectsByType<PedestrianWalker>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length+" passengers="+UnityEngine.Object.FindObjectsByType<PassengerNPC>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length+" player="+instance.name+" backup="+backupDir);
} catch(Exception e){Debug.LogException(e);}
}
}
}