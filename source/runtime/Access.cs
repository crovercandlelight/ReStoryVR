using System;
using UnityEngine;
using UnityEngine.UI;
using HarmonyLib;
public sealed partial class Calibration {
 Behaviour summaryPage;
 bool dayPage=>summaryPage&&summaryPage.isActiveAndEnabled;
 static void SummaryOn(object __instance){if(self)self.summaryPage=__instance as Behaviour;}
 static void SummaryOff(){if(self)self.summaryPage=null;}
 Type pcItemType,mouseItemType;
 int pcRequest=-100;
 static bool BenchPc(object __instance){
  var s=self;
  if(!s||!s.bench||Time.frameCount-s.pcRequest>6)return true;
  s.pcRequest=-100;
  if(!Flag(__instance,"IsBlocked"))return true;
  if(s.heldByVr||s.paused||s.open||s.inventoryOpen||s.dialogue||s.pcOpen||s.returning)return false;
  var pc=Field(__instance,"pcInteractiveWorkplaceItem");
  if(Flag(pc,"IsOn")&&Flag(pc,"IsInternetOn")){
   s.Logger.LogInfo("VR repair PC open");
   AccessTools.Method(__instance.GetType(),"ShowWindow").Invoke(__instance,null);
  }
  return false;
 }
 void InstallAccess(){
  Hook("Restory.Gameplay.OverlayActivators.PcActivator","ResolvePcTriggerClick","BenchPc",true);
  const string pageType="Restory.UI.Views.DayEndWindow.GUI_DayEndWindowView";
  Hook(pageType,"Show","SummaryOn");Hook(pageType,"Hide","SummaryOff");
  pcItemType=AccessTools.TypeByName("Restory.Gameplay.Equipment.PersonalComputers.PcInteractiveWorkplaceItem");
  mouseItemType=AccessTools.TypeByName("Restory.Gameplay.Equipment.PcMouseInteractiveWorkplaceItem");
  radioClass=AccessTools.TypeByName("Restory.Gameplay.InteractiveObjects.RadioFunctionalObject");
 }
 bool StationClick(bool repair,int hand,bool preview=false){
  if(clickType==null)return false;
  var ray=rays[hand];
  var count=Physics.RaycastNonAlloc(ray,probe,Range(hand),~0,QueryTriggerInteraction.Collide);
  float best=Range(hand);
  Component receiver=null;string action=null;bool pcRequested=false;
  for(int j=0;j<count;j++){
   var h=probe[j];if(!h.collider||h.distance>best)continue;
   var col=h.collider;
   var trigger=col.GetComponentInParent(clickType) as Behaviour;
   if(trigger&&trigger.isActiveAndEnabled){
    var events=Field(trigger,"OnClick") as Delegate;
    if(events!=null)foreach(var listener in events.GetInvocationList()){
     string type=listener.Target?.GetType().Name;
     if(repair?(type=="TableLamp"||type=="PcInteractiveWorkplaceItem"||type=="PcMouseInteractiveWorkplaceItem"):
        (type=="DayEnderFromPlayerInteraction"&&listener.Method.Name=="ResolveBicycleClicked")){
      best=h.distance;receiver=trigger;action="OnPointerClick";pcRequested=type.StartsWith("Pc");break;
     }
    }
    if(receiver==trigger)continue;
   }
   if(!repair)continue;
   var radio=radioClass==null?null:col.GetComponentInParent(radioClass) as Behaviour;
   if(radio&&radio.isActiveAndEnabled){best=h.distance;receiver=radio;pcRequested=false;action="ToggleRadio";continue;}
   var lamp=lampType==null?null:col.GetComponentInParent(lampType) as Behaviour;
   if(lamp&&lamp.isActiveAndEnabled){best=h.distance;receiver=lamp;pcRequested=false;action="ResolveOnOffClick";continue;}
   var pc=pcItemType==null?null:col.GetComponentInParent(pcItemType) as Behaviour;
   if(pc&&pc.isActiveAndEnabled){best=h.distance;receiver=pc;pcRequested=true;action="ResolvePcClick";continue;}
   var mouse=mouseItemType==null?null:col.GetComponentInParent(mouseItemType) as Behaviour;
   if(mouse&&mouse.isActiveAndEnabled){best=h.distance;receiver=mouse;pcRequested=true;action="ResolveTriggerClick";}
  }
  if(!receiver)return false;
  for(int j=0;j<count;j++){
   var h=probe[j];if(!h.collider||h.distance+.015f>=best)continue;
   if(element!=null&&h.collider.GetComponentInParent(element))return false;
   if(!h.collider.isTrigger&&h.collider.transform.root!=receiver.transform.root)return false;
  }
  if(preview){AimStation(hand,receiver,best);return true;}
  var call=AccessTools.Method(receiver.GetType(),action);
  if(call==null||call.GetParameters().Length!=0)return false;
  Logger.LogInfo("VR "+(repair?"bench ":"bicycle ")+receiver.name+" "+action);
  if(pcRequested)pcRequest=Time.frameCount;
  call.Invoke(receiver,null);
  return true;
 }
 bool VisiblePageHit(int i,out Vector3 hit){
  hit=default;
  if(!sheet||!sheetCanvas||!sheetCanvas.GetComponent<Canvas>().enabled||!hands[i].pose)return false;
  var plane=new Plane(sheet.forward,sheet.position);
  if(!plane.Raycast(rays[i],out float depth)||depth<=0||depth>Mathf.Max(3f,Range(i)))return false;
  hit=rays[i].GetPoint(depth);
  if(listRects!=null)foreach(var sc in listRects)if(sc&&sc.isActiveAndEnabled&&sc.viewport&&sc.viewport.rect.Contains(sc.viewport.InverseTransformPoint(hit)))return true;
  var local=Quaternion.Inverse(sheetCanvas.rotation)*(hit-sheet.TransformPoint(sheet.rect.center));
  return Mathf.Abs(local.x)<=.39f&&Mathf.Abs(local.y)<=.47f;
 }
 void RouteAccess(bool blocked){
  try{
   
   Hover(blocked&&!(paintMenu&&!dialogue&&!pcOpen&&!paused&&!mainScreen&&!open&&!inventoryOpen&&!dayPage&&!BillOpen&&!hands[0].click&&!hands[1].click));
   UpdateReading(blocked);StationFeedback(blocked);
   if(blocked||heldByVr||BillOpen||mouseOnly||!UseHands||gripAction||
      pressFrame!=Time.frameCount||!hands[cursorHand].pressed||returning||toolClick==Time.frameCount)return;
   if(ToolGuard)return;

   if(VisiblePageHit(cursorHand,out var pageHit)&&!Physics.Raycast(rays[cursorHand],Vector3.Distance(pageHit,rays[cursorHand].origin))){
    pressFrame=-100;return;
   }
   if(bench&&dock&&dock.gameObject.activeInHierarchy&&HitPanel(dock,cursorHand,out var pt))return;
   if(cleaning&&ClickSpareBox()){consumed=Time.frameCount;pressFrame=-100;return;}
   if(StationClick(bench,cursorHand)){consumed=Time.frameCount;pressFrame=-100;}
  }catch(Exception ex){pressFrame=-100;Logger.LogWarning("VR interaction "+ex);}
 }
}


