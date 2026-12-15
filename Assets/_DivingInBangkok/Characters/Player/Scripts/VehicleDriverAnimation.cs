using System;
using UnityEngine;
using UnityEngine.Rendering;
namespace DivingInBangkok {
[DefaultExecutionOrder(300)]
public sealed class VehicleDriverAnimation : MonoBehaviour {
public enum DriverState {OnFoot,WaitingToEnter,Entering,Driving,WaitingToExit,Exiting,ClosingDoor}
public DriverOnFootCharacter locomotion;public CharacterVisual visual;public TaxiPowertrain taxi;public TaxiInput input;public DriverRigAnchors rig;public PhoneViewmodel phone;[Range(.3f,1.2f)]public float handScale=.7f;Vector3 leftHandRest,rightHandRest;bool handRestKnown;
public DriverState State{get;private set;}=DriverState.Driving;
public bool ControlsWalking=>State==DriverState.OnFoot;
public bool Transitioning=>State!=DriverState.OnFoot&&State!=DriverState.Driving;
public float SteeringAngle{get;private set;} public int ShiftCount{get;private set;} public int HandbrakeCount{get;private set;}
public float LeftHandError{get;private set;} public float RightHandError{get;private set;}public float RightFootError{get;private set;}
CharacterController capsule;Animator animator;Quaternion wheelRest;Quaternion acceleratorRest;Vector3 startPosition;Quaternion startRotation;float elapsed,gestureElapsed=99;int gesture;float lastSelector;bool lastBrake;bool entering;
Vector3 footLocal,footVelocity;bool footInitialized;
float leftRegrip,rightRegrip;int regripSector;float regripAge=99;bool previousControlsLock;Renderer[] renderers;bool[] hidden;bool cameraHidden;
static readonly int IsDriving=Animator.StringToHash("IsDriving");
void Awake(){
if(!taxi)taxi=FindFirstObjectByType<TaxiPowertrain>();if(!rig&&taxi)rig=taxi.GetComponent<DriverRigAnchors>();if(!phone)phone=FindFirstObjectByType<PhoneViewmodel>(FindObjectsInactive.Include);if(!input&&taxi)input=taxi.GetComponent<TaxiInput>();
if(!locomotion)locomotion=GetComponent<DriverOnFootCharacter>();if(!visual)visual=GetComponent<CharacterVisual>();capsule=GetComponent<CharacterController>();
if(!taxi||!rig||!visual||!rig.driverSeatAnchor){enabled=false;Debug.LogError("Driver animation references incomplete",this);return;}if(!visual.animator){enabled=false;return;}/* no player model: nothing to animate */
wheelRest=rig.steeringWheel.localRotation;acceleratorRest=rig.acceleratorTarget.parent.localRotation;lastSelector=taxi.Transmission.SelectorPosition;lastBrake=taxi.ParkingBrake;
RenderPipelineManager.beginCameraRendering+=BeforeCamera;RenderPipelineManager.endCameraRendering+=AfterCamera;
}
void Start(){
BindVisual();{var h0=animator.GetBoneTransform(HumanBodyBones.RightHand);if(h0){var sk=animator.avatar.humanDescription.skeleton;rightHandLocalRest=h0.localRotation;var f0=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);if(f0)rightForearmLocalRest=f0.localRotation;foreach(var b in sk){if(b.name==h0.name)rightHandLocalRest=b.rotation;if(f0&&b.name==f0.name)rightForearmLocalRest=b.rotation;var u0=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);if(u0&&b.name==u0.name)rightUpperArmLocalRest=b.rotation;}}}visual.vehicleControlled=taxi.IsSeated;State=taxi.IsSeated?DriverState.Driving:DriverState.OnFoot;
visual.visualRoot.gameObject.SetActive(true);capsule.enabled=!taxi.IsSeated;
if(taxi.IsSeated){AlignSeat();animator.SetBool(IsDriving,true);animator.Play("Base Layer.Vehicle.Driving_Idle",0,0);animator.Update(0);}
}
void BindVisual(){animator=visual.animator;renderers=visual.firstPersonHiddenRenderers!=null&&visual.firstPersonHiddenRenderers.Length>0?visual.firstPersonHiddenRenderers:visual.visualRoot.GetComponentsInChildren<Renderer>(true);hidden=new bool[renderers.Length];animator.applyRootMotion=false;}
public bool RequestSeatToggle(){
if(!enabled)return false;if(Transitioning)return true;
if(taxi.SpeedMetersPerSecond>.25f)return true;
entering=State==DriverState.OnFoot;elapsed=0;startPosition=transform.position;startRotation=transform.rotation;
previousControlsLock=input.ServiceControlsLocked;input.SetServiceControlsLocked(true);capsule.enabled=false;visual.vehicleControlled=true;visual.visualRoot.gameObject.SetActive(true);
rig.doors.SetOpen(1,true);State=entering?DriverState.WaitingToEnter:DriverState.WaitingToExit;return true;
}
void Update(){
if(!rig||!visual.animator)return;if(animator!=visual.animator)BindVisual();
float dt=Time.deltaTime;if(dt<=0)return;gestureElapsed+=dt;elapsed+=dt;
bool drive=State==DriverState.Driving;
animator.SetBool(IsDriving,State!=DriverState.OnFoot);
animator.SetFloat("Throttle",taxi.ThrottleDemand);animator.SetFloat("Brake",taxi.BrakeDemand);
animator.SetFloat("Pedal",taxi.BrakeDemand>.02f?-taxi.BrakeDemand:taxi.ThrottleDemand,.12f,dt);
animator.SetLayerWeight(animator.GetLayerIndex("Driver Left Arm"),drive?1:0);
animator.SetLayerWeight(animator.GetLayerIndex("Driver Right Leg"),drive?1:0);
if(State==DriverState.WaitingToEnter){float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.4f));transform.position=Vector3.Lerp(startPosition,rig.driverEntryAnchor.position,t);transform.rotation=Quaternion.Slerp(startRotation,rig.driverEntryAnchor.rotation,t);}
if(State==DriverState.WaitingToEnter||State==DriverState.WaitingToExit){
if(rig.doors.DriverOpen){elapsed=0;State=entering?DriverState.Entering:DriverState.Exiting;animator.SetTrigger(entering?"EnterVehicle":"ExitVehicle");}
}
else if(State==DriverState.Entering||State==DriverState.Exiting){
if(elapsed>=2){if(entering){if(!taxi.IsSeated)taxi.ToggleSeat();AlignSeat();}else{if(taxi.IsSeated)taxi.ToggleSeat();transform.SetPositionAndRotation(rig.driverExitAnchor.position,rig.driverExitAnchor.rotation);}
rig.doors.SetOpen(1,false);elapsed=0;State=DriverState.ClosingDoor;}
}
else if(State==DriverState.ClosingDoor){
rig.doors.SetOpen(1,false);
if(rig.doors.DriverClosed){State=entering?DriverState.Driving:DriverState.OnFoot;visual.vehicleControlled=entering;capsule.enabled=!entering;input.SetServiceControlsLocked(previousControlsLock);
if(!entering){locomotion.ResetVertical();animator.SetBool(IsDriving,false);}else animator.SetBool(IsDriving,true);}
}
if(drive){
float selector=taxi.Transmission.SelectorPosition;
if(Mathf.Abs(selector-lastSelector)>.001f){ShiftCount++;StartGesture(1,"ShiftGear");}lastSelector=selector;
if(taxi.ParkingBrake!=lastBrake){HandbrakeCount++;StartGesture(2,"Handbrake");}lastBrake=taxi.ParkingBrake;
}
}
void StartGesture(int kind,string trigger){gesture=kind;gestureElapsed=0;animator.SetTrigger(trigger);}
void AlignSeat(){transform.SetPositionAndRotation(rig.driverSeatAnchor.position-rig.transform.up*rig.hipHeight,rig.transform.rotation);visual.visualRoot.localRotation=Quaternion.identity;}
void LateUpdate(){
if(!rig||!animator)return;float dt=Time.deltaTime;
if(State==DriverState.Driving||State==DriverState.WaitingToExit||State==DriverState.ClosingDoor&&entering)AlignSeat();
if(State==DriverState.Entering||State==DriverState.Exiting){
float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/2));
var seated=rig.driverSeatAnchor.position-rig.transform.up*rig.hipHeight;
var outside=rig.driverEntryAnchor.position;
transform.position=entering?Vector3.Lerp(outside,seated,t):Vector3.Lerp(seated,rig.driverExitAnchor.position,t);
transform.rotation=Quaternion.Slerp(entering?rig.driverEntryAnchor.rotation:rig.transform.rotation,entering?rig.transform.rotation:rig.driverExitAnchor.rotation,t);
visual.visualRoot.localRotation=Quaternion.identity;
}
if(State==DriverState.OnFoot)return;
Quaternion q=Quaternion.Inverse(wheelRest)*rig.steeringWheel.localRotation;q.ToAngleAxis(out float angle,out Vector3 axis);if(angle>180)angle-=360;
SteeringAngle=angle*Mathf.Sign(Vector3.Dot(axis,rig.steeringAxisLocal));animator.SetFloat("Steering",Mathf.Clamp(-SteeringAngle/rig.steeringRange,-1,1),.1f,Mathf.Max(.0001f,dt));
if(State!=DriverState.Driving)return;
int sector=Mathf.RoundToInt(SteeringAngle/100f);if(sector!=regripSector){regripSector=sector;regripAge=0;}regripAge+=dt;
float target=-sector*100f;leftRegrip=Mathf.MoveTowards(leftRegrip,target,dt*360);
if(regripAge>.18f)rightRegrip=Mathf.MoveTowards(rightRegrip,target,dt*360);
Vector3 center=rig.steeringWheel.TransformPoint(rig.steeringCenterLocal);Vector3 normal=rig.steeringWheel.TransformDirection(rig.steeringAxisLocal).normalized;
Vector3 left=center+Quaternion.AngleAxis(leftRegrip,normal)*(rig.steeringGripLeft.position-center);
Vector3 right=center+Quaternion.AngleAxis(rightRegrip,normal)*(rig.steeringGripRight.position-center);
Vector3 wristOffset=-rig.transform.forward*rig.wristToGrip;
float reach=Mathf.Sin(Mathf.Clamp01(gestureElapsed/1.2f)*Mathf.PI);reach*=reach;
if(gestureElapsed<1.2f)left=Vector3.Lerp(left,gesture==1?rig.gearSelectorTarget.position:rig.handbrakeTarget.position,reach);
Solve(HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,left+wristOffset,rig.transform.position-rig.transform.right+rig.transform.up*.25f);
Vector3 rightGoal=right+wristOffset;if(phone&&phone.Grip&&phone.HandWeight>0f)rightGoal=Vector3.Lerp(rightGoal,phone.Grip.position,phone.HandWeight);
Solve(HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,rightGoal,RightElbowPole());
if(phone&&phone.Grip&&phone.HandWeight>0f){var rh=animator.GetBoneTransform(HumanBodyBones.RightHand);if(phoneHandFollowGrip){rh.rotation=Quaternion.Slerp(rh.rotation,phone.HandRotation,phone.HandWeight);SpreadWristTwist(animator.GetBoneTransform(HumanBodyBones.RightLowerArm),rh);}else{var ua=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);var fa=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);RemoveTwist(ua,rightUpperArmLocalRest,fa.localPosition,phone.HandWeight);Solve(HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,rightGoal,RightElbowPole());RemoveTwist(fa,rightForearmLocalRest,rh.localPosition,phone.HandWeight);rh.localRotation=Quaternion.Slerp(rh.localRotation,rightHandLocalRest,phone.HandWeight);}}
{var lh2=animator.GetBoneTransform(HumanBodyBones.LeftHand);var rh2=animator.GetBoneTransform(HumanBodyBones.RightHand);if(!handRestKnown){leftHandRest=lh2.localScale;rightHandRest=rh2.localScale;handRestKnown=true;}lh2.localScale=leftHandRest*handScale;rh2.localScale=rightHandRest*handScale;}
LeftHandError=Vector3.Distance(animator.GetBoneTransform(HumanBodyBones.LeftHand).position,left+wristOffset);RightHandError=Vector3.Distance(animator.GetBoneTransform(HumanBodyBones.RightHand).position,right+wristOffset);
Vector3 footTarget=(taxi.BrakeDemand>.02f?rig.brakeTarget:rig.acceleratorTarget).position-rig.transform.forward*.05f-rig.transform.up*.11f;
if(!footInitialized){footLocal=rig.transform.InverseTransformPoint(footTarget);footInitialized=true;}
footLocal=Vector3.SmoothDamp(footLocal,rig.transform.InverseTransformPoint(footTarget),ref footVelocity,.12f,Mathf.Infinity,Mathf.Max(.0001f,dt));footTarget=rig.transform.TransformPoint(footLocal);
var rightFoot=animator.GetBoneTransform(HumanBodyBones.RightFoot);var leftFoot=animator.GetBoneTransform(HumanBodyBones.LeftFoot);
Solve(HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,footTarget,rig.driverSeatAnchor.position+rig.transform.forward+rig.transform.right*.2f);
Solve(HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,rig.leftFootRest.position,rig.driverSeatAnchor.position+rig.transform.forward-rig.transform.right*.2f);
RightFootError=Vector3.Distance(rightFoot.position,footTarget);
if(taxi.BrakeDemand<=.02f){var pedal=rig.acceleratorTarget.parent;var frame=pedal.parent.rotation;rightFoot.rotation=frame*(pedal.localRotation*Quaternion.Inverse(acceleratorRest))*Quaternion.Inverse(frame)*rightFoot.rotation;}
}
[Tooltip("ตำแหน่งที่ข้อศอกขวาชี้ไปหาตอนถือมือถือ (เทียบกับรถ: x=ขวา y=บน z=หน้า)")]public Vector3 phoneElbowPole=new Vector3(.6f,-.6f,-.2f);
Vector3 RightElbowPole(){Vector3 wheelPole=rig.transform.position+rig.transform.right+rig.transform.up*.25f;if(!phone||phone.HandWeight<=0f)return wheelPole;Vector3 phonePole=rig.transform.TransformPoint(phoneElbowPole);return Vector3.Lerp(wheelPole,phonePole,phone.HandWeight);}
[Range(0f,1f),Tooltip("สัดส่วนการบิดที่ย้ายจากข้อมือไปปลายแขน กันแขนแบน")]public float forearmTwistShare=.8f;[Tooltip("ปิดไว้ = มือต่อตรงจากปลายแขน ไม่บิด (แขนไม่แบน)")]public bool phoneHandFollowGrip=false;Quaternion rightHandLocalRest=Quaternion.identity,rightForearmLocalRest=Quaternion.identity,rightUpperArmLocalRest=Quaternion.identity;bool rightHandRestKnown;
void SpreadWristTwist(Transform forearm,Transform hand){if(!forearm||!hand||forearmTwistShare<=0f)return;Quaternion handWorld=hand.rotation;Vector3 axis=(hand.position-forearm.position).normalized;Quaternion rel=Quaternion.Inverse(forearm.rotation)*handWorld;Vector3 local=forearm.InverseTransformDirection(axis);float twist=2f*Mathf.Atan2(Vector3.Dot(new Vector3(rel.x,rel.y,rel.z),local),rel.w)*Mathf.Rad2Deg;if(twist>180f)twist-=360f;if(twist<-180f)twist+=360f;forearm.rotation=Quaternion.AngleAxis(twist*forearmTwistShare,axis)*forearm.rotation;hand.rotation=handWorld;}
static void RemoveTwist(Transform bone,Quaternion bindLocal,Vector3 childLocal,float weight){if(!bone||weight<=0f||childLocal.sqrMagnitude<1e-8f)return;Vector3 ax=childLocal.normalized;Quaternion d=Quaternion.Inverse(bindLocal)*bone.localRotation;Vector3 r=new Vector3(d.x,d.y,d.z);Vector3 pr=Vector3.Project(r,ax);Quaternion twist=new Quaternion(pr.x,pr.y,pr.z,d.w);float m=Mathf.Sqrt(twist.x*twist.x+twist.y*twist.y+twist.z*twist.z+twist.w*twist.w);if(m<1e-6f)return;twist=new Quaternion(twist.x/m,twist.y/m,twist.z/m,twist.w/m);Quaternion swing=d*Quaternion.Inverse(twist);bone.localRotation=Quaternion.Slerp(bone.localRotation,bindLocal*swing,weight);}
void Solve(HumanBodyBones a,HumanBodyBones b,HumanBodyBones c,Vector3 goal,Vector3 pole){CharacterLimbIK.Solve(animator,a,b,c,goal,pole,rig.transform.up);}
void BeforeCamera(ScriptableRenderContext context,Camera camera){
if(!rig||camera!=rig.driverCamera||State==DriverState.OnFoot||renderers==null)return;
cameraHidden=true;for(int i=0;i<renderers.Length;i++)if(renderers[i]){hidden[i]=renderers[i].forceRenderingOff;renderers[i].forceRenderingOff=true;}
}
void AfterCamera(ScriptableRenderContext context,Camera camera){
if(!cameraHidden||camera!=rig.driverCamera)return;cameraHidden=false;for(int i=0;i<renderers.Length;i++)if(renderers[i])renderers[i].forceRenderingOff=hidden[i];
}
void OnDestroy(){RenderPipelineManager.beginCameraRendering-=BeforeCamera;RenderPipelineManager.endCameraRendering-=AfterCamera;}
}
}