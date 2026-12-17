using System;
using BepInEx.Configuration;
using UnityEngine;
public sealed partial class Calibration {
 const string ViewType="Restory.Gameplay.GameView.GameViewController";
 ConfigEntry<float> closer,downTilt,extraReach,deliveryReach;
 Vector3 seat,trackingAtEntry,advance;
 Quaternion shopBasis;
 float startedMove,fromWeight,goalWeight;
 bool bench,returning;
 void InstallBench(){
  deliveryReach=Config.Bind<float>("Repair","Additional approach cm",15f,"Extra approach for repair only. Combined limit 70 cm, minimum forward gap 30 cm.");
  extraReach=Config.Bind<float>("Repair","Extra reach cm",10f,"Added to Close view cm. Total capped at 70 cm.");
  closer=Config.Bind<float>("Repair","Close view cm",35f,"Forward movement for repairs, 0 to 50 cm.");
  downTilt=Config.Bind<float>("Repair","Close tilt degrees",12f,"Extra downward angle in repair view, 0 to 20 degrees.");
  Hook("Restory.Gameplay.Devices.DeviceContainer","Activate","DeviceFocus",true);
  Hook("Restory.Gameplay.Devices.DeviceContainer","QuitDisassemblyMode","RestorePivot");
  const string zoom="Restory.Gameplay.Devices.DeviceZoomController";
  Hook(zoom,"LateUpdate","AllowZoom",true);
  Hook(zoom,"SwitchToDeviceZoom","AllowZoom",true);
  Hook(zoom,"SwitchToElementZoom","AllowZoom",true);
  Hook(ViewType,"ApplyDisassembleViewPreset","GoClose",true);
  Hook(ViewType,"ApplyDefaultViewPreset","GoBack",true);
  Hook(ViewType,"OnTransferComplete","ViewDone");
  Hook("Restory.Infrastructure.StateMachine.MainMenuState","Enter","ResetBench");
 }
 static bool AllowZoom(Transform ___zoomSubject){
  var s=self;
  return !s||!s.ready||!s.bench||!s.pivot||!___zoomSubject||
    (___zoomSubject!=s.pivot&&!s.pivot.IsChildOf(___zoomSubject)&&!___zoomSubject.IsChildOf(s.pivot));
 }
 static void ResetBench(){
  var s=self;if(!s)return;
  s.ClearOverhead();StopTools();s.UnbindPivot();s.bench=s.returning=false;s.renderFrame=-100;s.EndPart();
 }
 float Weight()=>Mathf.SmoothStep(fromWeight,goalWeight,(Time.unscaledTime-startedMove)/.42f);
 Transform pendingPoint;
 Vector3 devicePoint;
 int deviceFrame=-100;
 static void DeviceFocus(object __instance){
  if(!self)return;
  var point=Field(__instance,"deviceDisassemblePoint") as Transform;
  if(point){self.pendingPoint=point;self.devicePoint=point.position;self.deviceFrame=Time.frameCount;}
 }
 static void GoClose(){
  var s=self;
  if(!s||s.bench||!s.ready||!s.shopReady||s.mainScreen||Time.frameCount-s.renderFrame>4)return;
  if(!s.returning){
   s.seat=s.eye;s.trackingAtEntry=HeadPosition();
   s.shopBasis=s.eyeRotation*Quaternion.Inverse(HeadRotation());
   var towards=Vector3.ProjectOnPlane(s.shopBasis*Vector3.forward,Vector3.up).normalized;
   float step=Mathf.Clamp(s.closer.Value+s.extraReach.Value+s.deliveryReach.Value,0,70)*.01f;
   if(s.deviceFrame==Time.frameCount||s.surface){
    var focus=s.deviceFrame==Time.frameCount?s.devicePoint:s.surface.position;
    float gap=Vector3.Dot(focus-s.seat+s.shopOffset,towards);
    s.Logger.LogInfo("Repair target "+focus+" forward gap "+gap);
    if(gap>.05f)step=Mathf.Min(step,Mathf.Max(0,gap-.30f));
   }
   s.advance=towards*step-s.shopOffset;
  }
  if(s.deviceFrame==Time.frameCount)s.BindPivot(s.pendingPoint);
  s.fromWeight=s.returning?s.Weight():0;s.goalWeight=1;
  s.startedMove=Time.unscaledTime;s.returning=false;s.bench=true;s.pageRetired=false;
  s.pressFrame=-100;s.armed=false;
  s.Logger.LogInfo("Repair view from "+s.seat+" step "+s.advance+" basis "+s.shopBasis.eulerAngles);
 }
 static void GoBack(){
  var s=self;if(!s||!s.bench)return;
  if(s.pivot)s.pivot.position=s.hoverCenter;
  StopTools();s.EndPart();s.fromWeight=s.Weight();s.goalWeight=0;s.startedMove=Time.unscaledTime;
  s.ClearOverhead();s.pageRetired=true;if(s.sheetCanvas)s.sheetCanvas.GetComponent<Canvas>().enabled=false;
  s.bench=false;s.returnFinished=false;s.returning=true;s.pressFrame=-100;s.armed=false;
 }
 static void ViewDone(object __instance){
  if(self&&self.returning&&!Flag(__instance,"IsCurrentViewPresetDisassemblePreset"))
   self.returnFinished=true;
 }
 bool returnFinished;
 bool RenderBench(Transform t){
  if((!bench&&!returning)||t.name.IndexOf("GameCamera",StringComparison.OrdinalIgnoreCase)<0)return false;
  float elapsed=Time.unscaledTime-startedMove;
  if(returning&&((returnFinished&&elapsed>=.42f)||elapsed>2f)){
   UnbindPivot();returning=false;returnFinished=false;Logger.LogInfo("Shop view restored");return false;
  }
  var w=Weight();
  var basis=shopBasis*Quaternion.Euler(Mathf.Clamp(downTilt.Value,0,20)*w,0,0);
  active[t]=new Pose{position=t.position,rotation=t.rotation};
  t.SetPositionAndRotation(seat+advance*w+basis*(HeadPosition()-trackingAtEntry),basis*HeadRotation());
  if(bench)RenderOverhead(t);
  Frame(t);CaptureUi(t);return true;
 }
}

















public sealed partial class Calibration {
 bool above,targetAbove;
 float switchAt=-1;
 int benchSolo;
 Vector3 aboveTracking;
 Quaternion aboveHead;
 UnityEngine.UI.Image veil;
 void ClearOverhead(){
  switchAt=-1;above=targetAbove=false;benchSolo=0;
  if(veil)veil.transform.parent.gameObject.SetActive(false);
 }
 void ChangeView(bool next){
  if(next==targetAbove)return;
  targetAbove=next;switchAt=Time.unscaledTime;
  armed=false;pressFrame=-100;gripOwner=-1;
 }
 void BenchClicks(Hand l,Hand r,bool blocked){
  if(!bench||mouseOnly||!UseHands){ClearOverhead();return;}
  if(cleaning||pcOpen||paintMenu||stickerDrag!=null)ChangeView(false);
  int mask=(l.click?1:0)|(r.click?2:0);
  if(blocked||mask==3||BillOpen||heldByVr||ownedPart||cleaning||l.grip||r.grip||stickerDrag!=null||Weight()<.99f||switchAt>=0){
   benchSolo=mask==0?0:-1;return;
  }
  if(mask!=0){if(benchSolo==0)benchSolo=mask;else if(benchSolo!=mask)benchSolo=-1;return;}
  if(benchSolo==2&&boundary)ChangeView(!above);
  if(benchSolo==1&&pivot){pivot.position=hoverCenter;pivot.localRotation=storedRotation;gripOwner=-1;}
  benchSolo=0;
 }
 void RenderOverhead(Transform t){
  float age=Time.unscaledTime-switchAt;
  if(switchAt>=0&&age>=.16f&&above!=targetAbove){
   above=targetAbove;aboveTracking=HeadPosition();aboveHead=HeadRotation();
   gripOwner=-1;
  }
  if(above&&boundary){
   var center=boundary.transform.TransformPoint(boundary.center);center.y=desk.y;
   var basis=deskFacing*Quaternion.Euler(78,0,0)*Quaternion.Inverse(aboveHead);
   t.SetPositionAndRotation(center+Vector3.up*Mathf.Clamp(halfWidth*1.47f,1.04f,1.55f)+deskFacing*Vector3.back*.14f+basis*(HeadPosition()-aboveTracking),basis*HeadRotation());
  }
  if(switchAt<0)return;
  if(!veil){
   var root=WorldPanel("View fade",new Vector2(4,4),1);
   veil=Tile(root,0,4);
  }
  var panel=veil.transform.parent;
  panel.gameObject.SetActive(age<.36f);
  if(age>=.36f){switchAt=-1;return;}
  panel.SetPositionAndRotation(t.position+t.forward*.145f,t.rotation);
  veil.color=new Color(0,0,0,Mathf.Clamp01(Mathf.Min(age,.36f-age)/.14f));
 }
}
