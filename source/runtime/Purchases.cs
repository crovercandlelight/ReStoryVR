using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
public sealed partial class Calibration {
 const string paintRoot="Restory.Gameplay.Equipment.DevicePaintingTools.";
 Type tooltipClass,boxInterface;
 bool BoxHasItem(Component item){
  var box=item&&boxInterface!=null?item.GetComponent(boxInterface):null;
  return box&&ReadProp(box,"IsEmpty") is bool emptyBox&&!emptyBox;
 }
 bool PurchasedItem(Component item){
  return item&&(item.GetComponent("PersonalTool")||item.GetComponent("FurnitureObject")||
   item.GetComponent("ElementsContainer")||item.GetComponent("PaintingPalettesContainer")||
   item.GetComponent("StickerPacksContainer")||item.GetComponent("StickersCollectionContainer"));
 }
 void PreferPack(RaycastHit[] hits,ref int count){
  if(!paintKit||bench||inDrag||heldByVr||count<2||interaction==null)return;
  int nearest=-1;float best=float.MaxValue;
  for(int j=0;j<count;j++){
   var h=hits[j];if(!h.transform||h.distance>=best)continue;
   var trigger=h.transform.GetComponent(interaction);
   var item=trigger?ReadProp(trigger,"InteractiveObject") as Component:null;
   if(!item||!Flag(item,"IsInteractable")||!PurchasedItem(item))continue;
   nearest=j;best=h.distance;
  }
  if(nearest<0)return;
  int k=0;
  for(int j=0;j<count;j++){
   var h=hits[j];
   if(j!=nearest&&h.transform&&h.distance+.12f>=best&&
     (h.transform.IsChildOf(paintKit.transform)||(paintModel&&h.transform.IsChildOf(paintModel.transform))))continue;
   hits[k++]=h;
  }
  count=k;
 }
 object matchedDetector;
 bool refill,kitSnap;
 Component typingApp;
 readonly bool[] previousGripUI=new bool[2];
 bool typingFailed;
 void InstallPurchases(){
  boxInterface=AccessTools.TypeByName("Restory.Gameplay.InteractiveObjects.IInteractiveObjectContainer");
  tooltipClass=AccessTools.TypeByName("Restory.UI.Views.Tooltips.TooltipView");
  Hook("Restory.UserInterface.GUI_ScreenObjectModelFollower","UpdatePosition","KeepTagVisible");
  Hook(paintRoot+"PaintingToolWorkplaceItemDetector","get_IsDetected","PaintDeliveryDetected");
  const string app="Restory.UI.Presenters.PC.Apps.Hacking.GUI_DeviceHackingApp";
  Hook(app,"LaunchProcess","TypingOpened");
  Hook(app,"StopProcess","TypingClosed",true);
 }
 static void TypingOpened(object __instance){if(self){self.typingApp=__instance as Component;self.typingFailed=false;}}
 static void TypingClosed(object __instance){if(self&&ReferenceEquals(self.typingApp,__instance))self.typingApp=null;}
 bool TypeAtPc(int hand,Hand h,bool edge,bool enabled){
  bool squeeze=h.grip&&!previousGripUI[hand];previousGripUI[hand]=h.grip;
  if(!enabled||!pcOpen||paused||open||!visible[hand]||!typingApp||typingFailed||!typingApp.gameObject.activeInHierarchy||(!edge&&!squeeze))return false;
  try{
   if(MemberVR(typingApp,"state")?.ToString()!="Hacking"||Flag(MemberVR(typingApp,"settings"),"AutoHacking"))return false;
   var screen=MemberVR(MemberVR(pcScreen,"view"),"canvasGroup") as Component;
   if(!screen||!RectTransformUtility.RectangleContainsScreenPoint(screen.transform as RectTransform,pixels[hand],null))return false;
   // Same single input handler as a keyboard press. No OS input, timer changes or automated repeats.
   InvokeButton(AccessTools.Method(typingApp.GetType(),"ResolveHackingInput"),typingApp);
   Logger.LogInfo("VR PC typing hand "+hand);
   return true;
  }catch(Exception ex){typingFailed=true;Logger.LogWarning("VR typing "+ex);return false;}
 }
 static void PaintDeliveryDetected(object __instance,ref bool __result){
  var s=self;
  if(s&&s.vrDrop&&s.refill&&ReferenceEquals(__instance,s.matchedDetector)){
   __result=s.kitSnap;
   s.Logger.LogInfo("VR refill detected="+__result);
  }
 }
 void CheckPack(object resolver,Component item){
  var service=MemberVR(resolver,"dragToObjectConsumersHandler");
  matchedDetector=MemberVR(service,"paintingToolWorkplaceItemDetector");
  refill=matchedDetector!=null&&(item.GetComponent("PaintingPalettesContainer")||item.GetComponent("StickerPacksContainer")||item.GetComponent("StickersCollectionContainer"));
  if(!refill)return;
  paintKit=MemberVR(service,"deviceCustomizationToolWorkplaceItem") as Component;
  Logger.LogInfo("VR refill pickup "+item.name);
 }
 bool KitPoint(int i,out Vector3 point){
  point=default;ScanWorkshop();
  if(!paintKit||!paintKit.gameObject.activeInHierarchy)return false;
  if(ModelHit(i,out float distance)){point=rays[i].GetPoint(distance);return true;}
  var c=MemberVR(paintKit,"detectionCollider") as Collider;
  if(!c||!c.enabled||!c.gameObject.activeInHierarchy)return false;
  var box=c.bounds;box.Expand(.045f);
  if(!box.IntersectRay(rays[i],out distance)||distance<=0||distance>Range(i))return false;
  point=rays[i].GetPoint(distance);return true;
 }
 Component LooseByTool(int i,float distance){
  if(!bench||cleaning||ownedPart||painting!=null)return null;
  if(element==null)element=AccessTools.TypeByName("Restory.Gameplay.Elements.ElementBase");
  if(element==null)return null;
  int n=Physics.RaycastNonAlloc(rays[i],probe,Mathf.Min(Range(i),distance+.10f),~0,QueryTriggerInteraction.Collide);
  Component pick=null;float nearest=float.MaxValue;
  for(int j=0;j<n;j++){
   var h=probe[j];if(!h.collider||h.distance>=nearest)continue;
   var part=h.collider.GetComponentInParent(element) as Component;
   if(!part||Flag(part,"InSocket")||Flag(part,"IsBlocked"))continue;
   pick=part;nearest=h.distance;
  }
  return pick;
 }
 readonly Vector3[] tagCorners=new Vector3[4];
 static void KeepTagVisible(object __instance){
  var s=self;var f=__instance as Component;
  if(!s||!s.ready||!s.UseHands||s.mouseOnly||s.pcOpen||s.mainScreen||s.paused||!f||s.tooltipClass==null)return;
  var tag=f.GetComponentInParent(s.tooltipClass) as Component;
  var rect=tag?tag.transform as RectTransform:null;
  if(!rect||!rect.gameObject.activeInHierarchy)return;
  var canvas=rect.GetComponentInParent<Canvas>();
  if(!canvas||canvas.rootCanvas.renderMode==RenderMode.WorldSpace)return;
  var root=canvas.rootCanvas.transform as RectTransform;
  if(!root)return;
  var corners=s.tagCorners;rect.GetWorldCorners(corners);
  var lo=new Vector2(float.MaxValue,float.MaxValue);var hi=-lo;
  for(int j=0;j<4;j++){
   Vector2 p=root.InverseTransformPoint(corners[j]);lo=Vector2.Min(lo,p);hi=Vector2.Max(hi,p);
  }
  var area=root.rect;
  float dx=Mathf.Max(0,area.xMin+16-lo.x)+Mathf.Min(0,area.xMax-16-hi.x);
  float dy=Mathf.Max(0,area.yMin+12-lo.y)+Mathf.Min(0,area.yMax-12-hi.y);
  if(dx!=0||dy!=0)rect.position+=root.TransformVector(new Vector3(dx,dy,0));
 }
}

