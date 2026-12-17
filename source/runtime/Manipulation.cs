using System;
using HarmonyLib;
using UnityEngine;
public sealed partial class Calibration {
 int toolHand=1,gripOwner=-1;
 bool swallowTransfer;
 bool AirbrushSelected=>painting!=null&&!paintMenu&&MemberVR(painting,"brushMode")!=null&&ReferenceEquals(MemberVR(painting,"customizationMode"),MemberVR(painting,"brushMode"));
 bool HasHandTool=>cleaning||AirbrushSelected;
 bool ToolGuard=>HasHandTool&&(cursorHand!=1||!hands[1].primary);
 UnityEngine.Object selectedToolVR;
 bool PointsAtHand(Hand source,int index,Hand dest,int other){
  if(!source.pose||!dest.pose)return false;
  var basis=eyeRotation*Quaternion.Inverse(HeadRotation());
  var origin=eye+basis*(source.pos-HeadPosition());
  var ray=new Ray(origin,basis*Adjust(index,source.rot)*Vector3.forward);
  var model=ghosts[other]?.root;
  for(int j=0;j<2;j++){
   if(j==1&&(!model||!model.gameObject.activeInHierarchy))break;
   Vector3 p=j==0?eye+basis*(dest.pos-HeadPosition()):model.position;
   float d=Vector3.Dot(p-origin,ray.direction);
   if(d>.065f&&d<1.25f&&(p-ray.GetPoint(d)).sqrMagnitude<.0081f)return true;
  }
  return false;
 }
 void HandOff(Hand l,ref Hand r,bool toggle){
  if(!r.primary){swallowTransfer=false;return;}
  if(swallowTransfer){r.primary=false;return;}
  if(prevA||toggle||l.click||r.click||BillOpen||!UseHands||mouseOnly||open||paused||mainScreen||paintMenu||dialogue||inventoryOpen||pcOpen||dayPage||returning||Time.frameCount-renderFrame>3)return;
  bool tool=HasHandTool;if(tool)return;
  if(!tool&&(!heldByVr||cash||trayGrip>=0||painting!=null||!(initial is Component item)||!item||
     (bench&&(!ownedPart||dragContext==null||!Flag(item,"IsDragging")))))return;
  int from=tool?toolHand:cursorHand,to=1-from;
  var receiver=to==0?l:r;var sender=from==0?l:r;
  if(!PointsAtHand(receiver,to,sender,from))return;
  swallowTransfer=true;r.primary=false;pressFrame=-100;armed=false;
  if(tool){
   if(usingTool||stroke!=null||sender.pressed||receiver.pressed)return;
   toolHand=to;ironHit=false;paintHand=-1;
  }else{
   // Preserve the native hold. Never drop and pick up a second copy.
   if(bench?!receiver.pressed:!receiver.grip)return;
   releaseFrames=0;fine=partFine=false;
   
  }
  cursorHand=to;gripOwner=-1;mouseUntil=0;
  Logger.LogInfo("VR handoff "+(tool?"tool":"object")+" to "+to);
 }
 // Frame-rate independent low pass. Fast intentional motions get lower latency.
 static float MotionWeight(float speed){
  return 1f-Mathf.Exp(-Mathf.Lerp(18f,60f,Mathf.Clamp01(speed))*Mathf.Min(.05f,Time.unscaledDeltaTime));
 }
 Quaternion gripPose;
 Vector3 gripPosition;
}

