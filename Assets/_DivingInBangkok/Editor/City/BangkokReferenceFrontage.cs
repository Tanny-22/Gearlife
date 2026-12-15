using System;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;
namespace DivingInBangkok.EditorTools{public static partial class BangkokV5City{
public static string ReferenceFineInfill(){
if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");InitReference();var main=refRoot.Find("Urban Infill");if(!main)throw new Exception("Run initial density pass first");if(main.Find("Fine Frontage"))throw new Exception("Fine pass already done");
var fine=Group("Fine Frontage",main);occupied=new List<Bounds>();added=0;Physics.SyncTransforms();
foreach(var t in GameObject.Find("_World/MapRoot").GetComponentsInChildren<Transform>()){if(!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))continue;var path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);if(path.Contains("BangkokV5/Buildings")){var b=BoundsOf(t.gameObject);b.Expand(new Vector3(1,0,1));occupied.Add(b);}}
int seed=0;
for(int zi=0;zi<6;zi++)for(int xi=0;xi<6;xi++){
float x0=CX[xi]+18,x1=CX[xi+1]-18,z0=CZ[zi]+19,z1=CZ[zi+1]-19;if(zi==5&&xi>=2&&xi<=5)z0+=36;
string zone=District((x0+x1)*.5f,(z0+z1)*.5f);var lot=new Rect(x0,z0,x1-x0,z1-z0);var block=Group(zone+" Frontage "+xi+"-"+zi,fine);
string[] types=zone=="Business"||zone=="Mixed Use"?new[]{"BLD_V5_ModularTower_12","BLD_URB_Office_01","BLD_V5_ModularTower_16","BLD_URB_Commercial_01"}:zone=="Industrial"?new[]{"BLD_GEN_Warehouse_01","BLD_GEN_Garage_01","BLD_COM_Repair_01","BLD_COM_Convenience_01"}:zone=="Residential"?new[]{"BLD_RES_FamilyHouse_01","BLD_RES_WoodHouse_01","BLD_RES_TownhouseRow_01","BLD_RES_RentalApartment_01"}:new[]{"BLD_COM_Cafe_01","BLD_COM_Pharmacy_01","BLD_COM_Barber_01","BLD_COM_Convenience_01"};
for(float z=z0+5;z<z1-3;z+=4.5f)for(float x=x0+5;x<x1-3;x+=4.5f){int n=added;int first=(seed++)%types.Length;
for(int j=0;j<types.Length&&n==added;j++)TryInfill(types[(first+j)%types.Length],new Vector3(x,0,z),x-CX[xi]<CX[xi+1]-x?90:270,block,lot);}
}
float[] wx={-48,0,48,102,150,204};float[] wz={150,198,246,298,352};
for(int zi=0;zi<wz.Length-1;zi++)for(int xi=0;xi<wx.Length-1;xi++){
var r=new Rect(wx[xi]+12,wz[zi]+12,wx[xi+1]-wx[xi]-24,wz[zi+1]-wz[zi]-24);var block=Group("Old Quarter Courtyard "+xi+"-"+zi,fine);
for(float z=r.yMin+5;z<r.yMax-4;z+=5)for(float x=r.xMin+5;x<r.xMax-4;x+=5){int n=added;foreach(string type in new[]{"BLD_COM_Cafe_01","BLD_COM_Barber_01","BLD_COM_Pharmacy_01"}){if(added!=n)break;TryInfill(type,new Vector3(x,0,z),0,block,r);}}}
CommitReference();return "Fine frontage added="+added+"; total occupied footprints="+occupied.Count;
}
}}