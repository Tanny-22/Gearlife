using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace DivingInBangkok.Editor {
public static class CharacterPipelineQA {
[Serializable] class Check { public string name; public bool pass; public string detail; }
[Serializable] class Report { public string utc; public List<Check> checks=new List<Check>(); }
static Report report; static Keyboard testKeyboard; static bool passengerMoved;
static DriverOnFootCharacter driver; static TaxiPowertrain taxi;
static CharacterVisual[] npcs;
static Vector3 start;static double last,started;static int phase;
static float maxNPCSpeed,maxPlayerSpeed; static bool npcMoved,playerMoved; static bool running; static int lastFrame=-1; static bool previousBackground;
static void Add(string name,bool pass,string detail="") {report.checks.Add(new Check{name=name,pass=pass,detail=detail});Debug.Log("CHAR_QA "+name+" "+(pass?"PASS":"FAIL")+" "+detail);}
static void Save() {
var folder=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"CharacterPipelineQA");Directory.CreateDirectory(folder);
File.WriteAllText(folder+(EditorApplication.isPlaying?"/runtime_validation.json":"/static_validation.json"),JsonUtility.ToJson(report,true));
Debug.Log("CHAR_QA_RESULT "+report.checks.Count(c=>c.pass)+"/"+report.checks.Count+" checks passed; "+folder);
}
[MenuItem("Diving in Bangkok/Characters/3 Static QA")]
public static void StaticQA() {
report=new Report{utc=DateTime.UtcNow.ToString("o")};
var model=AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPipeline.Model);
var avatar=AssetDatabase.LoadAllAssetsAtPath(CharacterPipeline.Model).OfType<Avatar>().First();
Add("Humanoid Avatar",avatar.isValid&&avatar.isHuman,avatar.name);
var imp=(ModelImporter)AssetImporter.GetAtPath(CharacterPipeline.Model);
Add("19 explicit humanoid bones",imp.humanDescription.human.Length==19,string.Join(",",imp.humanDescription.human.Select(b=>b.boneName)));
Add("Unit import scale",imp.globalScale==1 && imp.bakeAxisConversion,"globalScale="+imp.globalScale);
var bones=model.GetComponentsInChildren<Transform>(true);
Add("No control bones",!bones.Any(b=>b.name.StartsWith("CTRL_")||b.name.StartsWith("IK_")||b.name.StartsWith("MCH_")||b.name.StartsWith("FK_")));
foreach(var name in new[]{"Idle","Walk_Loop"}) {
var p=CharacterPipeline.Root+"/Shared/Animations/Character_Base@"+name+".fbx";
var ai=(ModelImporter)AssetImporter.GetAtPath(p);var clip=AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));
Add(name+" timing",Mathf.Abs(clip.length-(name=="Idle"?4:1))<.001f,"seconds="+clip.length+" fps="+clip.frameRate);
Add(name+" shared Avatar and loop",ai.sourceAvatar==avatar&&ai.clipAnimations[0].loopTime&&ai.clipAnimations[0].lockRootPositionXZ&&ai.clipAnimations[0].lockRootRotation);
Add(name+" skeleton-only FBX",!AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>().Any());
}
var cvs=UnityEngine.Object.FindObjectsByType<CharacterVisual>(FindObjectsInactive.Include,FindObjectsSortMode.None);
Add("All scene characters integrated",cvs.Length==14,"count="+cvs.Length);
Add("Independent Animator instances",cvs.Select(c=>c.animator).Distinct().Count()==cvs.Length);
Add("Shared model/controller/Avatar",cvs.All(c=>c.animator&&c.animator.avatar==avatar&&AssetDatabase.GetAssetPath(c.animator.runtimeAnimatorController)==CharacterPipeline.Controller));
Add("Root motion disabled",cvs.All(c=>!c.animator.applyRootMotion));
Add("Shared two mesh resources",cvs.SelectMany(c=>c.visualRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true)).Select(r=>r.sharedMesh).Distinct().Count()==2);
Add("No visual colliders",cvs.All(c=>c.visualRoot.GetComponentsInChildren<Collider>(true).Length==0));
foreach(var m in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Add("Skin "+m.name,m.sharedMesh&&m.bones.Length>0&&m.bones.All(b=>b)&&m.sharedMesh.bindposes.Length==m.bones.Length,"vertices="+m.sharedMesh.vertexCount+" bones="+m.bones.Length+" triangles="+m.sharedMesh.triangles.Length/3);
Debug.Log("CHAR_QA_SKIN_QUALITY "+QualitySettings.skinWeights);
Save();
}
[MenuItem("Diving in Bangkok/Characters/4 Runtime QA")]
public static void StartRuntime() {
if(!EditorApplication.isPlaying){Debug.LogError("Runtime QA requires Play Mode");return;}
if(running)return; running=true; previousBackground=Application.runInBackground; Application.runInBackground=true;
EditorApplication.ExecuteMenuItem("Window/General/Game");
report=new Report{utc=DateTime.UtcNow.ToString("o")};
driver=UnityEngine.Object.FindFirstObjectByType<DriverOnFootCharacter>();taxi=UnityEngine.Object.FindFirstObjectByType<TaxiPowertrain>();
npcs=UnityEngine.Object.FindObjectsByType<CharacterVisual>(FindObjectsSortMode.None).Where(c=>c!=driver.visual).ToArray();
Add("Existing taxi and on-foot wiring",driver&&taxi&&driver.taxi==taxi&&driver.input&&driver.standingView);
Add("Seated player hidden",taxi.IsSeated&&!driver.GetComponent<CharacterController>().enabled&&!driver.visual.visualRoot.gameObject.activeSelf);
foreach(var npc in npcs) {
Add("NPC initialized "+npc.name,npc.animator.isInitialized&&npc.animator.avatar.isValid&&!npc.animator.applyRootMotion);
}
if(taxi.IsSeated)taxi.ToggleSeat();
passengerMoved=false; testKeyboard=InputSystem.AddDevice<Keyboard>("CharacterPipelineTestKeyboard");
started=Time.time;last=EditorApplication.timeSinceStartup;lastFrame=-1;phase=0;maxNPCSpeed=maxPlayerSpeed=0;npcMoved=playerMoved=false;
EditorApplication.update-=Tick;EditorApplication.update+=Tick;
}
static void Tick() {
try {
if(!EditorApplication.isPlaying){EditorApplication.update-=Tick;running=false;return;}
EditorApplication.QueuePlayerLoopUpdate();
if(Time.frameCount==lastFrame)return; lastFrame=Time.frameCount;
double now=EditorApplication.timeSinceStartup;float dt=Mathf.Clamp((float)(now-last),0,.05f);last=now;
foreach(var c in npcs) if(c&&c.ActualSpeed>.1f){npcMoved=true;maxNPCSpeed=Mathf.Max(maxNPCSpeed,c.ActualSpeed);}
if(driver.visual.ActualSpeed>.1f) {playerMoved=true;maxPlayerSpeed=Mathf.Max(maxPlayerSpeed,driver.visual.ActualSpeed);}
double age=Time.time-started;
if(phase==0&&age>1) {
Add("Exit activates collision and visual",driver.IsOnFoot&&driver.GetComponent<CharacterController>().enabled&&driver.visual.visualRoot.gameObject.activeSelf);
var anim=driver.visual.animator;
var a=anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);var b=anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
Add("Idle lowered arms, no gameplay T-pose",(b.position-a.position).y<-.08f,"upperArm deltaY="+(b.position-a.position).y);
Add("Stationary player Idle",anim.GetFloat("Speed")<.04f,"speed="+anim.GetFloat("Speed"));
start=driver.transform.position; InputSystem.QueueStateEvent(testKeyboard,new KeyboardState(Key.W));phase=1;
}
if(phase==1) {
// W input drives the existing configured action and normal gameplay Update.
if(age>3) {
InputSystem.QueueStateEvent(testKeyboard,new KeyboardState());
Add("Actual player capsule movement",Vector3.ProjectOnPlane(driver.transform.position-start,Vector3.up).magnitude>.3f,"distance="+Vector3.Distance(driver.transform.position,start));
Add("Player Walk from measured movement",playerMoved&&driver.visual.animator.GetFloat("Speed")>.1f,"max speed="+maxPlayerSpeed+" animator="+driver.visual.animator.GetFloat("Speed"));
phase=2;
}
}
if(phase==2 && age>4) {
Add("Player returns to Idle",driver.visual.animator.GetFloat("Speed")<.04f,"speed="+driver.visual.animator.GetFloat("Speed"));
Add("Camera follows on-foot character",(driver.standingView.position-driver.transform.position).magnitude<4,"offset="+(driver.standingView.position-driver.transform.position));
var cv=driver.visual;var old=cv.animator;float before=cv.ActualSpeed;var rootPosition=driver.transform.position;
bool replaced=cv.ReplaceVisual(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPipeline.VisualPrefab));
Add("Compatible visual replacement",replaced&&cv.animator!=old&&cv.animator.avatar==old.avatar&&driver.transform.position==rootPosition&&cv.ActualSpeed==before);
phase=3;
}
if(phase==3&&age>8) {
Add("Existing NPC movement drives Walk",npcMoved,"max NPC speed="+maxNPCSpeed);
Add("Independent NPC playback",npcs.Select(c=>c.animator.GetInstanceID()).Distinct().Count()==npcs.Length,"count="+npcs.Length);
var passenger=UnityEngine.Object.FindFirstObjectByType<PassengerNPC>();var cv=passenger.GetComponent<CharacterVisual>();
passenger.WaitAt(passenger.transform.position);passenger.WalkTo(passenger.transform.position+Vector3.forward*2.2f,false);
phase=4;
}
if(phase==4) {
var p=UnityEngine.Object.FindFirstObjectByType<PassengerNPC>();p.Advance(Time.deltaTime);if(p.GetComponent<CharacterVisual>().ActualSpeed>.1f)passengerMoved=true;
}
if(phase==4&&age>9.5) {
var passenger=UnityEngine.Object.FindFirstObjectByType<PassengerNPC>();var cv=passenger.GetComponent<CharacterVisual>();
Add("Passenger movement integration",passengerMoved && !passenger.IsWalking,"measuredSpeed="+cv.ActualSpeed);
taxi.ToggleSeat();phase=5;
}
if(phase==5&&age>10) {
Add("Reentry restores seated state",taxi.IsSeated&&!driver.GetComponent<CharacterController>().enabled&&!driver.visual.visualRoot.gameObject.activeSelf);
EditorApplication.update-=Tick;running=false;Application.runInBackground=previousBackground;if(testKeyboard!=null)InputSystem.RemoveDevice(testKeyboard);Save();
}
} catch(Exception e){EditorApplication.update-=Tick;Add("Runtime exception",false,e.ToString());Save();Debug.LogException(e);}
}
}
}