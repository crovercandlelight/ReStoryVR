using System;
using HarmonyLib;
using UnityEngine;
public sealed partial class Calibration {
 const string Parts="Restory.Gameplay.Disassemble.StateMachine.";
 Type picking,empty,carrying;
 bool ownedPart,partsReady,projecting;
 string lastPart="";
 void InstallRepair(){
  InstallBench();
  const string assembly="Restory.Gameplay.Elements.ElementAssembleController";
  Hook(assembly,"GetSocketDistance","RayDistance",true);
  Hook(assembly,"OnDrag","SocketCue");
  Hook(assembly,"OnDrag","CupAim",true);
  Hook("Restory.Gameplay.Elements.ElementAssembleController","UpdateRotation","RotateLoose");
  try{
   picking=AccessTools.TypeByName(Parts+"DetectionDisassembleState");
   empty=AccessTools.TypeByName(Parts+"EmptyDisassembleState");
   carrying=AccessTools.TypeByName(Parts+"DraggingDisassembleState");
   var remove=AccessTools.TypeByName(Parts+"DismantleDisassembleState");
   var install=AccessTools.TypeByName(Parts+"InstallingDisassembleState");
   foreach(var t in new[]{carrying,remove,install}){
    hooks.Patch(AccessTools.Method(t,"Enter"),transpiler:Patch("AddHold"));
    if(AccessTools.Method(t,"ResolveButtonJustReleased")==null)throw new MissingMethodException(t.Name);
   }
   foreach(var t in new[]{picking,empty,carrying,remove,install}){
    hooks.Patch(AccessTools.Method(t,"OnUpdate"),Patch("BeforePart"),Patch("AfterPart"),null,Patch("ClearScope"),null);
   }
   hooks.Patch(AccessTools.Method(install,"Enter"),Patch("BeginInstallation"));
   partsReady=true;Logger.LogInfo("Repair interaction ready");
  }catch(Exception e){Logger.LogWarning("Repair input unavailable: "+e);}
 }
 bool partFine,waitForCenter;
 Ray referenceRay;
 Vector3 partOrigin,aimPoint;
 int wristHand=-1;
 bool wristLocked;
 Vector3 wristDirection;
 Quaternion wristOffset;
 Ray PartRay(Ray raw,Hand right){
  var hand=hands[cursorHand];
  if(wristHand!=cursorHand){wristHand=cursorHand;wristLocked=false;wristOffset=Quaternion.identity;}
  if(hand.grip){
   if(!wristLocked)wristDirection=wristOffset*raw.direction;
   wristLocked=true;
   raw.direction=wristDirection;
  }else{
   if(wristLocked)wristOffset=Quaternion.FromToRotation(raw.direction,wristDirection);
   wristLocked=false;
   raw.direction=wristOffset*raw.direction;
  }
  var axis=Vector2.ClampMagnitude(right.stick,1);
  bool push=hand.pressed&&right.pose&&!right.click&&!hands[0].click&&axis.magnitude>.24f;
  if(!partFine&&!push)return raw;
  if(!partFine){
   LocateDesk();
   var plane=new Plane(Vector3.up,desk);
   if(matValid){aimPoint=matPoint;}
   else if(plane.Raycast(raw,out var d)&&d>.04f&&d<Range(cursorHand))aimPoint=raw.GetPoint(d);
   else if(initial is Component piece&&piece)aimPoint=piece.transform.position;
   else return raw;
   if(!matValid)aimPoint.y=desk.y;
   partOrigin=raw.origin;
   if((aimPoint-partOrigin).sqrMagnitude<.0025f)return raw;
   partFine=true;
   Logger.LogInfo("VR fine mat placement "+aimPoint);
  }
  if(push){
   referenceRay=raw;waitForCenter=true;
   float strength=(axis.magnitude-.24f)/.76f;
   float speed=.24f*strength*(.25f+.75f*strength);
   var move=axis.normalized*speed*Mathf.Min(Time.unscaledDeltaTime,.05f);
   var center=MatCenter();
   var local=Quaternion.Inverse(deskFacing)*(aimPoint-center);
   local.x=Mathf.Clamp(local.x+move.x,-halfWidth,halfWidth);
   local.z=Mathf.Clamp(local.z+move.y,-.55f,.55f);
   aimPoint=center+deskFacing*local;
  }else if(hand.pressed&&!hand.grip&&(Vector3.Angle(referenceRay.direction,raw.direction)>12f||
            Vector3.Distance(referenceRay.origin,raw.origin)>.12f)){
   partFine=false;return raw;
  }
  if(hand.grip)referenceRay=raw;
  return new Ray(partOrigin,aimPoint-partOrigin);
 }
 void EndPart(){
  if(!ownedPart)return;
  wristHand=-1;partFine=false;ResetDestinations();
  if(ring)ring.enabled=false;ClearTint();dragContext=null;cupSnap=false;lastSocket=null;latched=false;
  rotatingPart=null;looseOverride=false;ownedPart=heldByVr=false;initial=null;releaseFrames=0;pressFrame=-100;armed=false;
 }
 static void BeforePart(object __instance){
  var s=self;if(!s||!s.partsReady)return;
  s.usingRay=false;
  var t=__instance.GetType();
  if(t==s.picking||t==s.empty)s.EndPart();
  else if(!s.ownedPart)return;

  BeforeWork(__instance);
  if(t==s.carrying&&InScope()){s.dragContext=__instance;s.matValid=false;}
 }
 static void AfterPart(object __instance){
  if(!InScope())return;
  var s=self;s.usingRay=false;
  try{s.PartInput(__instance);}
  catch(Exception e){s.EndPart();s.partsReady=false;s.Logger.LogWarning("VR parts disabled, use mouse: "+e);}
 }
 void PartInput(object state){
  var t=state.GetType();
  var h=hands[cursorHand];
  if(t!=picking&&t!=empty){
   if(!ownedPart)return;
   if(t==carrying&&DestinationInput(state,h))return;
   if(h.pressed){releaseFrames=0;return;}
   if(++releaseFrames<2)return;
   Logger.LogInfo("VR part release "+t.Name);
   EndPart();
   InvokeButton(AccessTools.Method(t,"ResolveButtonJustReleased"),state);
   if(t.Name=="DismantleDisassembleState"&&ReferenceEquals(CurrentPartState(state),state)){
    Logger.LogInfo("VR interrupted removal, returning to detection");
    AccessTools.Method(t,"ResolveElementInteractionCanceled").Invoke(state,null);
   }
   return;
  }
  bool fromTray=!heldByVr&&h.pressed&&AssistTray(state);
  if(!fromTray&&!heldByVr&&Time.frameCount-pressFrame<=1&&h.pressed&&BenchEquipment()){
   pressFrame=-100;return;
  }
  if(!fromTray&&!castHit){lastPart="";return;}
  var element=Field(state,"selectedElement") as Component;
  var button=t==picking?Field(state,"selectedButton") as Component:null;
  var projection=t==picking?Field(state,"selectedProjection") as Component:null;
  var hit=projection?projection:button?button:element;
  if(!hit)return;
  LightRay(cursorHand);string kind=hit.GetType().Name;
  if(hit.name!=lastPart){lastPart=hit.name;Logger.LogInfo("VR part target "+kind+" "+lastPart);}
  if(heldByVr||Time.frameCount-pressFrame>1||!h.pressed)return;
  pressFrame=-100;
  if(!button&&!projection){
   if(!fromTray&&t==picking)try{element=RefreshRemoval(state,element);}catch(Exception err){Logger.LogWarning("VR socket check "+err.Message);}
   if(!element)return;
   Logger.LogInfo("VR pickup "+element.name+" blocked="+Flag(element,"IsBlocked")+" socket="+Flag(element,"InSocket")+" confirm="+MemberVR(state,"isWaitingForConfirmation"));
   ownedPart=heldByVr=true;initial=element;releaseFrames=0;
  }
  Logger.LogInfo("VR repair trigger "+kind);
  projecting=projection;
  try{InvokeButton(AccessTools.Method(t,"ResolveButtonJustPressed"),state);}
  finally{projecting=false;}
  if(ownedPart){
   string next=CurrentPartState(state)?.GetType().Name;
   if(next!="DismantleDisassembleState"&&next!="DraggingDisassembleState"&&next!="InstallingDisassembleState")EndPart();
  }
 }
 Type radioClass;
 bool BenchEquipment(){
  if(ClickSpareBox())return true;
  if(!Physics.Raycast(rays[cursorHand],out var info,Range(cursorHand)))return false;
  var obj=info.collider.gameObject;
  if(lampType!=null&&obj.GetComponentInParent(lampType)){
   clickable=obj;return LampClick();
  }
  if(radioClass==null)radioClass=AccessTools.TypeByName("Restory.Gameplay.InteractiveObjects.RadioFunctionalObject");
  var radio=radioClass!=null?obj.GetComponentInParent(radioClass) as Behaviour:null;
  if(!radio||!radio.isActiveAndEnabled)return false;
  var target=Field(radio,"interactiveObject") as Component;
  if(!target||!Flag(target,"IsInteractable")||!Flag(target,"IsActivatable"))return false;
  AccessTools.Method(target.GetType(),"Activate").Invoke(target,null);
  return true;
 }
 static object CurrentPartState(object state){
  var machine=Field(state,"stateMachine");
  return AccessTools.Property(machine.GetType(),"ActiveState").GetValue(machine,null);
 }
 static void BeginInstallation(object __0){
  var s=self;if(!s||!s.projecting||__0==null)return;
  s.ownedPart=s.heldByVr=true;s.initial=__0;s.releaseFrames=0;
  s.Logger.LogInfo("VR installation hold");
 }
}













