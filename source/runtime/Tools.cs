using System;
using System.Reflection;
using System.Reflection.Emit;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
public sealed partial class Calibration {
 Type toolTile;
 bool cleaning,usingTool;
 int toolClick=-100;
 Vector3 brushCenter;
 void InstallTools(){
  try{

   var clean=AccessTools.TypeByName(Parts+"CleaningDisassembleState");
   toolTile=AccessTools.TypeByName("Restory.UI.Presenters.CleaningToolsSelectionWindow.GUI_CleaningTool");
   hooks.Patch(AccessTools.Method(clean,"Enter"),postfix:Patch("StartTools"));
   hooks.Patch(AccessTools.Method(clean,"Exit"),prefix:Patch("StopTools"));
   hooks.Patch(AccessTools.Method(clean,"OnUpdate"),prefix:Patch("ToolUpdate"),finalizer:Patch("ClearScope"));
   Logger.LogInfo("VR tool menu ready");
  }catch(Exception e){Logger.LogWarning("VR tool menu setup failed: "+e);}
  try{
   var brush=AccessTools.TypeByName("Restory.Gameplay.Equipment.CleanerBrush");
   var hitMethod=AccessTools.Method(brush,"CollectBrushHits",new[]{typeof(Vector3)})!=null
    ?"CollectBrushHits":"ExecuteMultiRaycastCleanOperation";
   Logger.LogInfo("VR brush target "+hitMethod);
   foreach(var n in new[]{hitMethod,"ExecuteSoldering","GetRayFromScreenPoint"})
    hooks.Patch(AccessTools.Method(brush,n),transpiler:Patch("ToolRayCalls"));
   var gd=AccessTools.TypeByName("Restory.Gameplay.GameCursor.GameCursorDetector");
   hooks.Patch(AccessTools.Method(gd,"TryToDetect",new[]{typeof(Vector3),typeof(LayerMask),typeof(RaycastHit).MakeByRefType()}),transpiler:Patch("ToolRayCalls"));
   Logger.LogInfo("VR cleaning and solder rays ready");
  }catch(Exception e){Logger.LogWarning("VR brush ray setup failed: "+e);}
 }
 static IEnumerable<CodeInstruction> ToolRayCalls(IEnumerable<CodeInstruction> instructions,MethodBase __originalMethod){
  var camera=AccessTools.Method(typeof(Camera),"ScreenPointToRay",new[]{typeof(Vector3)});
  var replacement=AccessTools.Method(typeof(Calibration),__originalMethod.Name=="GetRayFromScreenPoint"?"BrushOffset":"BrushMain");
  int count=0;
  foreach(var step in instructions){
   if(step.Calls(camera)){step.opcode=OpCodes.Call;step.operand=replacement;count++;}
   yield return step;
  }
  if(count!=1)throw new MissingMethodException("Unexpected brush camera call count");
 }
 Ray SurfaceRay(Camera cam,Vector3 pixel){
  if(((Vector2)pixel-paintPixel).sqrMagnitude<.0001f)return sprayRay;
  var center=cam.ScreenPointToRay(paintPixel).direction;
  return new Ray(sprayRay.origin,Quaternion.FromToRotation(center,sprayRay.direction)*cam.ScreenPointToRay(pixel).direction);
 }
 static Ray BrushMain(Camera camera,Vector3 pixel){
  var s=self;
  if(s&&s.castingPaint)return s.SurfaceRay(camera,pixel);
  if(!InScope()||!s.cleaning)return camera.ScreenPointToRay(pixel);
  s.brushCenter=pixel;return s.rays[s.cursorHand];
 }
 static Ray BrushOffset(Camera camera,Vector3 pixel){
  var s=self;
  if(s&&s.castingPaint)return s.SurfaceRay(camera,pixel);
  if(!InScope()||!s.cleaning)return camera.ScreenPointToRay(pixel);
  var ray=s.rays[s.cursorHand];
  var from=camera.ScreenPointToRay(s.brushCenter).direction;
  var to=camera.ScreenPointToRay(pixel).direction;
  return new Ray(ray.origin,Quaternion.FromToRotation(from,ray.direction)*to);
 }
 static void StartTools(object __instance){
  if(!self)return;
  self.cleanTarget=ReadProp(Field(__instance,"elementCleaner"),"TargetMeshCollider") as Collider;self.EndPart();self.cleaning=true;self.progressPanel=Field(__instance,"cleanerPanel") as Component;self.toolWindow=Field(__instance,"cleaningToolsSelectionWindow") as Behaviour;self.pressFrame=-100;self.armed=false;
 }
 static void StopTools(){
  if(!self)return;
  self.cleaning=false;self.selectedToolVR=null;self.ReleaseDock();self.progressPanel=null;self.toolWindow=null;
  if(self.usingTool)self.heldByVr=false;
  self.usingTool=false;self.armed=false;self.pressFrame=-100;
 }
 static void ToolUpdate(object __instance){
  var s=self;if(!s||!s.cleaning)return;
  BeforeWork(__instance);
  try{
   if(!s.hands[1].primary&&s.cursorHand!=s.toolHand){s.pressFrame=-100;s.cursorHand=s.toolHand;}
   var h=s.hands[s.toolHand];
   s.selectedToolVR=ReadProp(Field(__instance,"cleaningToolSelectionService"),"CurrentlySelectedTool") as UnityEngine.Object;
   s.ironHit=false;
   if(InScope()&&!s.hands[1].primary&&Flag(Field(__instance,"solderingService"),"InSolderingMode")&&s.selectedToolVR&&s.selectedToolVR.GetType().Name=="SolderingToolInfo")s.AimIronVR();
   if(s.usingTool&&(!InScope()||!h.pressed||s.hands[1].primary)){
    s.usingTool=s.heldByVr=false;s.armed=false;
    InvokeButton(AccessTools.Method(__instance.GetType(),"ResolveButtonJustReleased"),__instance);
    return;
   }
   if(s.hands[1].primary||!InScope()||s.usingTool||!h.pressed||Time.frameCount-s.pressFrame>1||s.toolClick==s.pressFrame)return;
   s.pressFrame=-100;
   var cleaner=Field(__instance,"elementCleaner");
   var col=AccessTools.Property(cleaner.GetType(),"TargetMeshCollider").GetValue(cleaner,null) as Collider;
   if(!s.ironHit&&col&&col.enabled&&!col.bounds.IntersectRay(s.rays[s.cursorHand]))return;
   s.usingTool=s.heldByVr=true;
   s.Logger.LogInfo("VR tool down "+s.cursorHand);
   InvokeButton(AccessTools.Method(__instance.GetType(),"ResolveButtonJustPressed"),__instance);
  }catch(Exception ex){StopTools();s.Logger.LogWarning("Tool interaction stopped: "+ex);}
 }
}








