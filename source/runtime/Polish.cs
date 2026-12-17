using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
public sealed partial class Calibration {
 Type outlineKind;
 Component reportMark;
 CanvasGroup duplicate;
 float duplicateAlpha;
 bool outlineFault;
 readonly Component[] lit=new Component[2],candidate=new Component[2],receiverCache=new Component[2],outlineCache=new Component[2];
 readonly bool[] previousLit=new bool[2];
 void InstallPolish(){
  outlineKind=AccessTools.TypeByName("Restory.Gameplay.Common.OutlinableAdapter");
  Hook("Restory.UI.Presenters.DayEndWindow.GUI_DayEndStampResult","SetUp","InkMade");
  Hook("Restory.UI.Views.DayEndWindow.GUI_DayEndWindowStamp","ResolveStampingModeConcludeTriggerClicked","InkPlaced");
 }
 static void InkMade(object __instance){if(self)self.reportMark=__instance as Component;}
 static void InkPlaced(){
  var s=self;if(!s||!s.reportMark)return;
  var mark=s.reportMark;s.reportMark=null;
  if(!s.UseHands||s.mouseOnly||s.pointer==null||s.downHand<0||!s.visible[s.downHand])return;
  try{
   var parent=mark.transform.parent as RectTransform;if(!parent)return;
   var ray=s.pointer.pointerCurrentRaycast;
   var cam=ray.module?ray.module.eventCamera:null;
   if(RectTransformUtility.ScreenPointToWorldPointInRectangle(parent,s.pointer.position,cam,out var pos)){
    mark.transform.position=pos;
    mark.transform.SetAsLastSibling();
    var im=Field(mark,"image") as RawImage;
    if(im){im.raycastTarget=false;im.enabled=true;}
    s.Logger.LogInfo("VR report ink "+s.pointer.position);
   }
  }catch(Exception ex){s.Logger.LogWarning("VR stamp placement "+ex.Message);}
 }
 void RestoreDuplicate(){
  if(duplicate&&duplicate.alpha==0)duplicate.alpha=duplicateAlpha;
  duplicate=null;
 }
 void HideDuplicate(Component page){
  Component other=page==workView?(bookView?Field(bookView,"view") as Component:null):workView;
  var group=other?Field(other,"canvasGroup") as CanvasGroup:null;
  if(group&&(sheet.IsChildOf(group.transform)||group.transform.IsChildOf(sheet)))group=null;
  if(group!=duplicate){RestoreDuplicate();duplicate=group;if(group)duplicateAlpha=group.alpha;}
  if(duplicate){if(duplicate.alpha>0)duplicateAlpha=duplicate.alpha;duplicate.alpha=0;}
 }
 void AimStation(int i,Component obj,float distance){
  LightRay(i);
  if(lines[i]){
   lines[i].SetPosition(1,rays[i].GetPoint(distance));
   lines[i].startColor=lines[i].endColor=Color.white;
  }
  if(outlineKind==null)return;
  if(receiverCache[i]!=obj||!outlineCache[i]){
   Component adapter=null;
   if(clickType.IsInstanceOfType(obj))adapter=Field(obj,"outlinableAdapter") as Component;
   if(!adapter&&radioClass!=null&&radioClass.IsInstanceOfType(obj)){
    var interactive=Field(obj,"interactiveObject") as Component;
    if(interactive)adapter=interactive.GetComponentInChildren(outlineKind,true);
   }
   if(!adapter)adapter=obj.GetComponentInParent(outlineKind);
   if(!adapter)adapter=obj.GetComponentInChildren(outlineKind,true);

   receiverCache[i]=obj;outlineCache[i]=adapter;
  }
  candidate[i]=outlineCache[i];
 }
 void ResetLight(int i){
  var a=lit[i];lit[i]=null;
  if(a)AccessTools.Property(outlineKind,"IsActive").SetValue(a,previousLit[i],null);
 }
 void StationFeedback(bool blocked){
  if(outlineFault)return;
  try{
   candidate[0]=candidate[1]=null;
   if(!blocked&&!heldByVr&&UseHands&&!mouseOnly&&!BillOpen&&!returning&&Time.frameCount-renderFrame<=3){
    for(int i=0;i<2;i++){
     if(!hands[i].pose||VisiblePageHit(i,out var pagePt)||dock&&dock.gameObject.activeInHierarchy&&HitPanel(dock,i,out var toolPt))continue;
     if(!PreviewWorkshop(i)&&bench)StationClick(true,i,true);
    }
   }
   if(candidate[0]==candidate[1])candidate[1]=null;
   for(int i=0;i<2;i++)if(lit[i]!=candidate[i])ResetLight(i);
   for(int i=0;i<2;i++)if(candidate[i]){
    if(!lit[i]){lit[i]=candidate[i];previousLit[i]=Flag(lit[i],"IsActive");}
    if(!Flag(lit[i],"IsActive"))AccessTools.Property(outlineKind,"IsActive").SetValue(lit[i],true,null);
   }
  }catch(Exception ex){outlineFault=true;Logger.LogWarning("VR repair feedback "+ex);}
 }
 void ClearPolish(){
  RestoreDuplicate();
  if(outlineKind!=null){ResetLight(0);ResetLight(1);}
 }
}

