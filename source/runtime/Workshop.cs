using System;
using HarmonyLib;
using UnityEngine;
public sealed partial class Calibration{
 Component shredder,paintKit,bath;
 object painting,stroke;
 bool paintMenu,prevA,workFault;
 bool[] lastGrip=new bool[2];
 Vector2 paintPixel;
 static object MemberVR(object o,string key)=>o==null?null:AccessTools.Field(o.GetType(),key)?.GetValue(o);
 static void CallVR(object o,string name,params object[] args){if(o!=null)AccessTools.Method(o.GetType(),name)?.Invoke(o,args);}
 void InstallWorkshop(){
  Hook("Restory.UI.Presenters.DevicePaintingTool.Stickers.GUI_StickerDragItem","get_ImageScreenSize","ScaleStickerVR");
  Hook("Restory.Gameplay.Disassemble.Painting.StickerMode","OnUpdate","StickerUpdateVR",true);
  Hook("Restory.Gameplay.Disassemble.Painting.StickerMode","Exit","StickerLeaveVR",true);
  const string eq="Restory.Gameplay.Equipment.";
  Hook(eq+"Shredder","ResolveDiscardableObjectStartDrag","ShredStart");
  Hook(eq+"DevicePaintingTools.DeviceCustomizationToolWorkplaceItem","OnEnable","KitReady");
  Hook(eq+"Ultrasonic.SonicBath","OnEnable","BathReady");
  const string state="Restory.Gameplay.Disassemble.StateMachine.PaintingDisassembleState";
  Hook(state,"Enter","PaintEnter");Hook(state,"Exit","PaintExit",true);
  InstallSurfacePaint();
  try{hooks.Patch(AccessTools.Method(AccessTools.TypeByName("Restory.Gameplay.Disassemble.Painting.BrushMode"),"OnUpdate"),Patch("PaintTick"),null,null,Patch("ClearScope"),null);}catch(Exception ex){Logger.LogWarning("VR paint hook "+ex);}
 }
 static void KitReady(object __instance){if(self)self.paintKit=__instance as Component;}
 static void BathReady(object __instance){if(self)self.bath=__instance as Component;}
 static void ShredStart(object __instance){if(self)self.shredder=__instance as Component;}
 bool ShredActive=>shredder&&shredder.gameObject.activeInHierarchy&&Flag(shredder,"IsActive");
 void ShredHover(bool on){if(shredder)CallVR(shredder,on?"OnPointerEnter":"OnPointerExit",new object[]{null});}
 static void PaintEnter(object __instance){if(self){self.RestorePalette();self.painting=__instance;self.workFault=false;self.paintMenu=self.UseHands&&!self.mouseOnly;self.anchored=false;}}
 CanvasGroup hiddenPalette;float paletteAlpha;bool paletteBlocks;
 void RestorePalette(){
  if(hiddenPalette){hiddenPalette.alpha=paletteAlpha;hiddenPalette.blocksRaycasts=paletteBlocks;}
  hiddenPalette=null;
 }
 static void PaintExit(){if(self){self.RestorePalette();self.EndStrokeVR();self.paintHand=-1;self.painting=null;self.paintMenu=false;}}
 void EndStrokeVR(){
  var old=stroke;stroke=null;if(old==null)return;
  var brush=MemberVR(MemberVR(old,"devicePainter"),"paintingBrush");
  var pending=ReadProp(brush,"HasUncommittedStrokePaint");
  var field=surfaceReady&&brush!=null?AccessTools.Field(brush.GetType(),"useScreenSpaceProjectionPainting"):null;
  var prior=field?.GetValue(brush);
  try{
   field?.SetValue(brush,false);
   CallVR(old,"ReleaseExecuteButton",paintPixel);
  }finally{field?.SetValue(brush,prior);}
  Logger.LogInfo("VR paint pending before release="+pending);
 }
 void PaintMenuInput(ref Hand r){
  bool tap=r.primary&&!prevA;prevA=r.primary;
  if(painting==null||!UseHands||mouseOnly){r.pressed|=r.primary;return;}
  if(!tap||paused||open||pcOpen||stickerDrag!=null)return;
  EndStrokeVR();paintMenu=!paintMenu;
  if(paintMenu){RestorePalette();anchored=false;}
  else{
   hiddenPalette=MemberVR(MemberVR(MemberVR(painting,"painterPanel"),"view"),"canvasGroup") as CanvasGroup;
   if(hiddenPalette){paletteAlpha=hiddenPalette.alpha;paletteBlocks=hiddenPalette.blocksRaycasts;hiddenPalette.alpha=0;hiddenPalette.blocksRaycasts=false;}
  }
 }
 void FitPaintMenu(Vector3 dim,ref float k){
  var view=MemberVR(MemberVR(painting,"painterPanel"),"view");
  var rect=MemberVR(MemberVR(view,"slidingPanelTweener"),"rectTransform") as RectTransform;
  if(rect&&RectInfo(rect,out _,out var size)&&size.x>.001f&&size.y>.001f){k=Mathf.Min(.58f/(size.x*Mathf.Abs(dim.x)),.47f/(size.y*Mathf.Abs(dim.y)));AlignPanel(rect,dim,k);}
 }
 Component paintView;
 Renderer[] paintMeshes;
 GameObject paintModel;
 float nextScan;string workshopSetup;
 readonly bool[] lastPress=new bool[2];
 int takeFrame=-10;
 Component takePart;
 void ScanWorkshop(){
  if(Time.unscaledTime<nextScan)return;
  nextScan=Time.unscaledTime+1;
  const string eq="Restory.Gameplay.Equipment.";
  if(!paintView||!paintView.gameObject.activeInHierarchy||!paintModel||!paintModel.activeInHierarchy||paintModel.name.ToLowerInvariant().Contains("sticker")){
   foreach(Component v in UnityEngine.Object.FindObjectsByType(AccessTools.TypeByName(eq+"Views.DevicePainterToolView"),FindObjectsSortMode.None)){
    var m=MemberVR(v,"model") as GameObject;if(!m||!m.activeInHierarchy||m.name.ToLowerInvariant().Contains("sticker"))continue;
    paintView=v;break;
   }
  }
  if(!paintKit||!paintKit.gameObject.activeInHierarchy)paintKit=UnityEngine.Object.FindFirstObjectByType(AccessTools.TypeByName(eq+"DevicePaintingTools.DeviceCustomizationToolWorkplaceItem")) as Component;
  if(!bath||!bath.gameObject.activeInHierarchy)bath=UnityEngine.Object.FindFirstObjectByType(AccessTools.TypeByName(eq+"Ultrasonic.SonicBath")) as Component;
  var model=paintView?MemberVR(paintView,"model") as GameObject:null;
  if(!model&&paintKit&&MemberVR(paintKit,"paintingToolBounceEffect") is Component bounce)model=bounce.gameObject;
  string setup="VR workshop painter="+(paintKit?paintKit.name:"missing")+" model="+(model?model.name:"missing")+" bath="+(bath?bath.name:"missing");
  if(workshopSetup!=setup){workshopSetup=setup;Logger.LogInfo(setup);}
  if(model!=paintModel||paintMeshes==null){paintModel=model;paintMeshes=model?model.GetComponentsInChildren<Renderer>(true):null;}
 }
 bool ModelHit(int i,out float d){
  d=4f;
  if(!paintModel||!paintModel.activeInHierarchy||paintMeshes==null)return false;
  foreach(var mesh in paintMeshes){
   if(!mesh||!mesh.enabled||!mesh.gameObject.activeInHierarchy||mesh.GetType().Name=="ParticleSystemRenderer"||mesh.bounds.size.magnitude>.85f)continue;
   var box=mesh.bounds;box.Expand(.055f);
   if(box.IntersectRay(rays[i],out var v)&&v>0&&v<d)d=v;
  }
  return d<4f;
 }
 int trayGrip=-1;
 bool OnCover(int i){
  if(!bench||!bath||MemberVR(bath,"sonicBathView")==null)return false;
  var lid=MemberVR(ReadProp(bath,"Cover"),"targetTransform") as Transform;
  if(!lid||!lid.gameObject.activeInHierarchy)return false;
  foreach(var r in lid.GetComponentsInChildren<MeshRenderer>()){
   var box=r.bounds;box.Expand(.045f);
   if(r.enabled&&box.IntersectRay(rays[i],out float d)&&d>0&&d<4)return true;
  }
  return false;
 }
 Component TrayPart(int i,bool lid=false){
  if(!bench||!bath||!bath.gameObject.activeInHierarchy||MemberVR(bath,"sonicBathView")==null||!(MemberVR(bath,"insertedElements") is System.Collections.IDictionary parts)||parts.Count==0||
     !Flag(ReadProp(bath,"Cover"),"IsOpen")||Flag(bath,"IsAnimationActive"))return null;
  Component best=null;float min=lid?float.MaxValue:.145f;
  foreach(Component piece in parts.Keys){
   if(!piece||Flag(piece,"IsBlocked"))continue;
   var p=piece.transform.position;var ray=rays[i];float distance=Vector3.Dot(p-ray.origin,ray.direction);
   if(distance<=0||distance>4)continue;
   float score=Vector3.Distance(p,ray.GetPoint(distance));
   if(score<min){min=score;best=piece;}
  }
  return best;
 }
 bool WorkHit(int i,out Component target,out int kind,out float dist){
  target=null;kind=0;dist=0;
  if(!hands[i].pose||heldByVr||ownedPart||painting!=null)return false;
  ScanWorkshop();
  if(paintKit&&ModelHit(i,out dist)){
   target=MemberVR(paintKit,"clickableTrigger") as Component;
   if(target){kind=1;return true;}
  }
  object controls=bath&&bath.gameObject.activeInHierarchy&&MemberVR(bath,"sonicBathView")!=null?ReadProp(bath,"TriggerController"):null;
  for(int n=1;n<=3;n++){
   Component t=n==1?(paintKit&&Flag(paintKit,"IsDevicePainterAvailable")?MemberVR(paintKit,"clickableTrigger") as Component:null):MemberVR(controls,n==2?"buttonTrigger":"bodyTrigger") as Component;
   if(!t||!t.gameObject.activeInHierarchy)continue;
   var c=MemberVR(t,"triggerCollider") as Collider;
   if(n==1&&!c)c=t.GetComponent<Collider>();
   if(!c||!c.enabled||!c.gameObject.activeInHierarchy)continue;
   var bounds=c.bounds;bounds.Expand(n==3?.035f:n==2?.065f:.045f);
   if(!bounds.IntersectRay(rays[i],out float d)||d<=0||d>4f)continue;
   if(n!=2&&Physics.Raycast(rays[i],out var wall,d)&&wall.distance+.12f<d)continue;
   target=t;kind=n;dist=d;return true;
  }
  return false;
 }
 bool PreviewWorkshop(int i){
  bool hit=WorkHit(i,out var obj,out var kind,out var d);
  if(kind!=1&&kind!=2&&!heldByVr&&painting==null){
   var piece=TrayPart(i);
   if(piece){LightRay(i);if(lines[i]){lines[i].SetPosition(1,piece.transform.position);lines[i].startColor=lines[i].endColor=Color.cyan;}return true;}
  }
  if(!hit)return false;
  AimStation(i,obj,d);
  if(kind==1&&lines[i])lines[i].startColor=lines[i].endColor=Color.cyan;
  return true;
 }
 void WorkshopInput(bool blocked){
  if(trayGrip>=0){
   if(blocked||!hands[trayGrip].pose||!hands[trayGrip].grip||(!ownedPart&&Time.frameCount-takeFrame>2))trayGrip=-1;
   else{hands[trayGrip].pressed=true;hands[trayGrip].grip=false;}
  }
  if(hintPiece&&(blocked||!bench||Time.unscaledTime>hintUntil))ClearHelp();
  for(int i=0;i<2;i++){
   bool grab=hands[i].grip&&!lastGrip[i];lastGrip[i]=hands[i].grip;
   bool click=hands[i].pressed&&!lastPress[i];lastPress[i]=hands[i].pressed;
   if(blocked||!UseHands||mouseOnly||BillOpen||Time.frameCount-renderFrame>3||heldByVr||!hands[i].pose||painting!=null)continue;
   if(!grab&&!click)continue;
   if(HasHandTool&&!(i==1&&hands[1].primary))continue;
   try{
    bool hit=WorkHit(i,out var t,out int kind,out float toolDistance);
    if(kind==1&&grab&&!click)continue;
    if(kind==1&&click&&!hands[i].primary){
     var loose=LooseByTool(i,toolDistance);
     if(loose){cursorHand=i;takeFrame=pressFrame=Time.frameCount;takePart=null;looseTarget=loose;mouseUntil=0;continue;}
    }
    bool a=i==1&&hands[i].primary;
    bool lidGrab=grab&&(kind==3||kind==0&&OnCover(i));
    var piece=(click||lidGrab)&&kind!=1&&kind!=2?TrayPart(i,lidGrab):null;
    if(piece&&!a){
     if(lidGrab){trayGrip=i;hands[i].pressed=true;hands[i].grip=false;}
     cursorHand=i;takeFrame=pressFrame=Time.frameCount;looseTarget=null;takePart=piece;mouseUntil=0;continue;
    }
    if(a&&(piece||kind==3)&&bath){
     t=MemberVR(ReadProp(bath,"TriggerController"),"buttonTrigger") as Component;hit=t;kind=2;
    }
    if(!hit||kind!=1&&!click||!t||consumed==Time.frameCount)continue;
    if(kind==2&&Flag(bath,"IsAnimationActive"))continue;
    consumed=Time.frameCount;pressFrame=-100;
    Logger.LogInfo("VR workshop "+(kind==1?"painter":kind==3?"lid":"cleaner switch")+" hand "+i+" A="+a);
    if(kind==1){toolHand=cursorHand=i;paintHand=-1;CallVR(t,"OnPointerClick",new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current));}else CallVR(t,"OnPointerClick");
   }catch(Exception ex){Logger.LogWarning("Workshop input "+ex);}
  }
 }
 Component looseTarget;
 bool AssistTray(object state){
  if(looseTarget&&Time.frameCount-takeFrame<=1&&hands[cursorHand].pressed){
   var loose=looseTarget;looseTarget=null;
   if(state.GetType()==picking){CallVR(state,"ResetSelectedProjection");CallVR(state,"ResetSelectedButton");}
   CallVR(state,"SetSelectedElement",loose);
   return MemberVR(state,"selectedElement") as Component==loose;
  }
  if(!takePart||!bath||Time.frameCount-takeFrame>1||!hands[cursorHand].pressed)return false;
  var part=takePart;takePart=null;
  if(!(MemberVR(bath,"insertedElements") is System.Collections.IDictionary parts)||!parts.Contains(part))return false;
  if(state.GetType()==picking){CallVR(state,"ResetSelectedProjection");CallVR(state,"ResetSelectedButton");}
  CallVR(state,"SetSelectedElement",part);
  if(MemberVR(state,"selectedElement") as Component!=part)return false;
  Logger.LogInfo("VR tray retrieval "+part.name);
  return true;
 }
 Component hintPiece,hintOwner;
 float hintUntil;
 bool priorGlow;
 void ClearHelp(){
  if(hintPiece&&!priorGlow)AccessTools.Property(hintPiece.GetType(),"IsHighlighted")?.SetValue(hintPiece,false,null);
  hintPiece=hintOwner=null;
 }
 Component RefreshRemoval(object state,Component part){
  if(!part||!Flag(part,"IsBlocked")||!Flag(part,"InSocket"))return part;
  var socketType=AccessTools.TypeByName("Restory.Gameplay.Elements.ElementSocket");
  var sockets=UnityEngine.Object.FindObjectsByType(socketType,FindObjectsSortMode.None);
  Component current=part;
  for(int depth=0;depth<16&&current;depth++){
   Component slot=null;
   foreach(Component s in sockets)if(MemberVR(s,"nestedElement") as Component==current){slot=s;break;}
   if(!slot)break;
   if(!Flag(slot,"IsBlocked")){
    if(Flag(current,"IsBlocked")&&Flag(current,"IsActivated"))CallVR(slot,"BlockerChanged");
    if(current==part||Flag(current,"IsBlocked")||!Flag(current,"IsActivated"))break;
    if(hintOwner==part&&hintPiece==current&&Time.unscaledTime<hintUntil){
     ClearHelp();CallVR(state,"SetSelectedElement",current);
     return MemberVR(state,"selectedElement") as Component;
    }
    ClearHelp();hintOwner=part;hintPiece=current;hintUntil=Time.unscaledTime+3f;
    priorGlow=Flag(current,"IsHighlighted");
    AccessTools.Property(current.GetType(),"IsHighlighted")?.SetValue(current,true,null);
    Logger.LogInfo("VR removable blocker "+current.name+" for "+part.name);
    break;
   }
   Component next=null;
   foreach(string name in new[]{"blockers","additionalBlockers"}){
    if(MemberVR(slot,name) is System.Collections.IEnumerable list)
     foreach(var item in list){next=MemberVR(item,"nestedElement") as Component;if(next)break;}
    if(next)break;
   }
   current=next;
  }
  return part;
 }

 bool surfaceReady,castingPaint;
 int paintHand=-1;
 Collider lastSurface;
 Ray sprayRay;
 void InstallSurfacePaint(){
  try{
   const string root="Restory.Gameplay.Equipment.";
   var multi=AccessTools.TypeByName(root+"ConcentricCirclesPaintingBrushMultiRaycaster");
   var single=AccessTools.TypeByName(root+"PaintingBrushSingleAndLineRaycaster");
   foreach(var method in new[]{AccessTools.Method(multi,"TryGetPaintingMultiRaycastResults"),AccessTools.Method(multi,"GetRayFromScreenPoint"),AccessTools.Method(single,"TryGetRaycastSegmentResult")})
    hooks.Patch(method,transpiler:Patch("ToolRayCalls"));
   surfaceReady=true;
   Logger.LogInfo("VR surface paint hooks ready");
  }catch(Exception e){Logger.LogWarning("Surface paint unavailable "+e);}
 }
 void SpraySurface(object mode,object painter,object brush,int hand){
  var projection=AccessTools.Field(brush.GetType(),"useScreenSpaceProjectionPainting");
  var smooth=AccessTools.Field(painter.GetType(),"useSmoothedMovement");
  var oldProjection=projection.GetValue(brush);
  var oldSmooth=smooth.GetValue(painter);
  try{
   projection.SetValue(brush,false);
   smooth.SetValue(painter,false);
   sprayRay=rays[hand];castingPaint=true;
   CallVR(painter,"Paint",MemberVR(mode,"disassembleToolCursor"),(Vector3)paintPixel);
  }finally{
   castingPaint=false;
   smooth.SetValue(painter,oldSmooth);
   projection.SetValue(brush,oldProjection);
  }
 }
 static void PaintTick(object __instance,ref Vector2 __1,ref bool __2){
  var s=self;if(!s||s.painting==null||s.workFault)return;
  try{
   if(!s.UseHands||s.mouseOnly){s.EndStrokeVR();s.paintHand=-1;return;}
   __2=false;
   if(s.paintMenu||s.open||s.paused){s.EndStrokeVR();s.paintHand=-1;return;}
   if(s.paintHand>=0&&(!s.hands[s.paintHand].pressed||!s.hands[s.paintHand].pose)){
    s.EndStrokeVR();s.paintHand=-1;
   }
   int i=s.paintHand>=0?s.paintHand:s.toolHand;

   if(s.hands[i].pose&&s.hands[i].pressed)s.paintHand=i;
   if(s.paintHand==i&&s.FaceSpray(__instance,i)){s.EndStrokeVR();return;}
   if(!s.hands[i].pose||!s.PaintTargetVR(__instance,i,out var h)){s.EndStrokeVR();return;}
   var painter=MemberVR(__instance,"devicePainter");
   var brush=MemberVR(painter,"paintingBrush");
   var cam=MemberVR(brush,"projectionCamera") as Camera;if(!cam)cam=Camera.main;
   if(!cam||cam.WorldToScreenPoint(h.point).z<=0){s.EndStrokeVR();return;}
   if(s.stroke!=null&&s.lastSurface!=h.collider)s.EndStrokeVR();
   __1=s.paintPixel=cam.WorldToScreenPoint(h.point);s.LightRay(i);
   if(s.lines[i]){s.lines[i].SetPosition(1,h.point);s.lines[i].startColor=s.lines[i].endColor=Color.cyan;}
   if(!s.hands[i].pressed){s.EndStrokeVR();return;}
   s.scopeFrame=Time.frameCount;s.usingRay=true;
   if(s.stroke==null){
    CallVR(__instance,"PressExecuteButton",__1);s.stroke=__instance;s.lastSurface=h.collider;
    s.Logger.LogInfo("VR paint "+h.collider.name+" hand="+i+" mode="+MemberVR(brush,"brushRaycastingMode")+" surface="+s.surfaceReady);
   }
   // The palette is hidden. Send one sample directly so desktop UI detection cannot swallow or duplicate it.
   if(s.surfaceReady)s.SpraySurface(__instance,painter,brush,i);
   else __2=true;
  }catch(Exception ex){s.workFault=true;s.Logger.LogWarning("Paint input "+ex);s.EndStrokeVR();}
 }
}








