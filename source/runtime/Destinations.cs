using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
public sealed partial class Calibration {
 bool takingBoxItem,inventoryOpen,matValid,broken,canStore,checkedPart,forceRecycle,vrRelease;
 int destination;
 float xStart=-1;
 Behaviour spare;
 RawImage hiddenArrow;
 Vector3 matPoint;
 void InstallDestinations(){
  const string inv="Restory.UI.Presenters.Inventory.InventoryPanel";
  Hook(inv,"Show","InventoryShown");Hook(inv,"Hide","InventoryHidden");Hook(inv,"Dispose","InventoryHidden");
  Hook("Restory.Gameplay.Equipment.InventoryBox","Initialize","RememberSpare");
  Hook("Restory.UserInterface.VirtualCursorView","Update","HideArrow");
  Hook("Restory.Gameplay.Recycle.RecycleService","get_IsReadyToRecycle","RecycleReady",true);
  const string place="Restory.Gameplay.Elements.ElementPlacementController";
  Hook(place,"IsLastPlacementHitPositionAvailable","CenterHit",true);
  Hook(place,"IsLastPlacementHitPositionAvailable","MatResult");
 }
 static void InventoryShown(object __instance){if(self){self.inventoryOpen=true;self.invView=Field(__instance,"view") as Component;self.anchored=false;}}
 static void InventoryHidden(){if(self){self.inventoryOpen=false;self.invView=null;self.anchored=false;}}
 static void RememberSpare(object __instance){if(self)self.spare=__instance as Behaviour;}
 void RestoreArrow(){if(hiddenArrow)hiddenArrow.enabled=true;hiddenArrow=null;}
 static void HideArrow(RawImage ___image){
  var s=self;if(!s)return;
  if(!s.ready||!s.UseHands||s.mouseOnly||s.open&&s.desktop){s.RestoreArrow();return;}
  if(___image&&___image.enabled){s.RestoreArrow();s.hiddenArrow=___image;___image.enabled=false;}
 }
 static object ReadProp(object obj,string prop)=>obj==null?null:AccessTools.Property(obj.GetType(),prop)?.GetValue(obj,null);
 bool NearRay(Vector3 pos,float radius){
  var ray=rays[cursorHand];float d=Vector3.Dot(pos-ray.origin,ray.direction);
  return d>.025f&&d<Range(cursorHand)&&(ray.GetPoint(d)-pos).sqrMagnitude<radius*radius;
 }
 Vector3 MatCenter(){
  LocateDesk();var p=boundary?boundary.transform.TransformPoint(boundary.center):desk;
  p.y=desk.y;return p;
 }
 static void CenterHit(object __instance){
  var s=self;if(!InScope()||!s.ownedPart||!s.bench||s.dragContext==null||!s.boundary)return;
  var hit=(RaycastHit)ReadProp(__instance,"LastPlacementHit");
  if(!hit.collider)return;
  if(s.partFine)return;
  var center=s.MatCenter();center.y=hit.point.y;
  if((center-hit.point).sqrMagnitude>.055f*.055f)return;
  var test=new Ray(center+Vector3.up*.08f,Vector3.down);
  if(!hit.collider.Raycast(test,out var check,.16f)||Mathf.Abs(check.point.y-center.y)>.008f)return;
  var data=Field(__instance,"elementPlacementPositionData");
  var pos=center-(Vector3)ReadProp(data,"PlacementPositionOffset");
  var rot=(Quaternion)ReadProp(data,"PlacementRotation");
  if((int)AccessTools.Method(__instance.GetType(),"BoxCastPlacementPosition").Invoke(__instance,new object[]{pos,rot})!=0)return;
  hit.point=center;
  AccessTools.Property(__instance.GetType(),"LastPlacementHit").SetValue(__instance,hit,null);
 }
 static void MatResult(object __instance,bool __result){
  var s=self;if(!InScope()||!s.ownedPart||!s.bench||!__result)return;
  var hit=(RaycastHit)ReadProp(__instance,"LastPlacementHit");
  if(hit.collider){s.matValid=true;s.matPoint=hit.point;}
 }
 bool OverSpare(){
  if(!spare||!spare.isActiveAndEnabled)return false;
  var trigger=Field(spare,"clickableTrigger") as Component;
  var col=trigger?trigger.GetComponent<Collider>():null;
  if(col&&col.enabled)return col.Raycast(rays[cursorHand],out var hit,Range(cursorHand))||NearRay(col.bounds.center,.08f);
  var holder=Field(spare,"holderPoint") as Transform;
  return NearRay(holder?holder.position:spare.transform.position,.10f);
 }
 bool ClickSpareBox(){
  if(cursorHand!=1||!hands[1].primary)return false;
  if(!OverSpare())return false;
  var trigger=Field(spare,"clickableTrigger") as Behaviour;
  if(!trigger||!trigger.isActiveAndEnabled)return false;
  AccessTools.Method(trigger.GetType(),"OnPointerClick").Invoke(trigger,null);
  Logger.LogInfo("VR spare box click");return true;
 }
 void ResetDestinations(){if(binCircle)binCircle.enabled=false;if(matMarker)matMarker.enabled=false;destination=0;matValid=checkedPart=canStore=broken=false;xStart=-1;}
 static bool RecycleReady(ref bool __result){
  if(!self||!self.vrRelease)return true;
  __result=self.forceRecycle;return false;
 }
 bool VRDestination(object state){
  if(!checkedPart){
   var data=ReadProp(ReadProp(initial,"ConditionHandler"),"ElementData");
   var condition=data==null?null:Field(data,"Condition");
   broken=condition?.GetType().Name=="DamagedElementCondition";
   canStore=data!=null&&!broken&&initial.GetType().Name!="QuestItem"&&!Flag(Field(state,"disassembleGameMode"),"IsInCompetition");
   checkedPart=true;
  }
  int next=0;
  if(broken&&(ShredActive||bin is Component can&&can&&Flag(can,"IsActive"))&&!cleaning){
   var target=BinStation();
   bool held=hands[cursorHand].pressed;
   bool match=NearRay(target,destination==1 ? .137f : .11f);
   if(match&&(held||destination==1)&&!(bool)Field(state,"isOverInventory")&&
      !(bool)Field(state,"isOverSonicBath")&&!(bool)Field(state,"isOverCleaner"))next=1;
   DrawBin(target,next==1);
  }else if(binCircle)binCircle.enabled=false;
  if(canStore&&!(bool)Field(state,"isOverSonicBath")&&!(bool)Field(state,"isOverDevice")&&!(bool)Field(state,"isOverCleaner")&&
    ((bool)Field(state,"isOverInventory")||OverSpare()))next=2;
  if(destination!=next){ClearTint();destination=next;
   if(next!=0){
    Logger.LogInfo("VR target "+(next==1?"broken part bin":"spare storage"));
    InputDevices.GetDeviceAtXRNode(cursorHand==0?XRNode.LeftHand:XRNode.RightHand).SendHapticImpulse(0,.35f,.07f);
   }
  }
  if(next==2)AccessTools.Field(state.GetType(),"isOverInventory").SetValue(state,true);
  return next!=0;
 }
 bool DestinationInput(object state,Hand hand){
  if(destination!=0){
   if(destination==1){
    var goal=BinStation();
    if(initial is Component piece&&piece)piece.transform.position=goal;
    if(lines[cursorHand])lines[cursorHand].SetPosition(1,goal);
   }
   BinFeedback(true,false,destination==2);
   if(lines[cursorHand])lines[cursorHand].startColor=lines[cursorHand].endColor=destination==1?Color.red:new Color(.05f,.45f,1);
  }else if(matValid&&!cupSnap&&!lastSocket&&!(bool)Field(state,"isOverSonicBath")&&!(bool)Field(state,"isOverInventory")&&!(bool)Field(state,"isOverCleaner"))
   WhiteMark(matPoint);
  bool shortcut=false;
  if(canStore&&hands[0].pose&&hands[0].primary&&hand.pressed){
   if(xStart<0)xStart=Time.unscaledTime;
   shortcut=Time.unscaledTime-xStart>=1f;
  }else xStart=-1;
  if(!shortcut&&(hand.pressed||releaseFrames<1))return false;
  if(shortcut){
   AccessTools.Field(state.GetType(),"isOverInventory").SetValue(state,true);
   Logger.LogInfo("VR X storage request");
  }
  bool shred=destination==1&&broken&&ShredActive;
  forceRecycle=!shred&&destination==1&&broken&&bin!=null&&Flag(bin,"IsActive");
  if(forceRecycle)Logger.LogInfo("VR broken part release "+BinStation());
  vrRelease=true;
  try{
   if(shred)ShredHover(true);
   EndPart();
   InvokeButton(AccessTools.Method(state.GetType(),"ResolveButtonJustReleased"),state);
  }finally{forceRecycle=vrRelease=false;if(shred)ShredHover(false);}
  return true;
 }

 LineRenderer matMarker;
 void WhiteMark(Vector3 pos){
  if(!rayMat)return;
  if(!matMarker){
   matMarker=new GameObject("VR valid mat position").AddComponent<LineRenderer>();
   matMarker.useWorldSpace=true;matMarker.loop=true;matMarker.positionCount=32;
   matMarker.sharedMaterial=rayMat;matMarker.startWidth=matMarker.endWidth=.004f;
   matMarker.startColor=matMarker.endColor=Color.white;
  }
  matMarker.enabled=true;
  for(int i=0;i<32;i++){
   float angle=i*Mathf.PI/16;
   matMarker.SetPosition(i,pos+new Vector3(.035f*Mathf.Cos(angle),.006f,.035f*Mathf.Sin(angle)));
  }
 }
}








