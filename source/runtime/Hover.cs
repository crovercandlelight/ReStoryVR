using System;
using UnityEngine;
public sealed partial class Calibration {
 Transform pivot;
 bool palmGrip;
 Vector3 palmAnchor;
 Vector3 storedPosition,hoverCenter;
 Quaternion storedRotation;

 Transform rotatingPart;
 Quaternion looseRotation;
 bool looseOverride;
 static void RotateLoose(Transform ___elementTransform,ref Quaternion ___elementCurrentRotation,ref Quaternion ___elementTargetRotation){
  var s=self;
  if(!InScope()||!s.looseOverride||!___elementTransform||s.rotatingPart!=___elementTransform)return;
  ___elementTransform.rotation=___elementCurrentRotation=___elementTargetRotation=s.looseRotation;
 }
 void BindPivot(Transform point){
  if(!point||point==pivot)return;
  UnbindPivot();LocateDesk();
  pivot=point;storedPosition=point.localPosition;storedRotation=point.localRotation;
  var origin=point.position;
  // Retain the original horizontal alignment with the device, above the front of the mat.
  hoverCenter=new Vector3(origin.x,desk.y+.13f,origin.z)+deskFacing*Vector3.forward*.14f;
  point.position=hoverCenter;
  Logger.LogInfo("VR device pivot "+origin+" -> "+point.position);
 }
 void UnbindPivot(){
  gripOwner=-1;looseOverride=false;rotatingPart=null;
  if(pivot)pivot.SetLocalPositionAndRotation(storedPosition,storedRotation);
  pivot=null;
 }
 static void RestorePivot(object __instance){
  if(self&&ReferenceEquals(Field(__instance,"deviceDisassemblePoint"),self.pivot))self.UnbindPivot();
 }
 void Hover(bool blocked){
  if(!pivot||!bench||blocked||!UseHands||mouseOnly||Time.frameCount-renderFrame>3||Weight()<.99f){
   gripOwner=-1;return;
  }
  var l=hands[0];var r=hands[1];
  var basis=eyeRotation*Quaternion.Inverse(HeadRotation());
  Vector3 shift=Vector3.zero;
  Transform loose=ownedPart&&initial is Component e&&e&&Flag(e,"IsDragging")?e.transform:null;
  if(rotatingPart!=loose){gripOwner=-1;looseOverride=false;rotatingPart=loose;}
  // First grip owns the gesture until release. Rebase without a jump on owner changes.
  int next=gripOwner;
  if(next<0||!hands[next].pose||!hands[next].grip)
   next=l.pose&&l.grip?0:r.pose&&r.grip?1:-1;
  if(next>=0){
   var h=hands[next];var raw=basis*h.rot;
   float a=Quaternion.Angle(gripPose,raw);
   float travel=Vector3.Distance(h.pos,gripPosition);
   if(next!=gripOwner||a>65f||travel>.20f){
    gripPose=raw;gripPosition=h.pos;
    var palm=eye+basis*(h.pos-HeadPosition())-basis*Adjust(next,h.rot)*Vector3.up*.029f;
    palmGrip=!loose&&Vector3.Distance(pivot.position,palm)<.22f;
    palmAnchor=Quaternion.Inverse(raw)*(pivot.position-palm);
   }else{
    var pos=Vector3.Lerp(gripPosition,h.pos,MotionWeight(travel/.035f));
    if(!loose)shift=basis*(pos-gripPosition);
    gripPosition=pos;
    var pose=Quaternion.Slerp(gripPose,raw,MotionWeight(a/12f));
    var delta=pose*Quaternion.Inverse(gripPose);
    gripPose=pose;
    if(loose){
     if(!looseOverride){looseRotation=loose.rotation;looseOverride=true;}
     looseRotation=delta*looseRotation;
    }else{
     pivot.rotation=delta*pivot.rotation;
     if(palmGrip){
      var palm=eye+basis*(pos-HeadPosition())-pose*Quaternion.Inverse(raw)*basis*Adjust(next,h.rot)*Vector3.up*.029f;
      shift=palm+pose*palmAnchor-pivot.position;
     }
    }
   }
  }
  gripOwner=next;
  if(!(next>=0&&palmGrip)&&!paintMenu&&stickerDrag==null&&!readingList&&l.pose&&!l.click&&!r.click){
   float x=Mathf.Abs(l.stick.x)>.32f?l.stick.x:0;
   float z=Mathf.Abs(l.stick.y)>.32f?l.stick.y:0;
   shift+=deskFacing*Vector3.ClampMagnitude(new Vector3(x,0,z),1)*(.30f*Mathf.Min(Time.unscaledDeltaTime,.05f));
  }
  if(shift.sqrMagnitude>0){
   var local=Quaternion.Inverse(deskFacing)*(pivot.position+shift-hoverCenter);
   local.y=Mathf.Max(local.y,-.065f);
   if(next<0||loose){
    var prior=Quaternion.Inverse(deskFacing)*(pivot.position-hoverCenter);
    local.x=Mathf.Clamp(local.x,Mathf.Min(prior.x,-.48f),Mathf.Max(prior.x,.48f));
    local.z=Mathf.Clamp(local.z,Mathf.Min(prior.z,-.29f),Mathf.Max(prior.z,.46f));
   }
   pivot.position=hoverCenter+deskFacing*local;
  }
  if(next<0&&!paintMenu&&stickerDrag==null&&!ownedPart&&!waitForCenter&&r.pose&&!r.click&&!l.click&&r.stick.magnitude>.32f){
   var axis=Vector2.ClampMagnitude(r.stick,1);
   var speed=45f*Mathf.Min(Time.unscaledDeltaTime,.05f);
   var turn=Quaternion.AngleAxis(axis.x*speed,Vector3.up)*Quaternion.AngleAxis(-axis.y*speed,deskFacing*Vector3.right);
   pivot.rotation=turn*pivot.rotation;
  }
 }
}







