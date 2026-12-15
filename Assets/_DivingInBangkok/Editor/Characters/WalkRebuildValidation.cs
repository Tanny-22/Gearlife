using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;
namespace DivingInBangkok.Editor {
public static class WalkRebuildValidation {
[Serializable]class Row{public string test;public bool passed;public string detail;}
static List<Row> rows;static VehicleDriverAnimation d;static TaxiInput input;static bool inputEnabled,background,running;static int step,lastFrame;static float at,phase,rateError,maxLengthError,maxKneeWrong,drivePoseLeak;static float speedTotal;static int count;static float npcSpeed;static Vector3[] bind;static Vector3 start;static float startTime;static float originalSpeed;
static string[] names={"Initial driving isolation","Exit using existing door sequence","Standing","Start walking","Slow walking","Normal walking five cycles","Turn","Stop","Enter using existing sequence","Driving regression","Exit and walk again","Walking after exit"};
static HumanBodyBones[] bones={HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot};
static void Check(string test,bool pass,string detail){rows.Add(new Row{test=test,passed=pass,detail=detail});Debug.Log("WALK_REBUILD_QA "+test+" "+pass+" "+detail);}
public static void Begin(){if(!EditorApplication.isPlaying||running)return;d=UnityEngine.Object.FindFirstObjectByType<VehicleDriverAnimation>();input=d.input;inputEnabled=input.enabled;input.enabled=false;background=Application.runInBackground;Application.runInBackground=true;originalSpeed=d.locomotion.moveSpeed;running=true;rows=new List<Row>();step=0;lastFrame=-1;at=Time.time;bind=bones.Select(b=>d.visual.animator.avatar.humanDescription.skeleton.First(s=>s.name==d.visual.animator.GetBoneTransform(b).name).position).ToArray();EditorApplication.update+=Tick;}
static void Clear(){speedTotal=0;count=0;rateError=0;maxLengthError=0;maxKneeWrong=0;drivePoseLeak=0;at=Time.time;phase=d.visual.animator.GetCurrentAnimatorStateInfo(0).normalizedTime;start=d.transform.position;startTime=Time.time;}
static void Place(){bool found=false;for(int x=4;x<16&&!found;x+=2)for(int z=-6;z<=6&&!found;z+=2){var p=d.rig.driverExitAnchor.position+d.rig.transform.right*x+d.rig.transform.forward*z;RaycastHit hit;if(Physics.Raycast(p+Vector3.up*2,Vector3.down,out hit,5)&&hit.normal.y>.8f){p.y=hit.point.y+.02f;if(!Physics.CheckCapsule(p+Vector3.up*.36f,p+Vector3.up*1.4f,.3f,~0,QueryTriggerInteraction.Ignore)){d.transform.position=p;found=true;}}}d.locomotion.ResetVertical();}
static void Tick(){try{if(!EditorApplication.isPlaying){Finish();return;}EditorApplication.QueuePlayerLoopUpdate();if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;float age=Time.time-at;var a=d.visual.animator;
float duration=step==5?7:step==1||step==8||step==10?10:step==4?3:2;
if(step==0||step==9){d.taxi.SetControls(step==9?.5f:0,0,0);drivePoseLeak=Mathf.Max(drivePoseLeak,a.GetFloat("WalkPoseWeight"));}
if(step==1||step==8||step==10){d.taxi.SetControls(0,0,0);if(age<.2f&&!d.Transitioning)d.RequestSeatToggle();if(age>2&&(step==8?d.State==VehicleDriverAnimation.DriverState.Driving:d.ControlsWalking))duration=age;}
if(step==3||step==4||step==5||step==6||step==11){d.locomotion.moveSpeed=step==3?.35f:step==4?.25f:.70f;d.locomotion.Move(step==6?Vector2.right:Vector2.up,Time.deltaTime);}
foreach(var cv in UnityEngine.Object.FindObjectsByType<CharacterVisual>(FindObjectsSortMode.None))if(cv!=d.visual)npcSpeed=Mathf.Max(npcSpeed,cv.ActualSpeed);
if(age>.6f&&(step==3||step==4||step==5||step==6||step==11)){speedTotal+=d.visual.ActualSpeed;count++;rateError=Mathf.Max(rateError,Mathf.Abs(a.GetFloat("WalkRate")-d.visual.ActualSpeed/.626122415f));
for(int i=0;i<6;i++)if(i%3!=0){var b=a.GetBoneTransform(bones[i]);maxLengthError=Mathf.Max(maxLengthError,Mathf.Abs(b.localPosition.magnitude-bind[i].magnitude));}
for(int side=0;side<2;side++){var hip=a.GetBoneTransform(bones[side*3]);var knee=a.GetBoneTransform(bones[side*3+1]);var foot=a.GetBoneTransform(bones[side*3+2]);var axis=(foot.position-hip.position).normalized;var bend=Vector3.ProjectOnPlane(knee.position-hip.position,axis);maxKneeWrong=Mathf.Max(maxKneeWrong,-Vector3.Dot(bend,d.visual.visualRoot.forward));}}
if(age<duration)return;
if(step==0||step==9)Check(names[step],d.State==VehicleDriverAnimation.DriverState.Driving&&a.GetFloat("Speed")<.02f&&drivePoseLeak<.001f,"walk pose weight="+drivePoseLeak+" hand errors="+d.LeftHandError+","+d.RightHandError);
if(step==1||step==10){Check(names[step],d.ControlsWalking&&!d.visual.vehicleControlled&&d.GetComponent<CharacterController>().enabled,"state="+d.State);Place();}
if(step==2||step==7)Check(names[step],a.GetFloat("Speed")<.04f,"Speed="+a.GetFloat("Speed"));
if(step==3||step==4||step==5||step==6||step==11){var mean=count>0?speedTotal/count:0;Check(names[step],mean>.15f&&rateError<.05f&&maxLengthError<.0001f&&maxKneeWrong<.005f,"mean horizontal m/s="+mean+" max rate error="+rateError+" max limb length error="+maxLengthError+" backward knee="+maxKneeWrong);
Check(names[step]+" driving layers disabled",a.GetLayerWeight(1)<.0001f&&a.GetLayerWeight(2)<.0001f&&!d.visual.vehicleControlled,"layers="+a.GetLayerWeight(1)+","+a.GetLayerWeight(2));
if(step==5)Check("Five continuous cycles without restart",a.GetCurrentAnimatorStateInfo(0).normalizedTime-phase>5,"phase delta="+(a.GetCurrentAnimatorStateInfo(0).normalizedTime-phase));}
if(step==8)Check(names[step],d.State==VehicleDriverAnimation.DriverState.Driving&&d.taxi.IsSeated,"state="+d.State);
step++;Clear();if(step>=names.Length)Finish();
}catch(Exception e){Check("Exception",false,e.ToString());Finish();}}
static void Finish(){EditorApplication.update-=Tick;running=false;if(input)input.enabled=inputEnabled;Application.runInBackground=background;if(d){d.locomotion.moveSpeed=originalSpeed;d.taxi.SetControls(0,0,0);}if(rows==null)return;Check("Independent existing NPC movement",npcSpeed>.1f,"maximum NPC m/s="+npcSpeed);var dir=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"CharacterPipelineQA/WalkRebuild");Directory.CreateDirectory(dir);File.WriteAllText(dir+"/runtime_walk.json",Newtonsoft.Json.JsonConvert.SerializeObject(rows,Newtonsoft.Json.Formatting.Indented));Debug.Log("WALK_REBUILD_RESULT "+rows.Count(x=>x.passed)+" passed / "+rows.Count+" checks");}
}
}
