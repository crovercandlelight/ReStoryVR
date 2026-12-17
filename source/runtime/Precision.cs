using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.XR;

public sealed partial class Calibration {
 Vector3 desk;
 Quaternion deskFacing;
 bool deskKnown;
 Transform surface;
 GameObject clickable;
 Type clickType,lampType;
 bool vrDrop,snapped,placementError,checkedTarget;

 Component compatible,personal;
 object equipment;
 Collider[] receivers;
 LineRenderer ring;
 void InstallPrecision(){
  InstallPurchases();
  clickType=AccessTools.TypeByName("Restory.Gameplay.Equipment.ClickableTrigger");
  lampType=AccessTools.TypeByName("Restory.Gameplay.Equipment.TableLamps.TableLamp");
  Hook("Restory.Gameplay.Workplace.WorkSurface","Initialize","SurfaceReady");

  Hook(Work+"DetectionWorkState","HandleClickableHit","RememberClick");
  Hook("Restory.Gameplay.Equipment.EquipmentService","IsCompatibleEquipmentDetected","CheckReceiver",true);
 }
 static void SurfaceReady(object __instance){
  if(!self)return;
  self.ClearMatLabels();
  self.matMouse=Field(__instance,"disassembleControlsAdviceSign") as GameObject;
  self.matHint=Field(__instance,"disassembleHintAdviceSign") as GameObject;
  self.surface=Field(__instance,"defaultPlacementPoint") as Transform;
  self.boundary=Field(__instance,"surfaceBoundary") as BoxCollider;self.deskKnown=false;
 }
 void LocateDesk(){
  if(deskKnown)return;
  deskFacing=Quaternion.Euler(0,(eyeRotation*Quaternion.Inverse(HeadRotation())).eulerAngles.y,0);
  desk=surface?surface.position:new Vector3(.05f,1.50f,-.24f);
  FindCorner();deskKnown=true;
  Logger.LogInfo("Fixed desk "+desk+(surface?" work surface":" measured fallback"));
 }
 static void RememberClick(GameObject __0){if(InScope())self.clickable=__0;}
 bool LampClick(){
  if(!clickable||clickType==null||lampType==null)return false;
  var trigger=clickable.GetComponentInParent(clickType) as Behaviour;
  if(!trigger||!trigger.isActiveAndEnabled)return false;
  var handlers=Field(trigger,"OnClick") as Delegate;
  if(handlers==null)return false;
  foreach(var entry in handlers.GetInvocationList()){
   if(entry.Target?.GetType().Name!="DayEnderFromPlayerInteraction"&&!lampType.IsInstanceOfType(entry.Target)&&entry.Target?.GetType().Name!="PcInteractiveWorkplaceItem"&&entry.Target?.GetType().Name!="PcMouseInteractiveWorkplaceItem")continue;
   AccessTools.Method(clickType,"OnPointerClick").Invoke(trigger,null);
   Logger.LogInfo("VR equipment click "+trigger.name);return true;
  }
  return false;
 }
 void ResetPrecision(){
  
  if(ring)ring.enabled=false;
  checkedTarget=snapped=placementError=refill=kitSnap=false;matchedDetector=null;
  compatible=personal=null;receivers=null;equipment=null;
 }
 void FindReceiver(object state,Component item){
  var resolver=Field(state,"dragResolver");
  equipment=Field(resolver,"equipmentService");
  checkedTarget=true;CheckPack(resolver,item);if(refill)return;
  if(equipment==null)return;
  compatible=Field(equipment,"compatibleEquipmentActivator") as Component;
  personal=Field(equipment,"draggedPersonalObject") as Component;
  if(!compatible||!personal||personal.transform!=item.transform){
   compatible=null;
   Logger.LogInfo("No matching equipment for "+item.name+" components "+string.Join(",",Array.ConvertAll(item.GetComponents<Component>(),c=>c?c.GetType().Name:"missing")));
   return;
  }
  receivers=compatible.GetComponentsInChildren<Collider>(true);
  Logger.LogInfo("VR destination "+item.name+" -> "+compatible.name+" colliders="+receivers.Length);
 }
 // Only replace the mouse test for the game's own matched pair during our drop.
 static bool CheckReceiver(object __instance,ref bool __result){
  var s=self;
  if(!s||!s.vrDrop||!ReferenceEquals(__instance,s.equipment))return true;
  __result=s.snapped&&s.compatible&&s.personal&&s.compatible.gameObject.activeInHierarchy&&
   ReferenceEquals(s.compatible,Field(__instance,"compatibleEquipmentActivator"))&&
   ReferenceEquals(s.personal,Field(__instance,"draggedPersonalObject"));
  s.Logger.LogInfo("VR equipment detected="+__result);
  return false;
 }
 bool NearReceiver(Ray ray,out Vector3 point){
  point=Vector3.zero;
  if(!compatible||!compatible.gameObject.activeInHierarchy||receivers==null)return false;
  float best=float.MaxValue;
  foreach(var col in receivers){
   if(!col||!col.enabled||!col.gameObject.activeInHierarchy)continue;
   if(!col.transform.IsChildOf(compatible.transform))continue;
   var bounds=col.bounds;
   float d=Vector3.Dot(bounds.center-ray.origin,ray.direction);
   if(d<.05f||d>Range(cursorHand))continue;
   var p=ray.GetPoint(d);
   float miss=(bounds.ClosestPoint(p)-p).magnitude;
   if(col.Raycast(ray,out var hit,Range(cursorHand)))miss=0;
   if(miss>.065f||miss>=best)continue;
   best=miss;point=bounds.center;
  }
  return best<float.MaxValue;
 }
 void PositionHeld(object state,Component item,Hand h){
  if(!item||placementError)return;
  var ray=rays[cursorHand];
  if(fine&&lines[cursorHand])lines[cursorHand].SetPosition(1,item.transform.position);
  if(ShopDevice(item)){
   bool destination=castHit&&Flag(Field(state,"dragHandler"),"IsOverShipment");
   if(destination&&!shipping)Logger.LogInfo("VR device over delivery counter");
   shipping=destination;
   if(destination)return;
   if(castHit&&Flag(Field(state,"dragHandler"),"IsOverSurface")&&Flag(item,"IsPlaceable")){
    var center=MatCenter();
    ShowRing(center,.065f,true);
    if(NearRay(center,.105f))item.transform.position=center;
    return;
   }
  }else if(!checkedTarget&&!trash)FindReceiver(state,item);
  bool before=snapped;
  Vector3 goal;
  snapped=refill?(kitSnap=KitPoint(cursorHand,out goal)):NearReceiver(ray,out goal);
  if(snapped){
   item.transform.position=goal;
   if(!before){
    Logger.LogInfo("VR snap "+(refill?"customization station":compatible.name));
    InputDevices.GetDeviceAtXRNode(cursorHand==0?XRNode.LeftHand:XRNode.RightHand).SendHapticImpulse(0,.4f,.07f);
   }
   if(lines[cursorHand]){
    lines[cursorHand].SetPosition(1,goal);
    lines[cursorHand].startColor=lines[cursorHand].endColor=Color.green;
   }
   ShowRing(goal);
  }else{
   if(ring)ring.enabled=false;
   // Never replace a native surface placement or its collision-tested position.
  }
 }
 void ShowRing(Vector3 p,float radius=.094f,bool white=false){
  if(!rayMat)return;
  if(!ring){
   ring=new GameObject("ReStory valid drop").AddComponent<LineRenderer>();
   ring.useWorldSpace=true;ring.loop=true;ring.positionCount=32;
   ring.startWidth=ring.endWidth=.006f;ring.sharedMaterial=rayMat;
   ring.startColor=ring.endColor=Color.green;
  }
  ring.startColor=ring.endColor=white?Color.white:Color.green;
  ring.enabled=true;
  for(int i=0;i<32;i++){
   float a=i*Mathf.PI/16;
   ring.SetPosition(i,p+eyeRotation*new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,-.045f));
  }
 }
}












