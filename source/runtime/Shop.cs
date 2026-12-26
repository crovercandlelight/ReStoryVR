using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
public sealed partial class Calibration {
 const string Work="Restory.Gameplay.Work.StateMachine.";
 bool gripAction;
 bool beamFailed,shopReady,usingRay,castHit,mouseOnly,f7,armed,wasLeft,wasRight,heldByVr,inDrag;
 int cursorHand=1,pressFrame=-100,renderFrame=-100,scopeFrame=-100,releaseFrames;
 float mouseUntil;
 Vector3 eye;Quaternion eyeRotation;
 Hand[] hands=new Hand[2];
 Ray[] rays=new Ray[2];
 LineRenderer[] lines=new LineRenderer[2];
 Material rayMat;
 string selectedName="";
 object initial;
 Type detect,dragType;
 MethodInfo press,release,drop,deviceGrab;
 bool startingDevice,shipping;
 static bool ShopDevice(object obj)=>obj!=null&&(obj.GetType().Name=="DeviceContainer"||obj.GetType().Name=="DismantledDevicePack");
 static HarmonyMethod Patch(string name)=>new HarmonyMethod(typeof(Calibration),name);
 void InstallShop(){
  try{
   detect=AccessTools.TypeByName(Work+"DetectionWorkState");dragType=AccessTools.TypeByName(Work+"DraggingWorkState");
   deviceGrab=AccessTools.Method(detect,"ResolveButtonJustShortPressed");
   press=AccessTools.Method(detect,"ResolveButtonJustPressed");
   release=AccessTools.Method(detect,"ResolveButtonJustReleased");
   drop=AccessTools.Method(dragType,"ResolveButtonJustReleased");
   if(press==null||release==null||drop==null)throw new MissingMethodException();
   var gd=AccessTools.TypeByName("Restory.Gameplay.GameCursor.GameCursorDetector");
   var mt=AccessTools.Method(gd,"TryToDetect",new[]{typeof(Vector3),typeof(LayerMask),typeof(RaycastHit[]),typeof(int).MakeByRefType()});
   hooks.Patch(mt,Patch("Aim"));
   hooks.Patch(AccessTools.Method(AccessTools.TypeByName("Restory.Gameplay.GameCursor.UICursorDetector"),"TryToDetect"),Patch("SkipStaleUI"));
   foreach(var type in new[]{detect,dragType})
    hooks.Patch(AccessTools.Method(type,"OnUpdate"),Patch("BeforeWork"),Patch("AfterWork"),null,Patch("ClearScope"),null);
   foreach(var method in new[]{press,release,AccessTools.Method(detect,"ResolveButtonJustShortPressed")})
    hooks.Patch(method,Patch("AllowShopButton"));
   InstallHold();InstallPrecision();shopReady=true;Logger.LogInfo("Shop pointer hooks ready. F7 toggles mouse only.");
  }catch(Exception e){Logger.LogError("Shop pointer hooks unavailable: "+e);}
 }
 static bool AllowShopButton()=>!self||!self.open;
 void Frame(Transform t){
  if(!shopReady||t.name.IndexOf("GameCamera",StringComparison.OrdinalIgnoreCase)<0)return;
  if(renderFrame<0)Logger.LogInfo("Pointer camera: "+t.name);
  eye=t.position;eyeRotation=t.rotation;ShowSplatter();renderFrame=Time.frameCount;CenterPause(t);if(alignStreet!=null)AlignStreet(t);
 }
 void SampleHands(Hand l,Hand r,bool blocked){
  Simulate(ref l,ref r,blocked);
  if(r.pose&&r.stick.magnitude<.22f)waitForCenter=false;
  if(bench&&!heldByVr&&l.grip&&r.pose)cursorHand=1;
  if(!(bench&&l.grip)&&!simulating&&!heldByVr&&!blocked&&l.pose&&r.pose&&hands[0].pose&&hands[1].pose){
   float dl=Quaternion.Angle(hands[0].rot,l.rot),dr=Quaternion.Angle(hands[1].rot,r.rot);
   if(dl>dr+1f)cursorHand=0;else if(dr>dl+1f)cursorHand=1;
  }
  hands[0]=l;hands[1]=r;
  bool focused=UseHands;
  bool key=Hotkey(0x76);
  if(key&&!f7&&!heldByVr){mouseOnly=!mouseOnly;eventText=mouseOnly?"F7 Mouse":"F7 Rays";Logger.LogInfo("Mouse only: "+mouseOnly);}
  f7=key;
  bool left=(l.pressed||(!bench&&l.grip))&&!wasLeft,right=(r.pressed||(!bench&&r.grip))&&!wasRight;
  wasLeft=l.pressed||(!bench&&l.grip);wasRight=r.pressed||(!bench&&r.grip);
  bool preview=open&&page&&blocked;
  if(!focused||blocked||!hands[cursorHand].pose){ClearTint();over=false;}
  if(!shopReady||!focused||(blocked&&!preview)||mouseOnly||Time.frameCount-renderFrame>3||pause==null){
   armed=false;pressFrame=-100;HideLines();return;
  }
  if(preview){armed=false;pressFrame=-100;}
  if(!preview&&!heldByVr&&!wasLeft&&!wasRight&&(l.hasTrigger||r.hasTrigger))armed=true;
  if(!preview&&!heldByVr){
   var m=Mouse.current;
   if(!simulating&&desktopFocus&&m!=null&&(m.delta.ReadValue().sqrMagnitude>1||m.leftButton.isPressed))mouseUntil=Time.unscaledTime+1.25f;
   if(armed&&((left&&l.pose)||(right&&r.pose))&&!(desktopFocus&&Held(1))){
    cursorHand=(left&&l.pose)?0:1;gripAction=!bench&&hands[cursorHand].grip;pressFrame=Time.frameCount;mouseUntil=0;armed=false;
   }else if(!hands[cursorHand].pose&&hands[1-cursorHand].pose)cursorHand=1-cursorHand;
  }
  if(!blocked&&!r.primary&&!heldByVr&&pressFrame!=Time.frameCount&&HasHandTool)cursorHand=toolHand;
  var basis=eyeRotation*Quaternion.Inverse(HeadRotation());
  var hp=HeadPosition();
  for(int i=0;i<2;i++){
   var h=hands[i];
   if(!h.pose){if(lines[i])lines[i].enabled=false;continue;}
   rays[i]=new Ray(eye+basis*(h.pos-hp),basis*Adjust(i,h.rot)*Vector3.forward);
   if(i==cursorHand&&!blocked&&bench&&ownedPart&&dragContext!=null)rays[i]=PartRay(rays[i],r);
   if(i==cursorHand&&!blocked&&!bench&&!returning&&heldByVr)rays[i]=FineRay(rays[i],r);
   if(!preview&&!inDrag&&!heldByVr&&Time.unscaledTime<mouseUntil){if(lines[i])lines[i].enabled=false;continue;}
   if(!beamFailed)try{Beam(i);if(fine&&heldByVr&&i==cursorHand&&lines[i])lines[i].SetPosition(1,lockedPoint+stickShift);}catch(Exception e){beamFailed=true;Logger.LogWarning("Ray display: "+e.Message);}
  }
 }
 void Beam(int i){
  if(!rayMat){
   var shader=Shader.Find("Sprites/Default")??Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Color")??Shader.Find("UI/Default");
   if(!shader)return;
   rayMat=new Material(shader);
  }
  var lr=lines[i];
  if(!lr){
   var obj=new GameObject(i==0?"ReStory left ray":"ReStory right ray");
   lr=lines[i]=obj.AddComponent<LineRenderer>();lr.useWorldSpace=true;lr.positionCount=2;lr.numCapVertices=8;
   lr.sharedMaterial=rayMat;lr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;lr.receiveShadows=false;
  }
  var ray=rays[i];if(HasTarget(ray,i))hoverAt[i]=Time.frameCount;lr.enabled=hands[i].pressed||hands[i].aimOnly||fastener[i];
  lr.startColor=lr.endColor=(hands[i].pressed||hands[i].grip)?Color.white:(i==0?teal:gold);
  lr.startWidth=Width(i)*1.45f;lr.endWidth=Width(i)*.32f;
  lr.SetPosition(0,ray.origin);lr.SetPosition(1,ray.GetPoint(Range(i)));
 }
 void HideLines(){foreach(var line in lines)if(line)line.enabled=false;}
 static void BeforeWork(object __instance){
  var s=self;if(!s||!s.ready||!s.shopReady)return;
  s.usingRay=false;s.castHit=false;s.clickable=null;
  if(s.ring)s.ring.enabled=false;
  if(s.matMarker)s.matMarker.enabled=false;
  s.inDrag=s.dragType.IsInstanceOfType(__instance)||__instance.GetType()==s.carrying;
  if(s.inDrag&&!s.heldByVr)return;
  if(s.paintMenu||s.dayPage||s.consumed==Time.frameCount||s.inventoryOpen||s.dialogue||s.pcOpen||s.open||s.paused||s.mainScreen||s.mouseOnly||s.pause==null||Time.frameCount-s.renderFrame>3||
    !s.hands[s.cursorHand].pose||(!s.heldByVr&&Time.unscaledTime<s.mouseUntil)||s.rays[s.cursorHand].direction.sqrMagnitude<.5f||!s.UseHands||(s.desktopFocus&&Held(1)))return;
  s.usingRay=true;s.scopeFrame=Time.frameCount;
 }
 static bool InScope()=>self&&self.ready&&self.usingRay&&self.scopeFrame==Time.frameCount;
 static bool SkipStaleUI(ref bool __result,ref GameObject hitObject){
  if(!InScope())return true;
  var s=self;if(s.cash&&s.inDrag&&s.BillHit(s.cursorHand,s.hands[s.cursorHand],out var x)&&!x){hitObject=s.bill.gameObject;__result=true;return false;}
  hitObject=null;__result=false;return false;
 }
 static bool Aim(LayerMask layerMask,RaycastHit[] raycastHits,ref int hitCount,ref bool __result){
  if(!InScope())return true;
  var s=self;var ray=s.rays[s.cursorHand];
  hitCount=Physics.RaycastNonAlloc(ray,raycastHits,s.Range(s.cursorHand),layerMask.value);
  s.PreferPack(raycastHits,ref hitCount);
  __result=s.castHit=hitCount>0;
  float len=s.Range(s.cursorHand);for(int i=0;i<hitCount;i++)len=Mathf.Min(len,raycastHits[i].distance);
  if(s.lines[s.cursorHand]&&!s.fine)s.lines[s.cursorHand].SetPosition(1,ray.GetPoint(len));
  return false;
 }
 static void ClearScope(){if(self)self.usingRay=false;}
 static void AfterWork(object __instance){
  if(!InScope())return;
  self.usingRay=false;
  try{self.Interact(__instance);}catch(Exception e){
   self.Logger.LogError("Pointer disabled, use mouse: "+e);self.mouseOnly=true;self.heldByVr=false;self.HideLines();
  }
 }
 static void InvokeButton(MethodInfo m,object state){
  // These three game callbacks only inspect the selected object and work state.
  m.Invoke(state,new object[]{Activator.CreateInstance(m.GetParameters()[0].ParameterType)});
 }
 void Interact(object state){
  var target=Field(state,"selectedObject") as UnityEngine.Object;
  var hand=hands[cursorHand];
  if(!inDrag){
   var name=target?target.name:"";
   if(target&&Flag(target,"IsInteractable"))LightRay(cursorHand);
   if(!bench&&state.GetType()==detect&&castHit&&ReadProp(MemberVR(state,"cursorSelectionService"),"DetectedGameObject") is GameObject pointed&&pointed&&pointed.transform.parent&&pointed.transform.parent.GetComponent("TipBox"))LightRay(cursorHand);
   if(name!=selectedName){selectedName=name;if(name!="")Logger.LogInfo("Ray target: "+name);}
   if(!heldByVr&&Time.frameCount-pressFrame<=1&&(gripAction?hand.grip:hand.pressed)&&castHit){
    pressFrame=-100;
    if(BillOpen){
     if(BillHit(cursorHand,hand,out var close)||!gripAction)return;
     ResetPrecision();cash=heldByVr=true;initial=null;releaseFrames=0;
     try{if((bool)AccessTools.Method(detect,"TryCashRegistry").Invoke(state,null)){Logger.LogInfo("VR register cash");return;}}
     catch{cash=heldByVr=false;throw;}
     cash=heldByVr=false;return;
    }
    if(TipInput(state,hand))return;
    if(!target){
     if(!gripAction&&!LampClick())InvokeButton(press,state);
     return;
    }
    if(!Flag(target,"IsInteractable"))return;
    bool activatable=Flag(target,"IsActivatable");
    bool device=ShopDevice(target);
    var selected=target as Component;
    bool paperGrip=gripAction&&selected&&name.StartsWith("License(",StringComparison.OrdinalIgnoreCase);
    bool radio=gripAction&&selected&&radioClass!=null&&
      (selected.GetComponentInParent(radioClass)||selected.GetComponentInChildren(radioClass,true)||name=="Radio(Clone)");
    bool unpack=gripAction&&activatable&&BoxHasItem(selected);
    bool purchased=gripAction&&activatable&&!unpack&&PurchasedItem(selected);
    if(gripAction&&activatable&&!device&&!radio&&!paperGrip&&!unpack&&!purchased||!gripAction&&!activatable)return;
    if(!gripAction){InvokeButton(release,state);return;}
    ResetPrecision();heldByVr=true;initial=target;releaseFrames=0;
    Logger.LogInfo("VR press "+cursorHand+" "+name);
    if(radio||paperGrip){
     PrepareZone(selected);
     Logger.LogInfo( "VR relocation "+name+" "+cursorHand);
     InvokeButton(deviceGrab,state);
     return;
    }
    if(device){
     startingDevice=true;shipping=false;
     try{InvokeButton(deviceGrab,state);}
     finally{startingDevice=false;}
     return;
    }
    PrepareZone(target as Component);
    takingBoxItem=true;
    try{InvokeButton(purchased?deviceGrab:press,state);}finally{takingBoxItem=false;}
    return;
   }
  }
  if(!heldByVr)return;
  if(inDrag&&!cash&&ReferenceEquals(target,initial))try{PositionHeld(state,target as Component,hand);}
  catch(Exception ex){if(!placementError)Logger.LogWarning("Placement: "+ex);placementError=true;snapped=false;}
  if(inDrag&&trash)try{UpdateZone();}catch(Exception ex){HideZone();Logger.LogWarning("Bin display: "+ex.Message);}
  if(hand.grip){releaseFrames=0;return;}
  if(++releaseFrames<2)return;
  heldByVr=false;armed=true;releaseFrames=0;
  if(inDrag){Logger.LogInfo("VR drag release");try{vrDrop=ReferenceEquals(target,initial);if(cash){usingRay=true;scopeFrame=Time.frameCount;}DropAtZone(state,target);}
   finally{usingRay=false;vrDrop=false;ResetPrecision();}}
  else Logger.LogInfo("Grip ended without drag");
  cash=false;HideZone();initial=null;
 }
}





























