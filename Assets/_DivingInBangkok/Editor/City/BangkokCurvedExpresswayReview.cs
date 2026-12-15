using System;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;
namespace DivingInBangkok.EditorTools{public static partial class BangkokV5City{
public static string ReviewCurvedExpressway(){
if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");city=GameObject.Find("_World/MapRoot/Bangkok V5 City").transform;markRoot=city.Find("Lane Markings");var old=city.Find("Elevated Expressway");if(old.Find("Reviewed Curved Deck"))throw new Exception("Curved deck already reviewed");
asphalt=old.Find("Expressway Deck Surface").GetComponent<Renderer>().sharedMaterial;concrete=old.Find("Concrete Bridge Deck").GetComponent<Renderer>().sharedMaterial;
var graph=UnityEngine.Object.FindFirstObjectByType<RoadGraph>();var ns=new SerializedObject(graph).FindProperty("nodes");var lines=new List<Vector3[]>();
foreach(SerializedProperty n in ns)foreach(SerializedProperty e in n.FindPropertyRelative("exits")){
if(!e.FindPropertyRelative("roadName").stringValue.Contains("Expressway"))continue;var pts=new List<Vector3>{((Transform)n.FindPropertyRelative("point").objectReferenceValue).position};foreach(SerializedProperty v in e.FindPropertyRelative("via"))pts.Add(((Transform)v.objectReferenceValue).position);pts.Add(((Transform)e.FindPropertyRelative("destination").objectReferenceValue).position);lines.Add(pts.ToArray());}
lines[1]=lines[1].Reverse().ToArray();var p=new List<Vector3>();for(int i=0;i<lines[0].Length;i++)p.Add((lines[0][i]+lines[1][i])*.5f);
foreach(Transform t in old)if(t.name=="Expressway Deck Surface"||t.name=="Concrete Bridge Deck"||t.name=="Concrete Safety Barrier")t.gameObject.SetActive(false);
var root=Group("Reviewed Curved Deck",old);var top=Strip("Curved Expressway Asphalt",p.Select(v=>v+Vector3.up*.015f).ToList(),22,asphalt,root);
var vtx=new List<Vector3>();var tris=new List<int>();
for(int i=0;i<p.Count;i++){var side=Vector3.Cross(Vector3.up,Tangent(p,i)).normalized*11.4f;vtx.Add(p[i]-side-Vector3.up*.02f);vtx.Add(p[i]+side-Vector3.up*.02f);vtx.Add(p[i]-side-Vector3.up*.55f);vtx.Add(p[i]+side-Vector3.up*.55f);if(i==p.Count-1)continue;int a=i*4,b=a+4;tris.AddRange(new[]{a,b,a+1,a+1,b,b+1,a+2,a+3,b+2,a+3,b+3,b+2,a,a+2,b,a+2,b+2,b,a+1,b+1,a+3,a+3,b+1,b+3});}
tris.AddRange(new[]{0,1,2,1,3,2});int last=(p.Count-1)*4;tris.AddRange(new[]{last,last+2,last+1,last+1,last+2,last+3});
RefMesh("Solid Curved Concrete Deck",vtx.ToArray(),tris.ToArray(),concrete,root,true);
float length=0;var distances=new float[p.Count];for(int i=1;i<p.Count;i++){length+=Vector3.Distance(p[i],p[i-1]);distances[i]=length;}
int rails=0;foreach(int sign in new[]{-1,1}){var rail=Offset(p,sign*11.1f);for(int i=1;i<rail.Count;i++){if(distances[i]<40||length-distances[i]<55)continue;var d=rail[i]-rail[i-1];if(d.magnitude<.05f)continue;var go=Cube("Curved Deck Safety Barrier",(rail[i]+rail[i-1])*.5f+Vector3.up*.53f,new Vector3(.38f,1.05f,d.magnitude+.03f),concrete,root);go.transform.rotation=Quaternion.LookRotation(d);rails++;}}
float previous=-100;int beams=0;for(int i=0;i<p.Count;i++){if(p[i].y<7.3f||distances[i]-previous<32)continue;previous=distances[i];var beam=Cube("Curved Deck Cap Beam",p[i]-Vector3.up*.92f,new Vector3(23,.65f,1.2f),concrete,root);beam.transform.rotation=Quaternion.LookRotation(Tangent(p,i));beams++;}
var weather=new SerializedObject(UnityEngine.Object.FindFirstObjectByType<WeatherController>());Append(weather.FindProperty("roadRenderers"),top.GetComponent<Renderer>());weather.ApplyModifiedPropertiesWithoutUndo();Physics.SyncTransforms();CommitReference();return "Curved expressway rebuilt: width22m rails="+rails+" capBeams="+beams+" centerline="+length;
}
}}