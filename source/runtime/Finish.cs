using System;
using UnityEngine;
using HarmonyLib;
public sealed partial class Calibration {
 Type tipType;
 bool TipInput(object state,Hand hand){
  if(bench||state.GetType()!=detect)return false;
  var obj=ReadProp(MemberVR(state,"cursorSelectionService"),"DetectedGameObject") as GameObject;
  if(!obj||!obj.transform.parent)return false;
  if(tipType==null)tipType=AccessTools.TypeByName("Restory.Gameplay.Tips.TipBox");
  if(tipType==null||!obj.transform.parent.GetComponent(tipType))return false;
  LightRay(cursorHand);
  if(!gripAction||!hand.grip)return true;
  ResetPrecision();cash=heldByVr=true;initial=null;releaseFrames=0;
  bool started=false;
  try{
   started=(bool)AccessTools.Method(detect,"TryTipBox").Invoke(state,null);
   Logger.LogInfo("VR tip transfer started="+started);
  }catch(Exception ex){Logger.LogWarning("VR tips "+ex);}
  finally{if(!started)cash=heldByVr=false;}
  return true;
 }
 bool ironHit;
 Vector3 ironTip;
 int ironMask;
 Mesh ironMesh;
 void AimIronVR(){
  if(ironMask==0){
   var layers=AccessTools.TypeByName("Restory.Constants.ProjectConstants+Layers");
   if(layers==null)return;
   ironMask=(int)AccessTools.Field(layers,"SolderingMask").GetValue(null);
  }
  int i=cursorHand;var ray=rays[i];float range=Range(i);
  if(!Physics.Raycast(ray,out var hit,range,ironMask,QueryTriggerInteraction.Collide)){
   if(!Physics.SphereCast(ray,.006f,out hit,range,ironMask,QueryTriggerInteraction.Collide)||!hit.collider)return;
   var center=hit.collider.bounds.center;
   if(!hit.collider.Raycast(new Ray(ray.origin,center-ray.origin),out hit,range))return;
  }
  ironTip=hit.point;ironHit=true;rays[i]=new Ray(ray.origin,ironTip-ray.origin);
  LightRay(i);if(lines[i]){lines[i].SetPosition(1,ironTip);lines[i].startColor=lines[i].endColor=Color.cyan;}
 }
 void IronModelVR(){
  if(!toolInk)toolInk=new Material(Shader.Find("Sprites/Default"));
  if(!ironMesh){
   var p=new ProfileVR();var z=Vector3.zero;var q=Quaternion.identity;
   p.Add(0x34333a,z,q,1,false,-201,0,-200,4,-173,6,-164,7);
   p.Add(0xdb7628,z,q,1,false,-175,0,-174,10,-167,12,-106,10,-93,13,-87,13,-85,0);
   p.Add(0x383740,z,q,1,false,-135,11,-111,11,-98,13,-94,14,-93,14);
   p.Add(0xbdc5ca,z,q,1,true,-88,9,-78,9,-74,6,-26,5,-24,3);
   for(int j=0;j<4;j++)p.Add(0x464348,z,q,1,false,-69+j*6,6,-67+j*6,6);
   p.Add(0x807776,z,q,1,true,-25,3,-11,3,-2,1,0,0);
   ironMesh=p.Finish();
  }
  toolGhost=new GameObject("VR solder iron");toolGhost.AddComponent<MeshFilter>().sharedMesh=ironMesh;
  toolGhost.AddComponent<MeshRenderer>().sharedMaterial=toolInk;
 }
 readonly RaycastHit[] sprayHits=new RaycastHit[48];
 bool PaintTargetVR(object mode,int i,out RaycastHit hit){
  hit=default;
  var painter=MemberVR(mode,"devicePainter");
  var device=MemberVR(painter,"targetPaintableDevice") as Component;
  var parts=MemberVR(painter,"targetPaintableElements") as System.Collections.IList;
  var ray=rays[i];float near=Mathf.Max(3,Range(i));
  bool found=false;
  if(parts!=null)foreach(object part in parts){
   var elementVR=MemberVR(part,"element");
   var texture=MemberVR(ReadProp(elementVR,"BehaviorSwitcher"),"textureCollider") as Collider;
   if(texture&&texture.enabled&&texture.Raycast(ray,out var direct,near)){
    found=true;near=direct.distance;hit=direct;
   }
  }
  if(found)return true;
  int n=Physics.RaycastNonAlloc(ray,sprayHits,near,~0,QueryTriggerInteraction.Collide);
  for(int j=0;j<n;j++){
   var h=sprayHits[j];if(!h.collider||h.distance>=near)continue;
   var t=h.collider.transform;bool match=false;
   if(parts!=null)foreach(object o in parts){
    var target=MemberVR(o,"raycastTarget") as Transform;
    if(target&&(t==target||t.IsChildOf(target))){match=true;break;}
   }
   if(!match&&device&&t.IsChildOf(device.transform)&&element!=null&&t.GetComponentInParent(element))match=true;
   if(match){found=true;near=h.distance;hit=h;}
  }
  return found;
 }
}
