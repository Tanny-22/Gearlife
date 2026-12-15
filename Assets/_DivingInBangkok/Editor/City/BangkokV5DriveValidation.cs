using System;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;
namespace DivingInBangkok.EditorTools {
public static class BangkokV5DriveValidation{
static List<Vector3> path;static TaxiPowertrain taxi;static Rigidbody body;static int index,frame;static float started,maxY,maxDeviation,meters;static Vector3 previous;static string label;static EditorApplication.CallbackFunction tick;
public static string Status {get;private set;}="Idle";
public static void Express(bool reverse){var g=UnityEngine.Object.FindFirstObjectByType<RoadGraph>();var edge=g.Edges.First(e=>e.RoadName==(reverse?"V5 Expressway Southbound":"V5 Expressway Northbound"));Begin(edge.Points.ToList(),edge.RoadName);}
public static void Surface(Vector3 from,Vector3 forward,string destination){
var g=UnityEngine.Object.FindFirstObjectByType<RoadGraph>();RoadGraph.RoadSnap snap;int node;Vector3 pos;var target=UnityEngine.Object.FindObjectsByType<MissionTrigger>(FindObjectsSortMode.None).First(t=>t.name.Contains(destination));var p=new List<Vector3>();RoadGraph.Turn turn;float tm,total;
if(!g.TrySnap(from,forward,15,5,out snap)||!g.TryGetDestination(target.transform,out node,out pos)||!g.TryPlan(snap,node,p,out turn,out tm,out total))throw new Exception("No validation route");Begin(p,"Surface to "+destination);}
public static void Begin(List<Vector3> points,string name){
if(!Application.isPlaying)throw new Exception("Play Mode required");Stop();
taxi=UnityEngine.Object.FindFirstObjectByType<TaxiPowertrain>();body=taxi.GetComponent<Rigidbody>();taxi.GetComponent<TaxiInput>().enabled=false;
path=points;label=name;index=0;frame=-1;started=Time.time;maxY=0;maxDeviation=0;meters=0;
body.position=path[0]+Vector3.up*.6f;body.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(path[1]-path[0],Vector3.up));body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;taxi.transform.SetPositionAndRotation(body.position,body.rotation);Physics.SyncTransforms();
var gear=taxi.GetComponent<AutomaticTaxiTransmission>();gear.TrySelect(AutomaticTaxiTransmission.Position.Park,0);if(!taxi.EngineRunning)taxi.ToggleIgnition();gear.TrySelect(AutomaticTaxiTransmission.Position.Drive,0);if(taxi.ParkingBrake)taxi.ToggleParkingBrake();previous=path[0];Status="Running "+label;Time.timeScale=3;Application.runInBackground=true;tick=Advance;EditorApplication.update+=tick;
}
static void Advance(){
if(!Application.isPlaying||!taxi){Stop();return;}if(frame==Time.frameCount)return;frame=Time.frameCount;if(Time.time-started<.3f){previous=taxi.transform.position;return;}var p=taxi.transform.position;meters+=Vector3.Distance(previous,p);previous=p;maxY=Mathf.Max(maxY,p.y);
int nearest=index;float best=float.MaxValue;for(int i=Mathf.Max(0,index-2);i<Mathf.Min(path.Count,index+18);i++){float d=(path[i]-p).sqrMagnitude;if(d<best){best=d;nearest=i;}}index=Mathf.Max(index,nearest);maxDeviation=Mathf.Max(maxDeviation,Mathf.Sqrt(best));
if(index>=path.Count-3&&Vector3.Distance(p,path.Last())<3){Finish(true,"Reached destination");return;}
if(p.y< -2||Time.time-started>240||Mathf.Sqrt(best)>22){Finish(false,"Timeout/fall/deviation");return;}
int look=index;float length=0;while(look<path.Count-1&&length<7.5f){length+=Vector3.Distance(path[look],path[look+1]);look++;}
var direction=Vector3.ProjectOnPlane(path[look]-p,Vector3.up);float angle=Vector3.SignedAngle(taxi.transform.forward,direction,Vector3.up);float target=Mathf.Clamp(11/(1+Mathf.Abs(angle)/20),3.2f,10);
float steer=Mathf.Clamp(angle/28f,-1,1);float throttle=taxi.SpeedMetersPerSecond<target?.5f:0;float brake=taxi.SpeedMetersPerSecond>target+.7f?.5f:0;taxi.SetControls(steer,throttle,brake);
}
static void Finish(bool success,string why){
Status=label+": "+(success?"PASS":"FAIL")+" "+why+" metres="+meters.ToString("F1")+" seconds="+(Time.time-started).ToString("F1")+" maxY="+maxY.ToString("F2")+" deviation="+maxDeviation.ToString("F2")+" position="+taxi.transform.position;
SessionState.SetString(label,Status);Stop();Debug.Log(Status);
}
public static void Stop(){if(tick!=null){EditorApplication.update-=tick;tick=null;}if(taxi){taxi.SetControls(0,0,1);if(!taxi.ParkingBrake)taxi.ToggleParkingBrake();}Time.timeScale=1;}
}}
