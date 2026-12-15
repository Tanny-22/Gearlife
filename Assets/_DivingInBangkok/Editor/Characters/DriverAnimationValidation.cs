using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;
namespace DivingInBangkok.Editor {
public static class DriverAnimationValidation {
[Serializable] class Check {public string name,status,detail;}
[Serializable] class Report {public List<Check> checks=new List<Check>();public string fixture="Play Mode; frozen chassis for safe visual-control inspection; existing controllers, wheel actuator and pedal actuator run normally.";}
static Report report;static VehicleDriverAnimation d;static TaxiPowertrain taxi;static TaxiInput input;static Rigidbody body;static RigidbodyConstraints originalConstraints;static bool background,inputEnabled,running;static int step,lastFrame;static float at;static Vector3 start;static float maxNPC,phaseStart;static int shifts,brakes;
static readonly string[] names={"Driving idle","Steer left","Steer right","Full lock and accelerate","Full lock and brake","Accelerator","Brake","Gear change","Handbrake","Exit vehicle","Slow walking","Normal walking for consecutive cycles","Turn while walking","Stop","Enter vehicle"};
static void CheckIt(string name,bool pass,string detail=""){report.checks.Add(new Check{name=name,status=pass?"PASS":"FAIL",detail=detail});Debug.Log("DRIVER_QA "+name+" "+(pass?"PASS":"FAIL")+" "+detail);}
[MenuItem("Diving in Bangkok/Driver Animations/Validate runtime")]
public static void Begin(){
if(!EditorApplication.isPlaying||running)return;d=UnityEngine.Object.FindFirstObjectByType<VehicleDriverAnimation>();if(!d){Debug.LogError("Driver component missing");return;}
report=new Report();taxi=d.taxi;input=d.input;body=taxi.GetComponent<Rigidbody>();originalConstraints=body.constraints;body.constraints=RigidbodyConstraints.FreezeAll;
background=Application.runInBackground;Application.runInBackground=true;inputEnabled=input.enabled;input.enabled=false;running=true;step=0;lastFrame=-1;at=Time.time;maxNPC=0;
EditorApplication.update+=Tick;Debug.Log("DRIVER_QA_BEGIN");
}
static void Tick(){
try{
if(!EditorApplication.isPlaying){Finish();return;}EditorApplication.QueuePlayerLoopUpdate();if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
foreach(var cv in UnityEngine.Object.FindObjectsByType<CharacterVisual>(FindObjectsSortMode.None))if(cv!=d.visual)maxNPC=Mathf.Max(maxNPC,cv.ActualSpeed);
float age=Time.time-at;float duration=step==11?3.5f:step==9||step==14?9:step==3||step==4?2.5f:1.5f;
switch(step){
case 0:taxi.SetControls(0,0,0);break;
case 1:taxi.SetControls(-.5f,0,0);break;
case 2:taxi.SetControls(.5f,0,0);break;
case 3:taxi.SetControls(-1,.7f,0);break;
case 4:taxi.SetControls(1,0,.7f);break;
case 5:taxi.SetControls(0,1,0);break;
case 6:taxi.SetControls(0,0,1);break;
case 7:taxi.SetControls(0,0,0);if(age<.2f)((AutomaticTaxiTransmission)taxi.Transmission).TrySelect(AutomaticTaxiTransmission.Position.Neutral,0);break;
case 8:if(age<.1f&&d.HandbrakeCount==brakes)taxi.ToggleParkingBrake();break;
case 9:if(age<.15f&&!d.Transitioning)d.RequestSeatToggle();if(d.ControlsWalking&&age>2)duration=age;break;
case 10:d.locomotion.moveSpeed=.35f;d.locomotion.Move(Vector2.up,Time.deltaTime);break;
case 11:d.locomotion.moveSpeed=.70f;d.locomotion.Move(Vector2.up,Time.deltaTime);break;
case 12:d.locomotion.Move(Vector2.right,Time.deltaTime);break;
case 13:break;
case 14:if(age<.15f&&!d.Transitioning)d.RequestSeatToggle();if(d.State==VehicleDriverAnimation.DriverState.Driving&&age>2)duration=age;break;
}
if(age<duration)return;
var anim=d.visual.animator;
if(step==0){
CheckIt(names[step],d.State==VehicleDriverAnimation.DriverState.Driving&&anim.GetFloat("Speed")<.02f,"state="+d.State);
CheckIt("Seat pelvis alignment",Vector3.Distance(anim.GetBoneTransform(HumanBodyBones.Hips).position,d.rig.driverSeatAnchor.position)<.015f);
var mesh=new Mesh();float top=-100;foreach(var r in d.visual.visualRoot.GetComponentsInChildren<SkinnedMeshRenderer>()){r.BakeMesh(mesh);foreach(var p in mesh.vertices)top=Mathf.Max(top,d.rig.transform.InverseTransformPoint(r.transform.TransformPoint(p)).y);}UnityEngine.Object.DestroyImmediate(mesh);
CheckIt("Head clearance against measured inner roof",top<.9201f,"skinned top="+top+" roof=.9201; preserved character proportion conflict");
}
if(step>=1&&step<=6){
CheckIt(names[step],step==1?d.SteeringAngle>5:step==2?d.SteeringAngle< -5:step==3?d.SteeringAngle>80&&taxi.ThrottleDemand>.6f:step==4?d.SteeringAngle< -80&&taxi.BrakeDemand>.6f:step==5?taxi.ThrottleDemand>.9f:taxi.BrakeDemand>.9f,"wheel="+d.SteeringAngle+" hands="+d.LeftHandError+","+d.RightHandError+" foot="+d.RightFootError);
CheckIt(names[step]+" hand reach",Mathf.Max(d.LeftHandError,d.RightHandError)<.03f,"left/right wrist target error="+d.LeftHandError+","+d.RightHandError);
}
if(step==7)CheckIt(names[step],d.ShiftCount==shifts+1,"event count="+d.ShiftCount+" (selector state, not held key)");
if(step==8)CheckIt(names[step],d.HandbrakeCount==brakes+1,"event count="+d.HandbrakeCount);
if(step==9){
CheckIt(names[step],d.ControlsWalking&&d.GetComponent<CharacterController>().enabled&&!taxi.IsSeated,"state="+d.State);
Vector3 safe=d.rig.driverExitAnchor.position+d.rig.transform.right*4;bool found=false;for(int x=4;x<15&&!found;x+=2)for(int z=-6;z<=6&&!found;z+=2){Vector3 candidate=d.rig.driverExitAnchor.position+d.rig.transform.right*x+d.rig.transform.forward*z;RaycastHit hit;if(Physics.Raycast(candidate+Vector3.up*2,Vector3.down,out hit,5)&&hit.normal.y>.8f){candidate.y=hit.point.y+.02f;if(!Physics.CheckCapsule(candidate+Vector3.up*.36f,candidate+Vector3.up*1.4f,.3f,~0,QueryTriggerInteraction.Ignore)){safe=candidate;found=true;}}}d.transform.position=safe;d.locomotion.ResetVertical();start=d.transform.position;
}
if(step==10||step==11)CheckIt(names[step],d.visual.ActualSpeed>.1f&&anim.GetFloat("WalkRate")>0&&anim.GetFloat("WalkRate")<1.6f,"measured="+d.visual.ActualSpeed+" rate="+anim.GetFloat("WalkRate")+" cycle phase="+anim.GetCurrentAnimatorStateInfo(0).normalizedTime);
if(step==11)CheckIt("Continuous cycles do not restart",anim.GetCurrentAnimatorStateInfo(0).normalizedTime-phaseStart>2,"phase delta="+(anim.GetCurrentAnimatorStateInfo(0).normalizedTime-phaseStart));
if(step==12)CheckIt(names[step],d.visual.ActualSpeed>.1f,"position="+d.transform.position+" visual forward="+d.visual.visualRoot.forward);
if(step==13){CheckIt(names[step],anim.GetFloat("Speed")<.04f,"speed="+anim.GetFloat("Speed"));CheckIt("Existing NPC controllers move independently",maxNPC>.1f,"maximum NPC speed="+maxNPC);}
if(step==14)CheckIt(names[step],d.State==VehicleDriverAnimation.DriverState.Driving&&taxi.IsSeated&&!d.GetComponent<CharacterController>().enabled,"state="+d.State);
step++;at=Time.time;shifts=d.ShiftCount;brakes=d.HandbrakeCount;phaseStart=anim.GetCurrentAnimatorStateInfo(0).normalizedTime;
if(step>=names.Length)Finish();
}catch(Exception e){CheckIt("Runtime exception",false,e.ToString());Finish();}
}
static void Finish(){
EditorApplication.update-=Tick;running=false;
if(body)body.constraints=originalConstraints;if(input)input.enabled=inputEnabled;Application.runInBackground=background;if(d)d.locomotion.moveSpeed=.70f;
if(report==null)return;
report.checks.Add(new Check{name="Physical brake / selector / handbrake contact",status="UNAVAILABLE",detail="Those separate actuators are absent in the preserved taxi mesh; targets are virtual."});
var dir=Path.Combine(DriverAnimationAuthoring.Project,"CharacterPipelineQA","DriverRework");Directory.CreateDirectory(dir);File.WriteAllText(dir+"/runtime_validation.json",JsonUtility.ToJson(report,true));
Debug.Log("DRIVER_QA_RESULT "+report.checks.Count(c=>c.status=="PASS")+" passed; "+report.checks.Count(c=>c.status=="FAIL")+" failed; report="+dir);
}
}
}