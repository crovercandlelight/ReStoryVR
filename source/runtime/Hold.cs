using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
public sealed partial class Calibration {
 static IEnumerable<CodeInstruction> AddHold(IEnumerable<CodeInstruction> instructions){
  var code=new List<CodeInstruction>(instructions);
  int index=-1;
  for(int i=1;i<code.Count;i++){
   var call=code[i].operand as MethodInfo;
   if(call==null||call.Name!="GetButton"||call.ReturnType!=typeof(bool)||
      call.DeclaringType.FullName!="Restory.Gameplay.PlayerInput.IPlayerInput"||
      !code[i-1].LoadsConstant(71))continue;
   if(index>=0)throw new InvalidOperationException("Multiple hold checks");
   index=i;
  }
  if(index<0)throw new MissingMethodException("Drag hold check changed");
  code.Insert(index+1,new CodeInstruction(OpCodes.Ldarg_1));
  code.Insert(index+2,new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(Calibration),"IncludeHold")));
  return code;
 }
 static bool IncludeHold(bool native,object selected){
  var s=self;
  if(!s||!s.ready||!s.heldByVr||selected==null)return native;
  // The game may swap the device for its packaged form while starting a drag.
  if(s.cash)s.initial=selected;
  if(s.takingBoxItem&&!ReferenceEquals(selected,s.initial)&&selected is Component taken){
   s.initial=taken;s.PrepareZone(taken);
   s.Logger.LogInfo("VR container pickup "+taken.name);
  }
  if(s.startingDevice&&ShopDevice(s.initial))s.initial=selected;
  if(!ReferenceEquals(selected,s.initial))return native;
  s.Logger.LogInfo("VR drag accepted, native hold="+native);
  return true;
 }
 Transform quad,renderOwner;
 Vector3 localPos,anchorPos,originalScale;
 Quaternion localRot,anchorRot;
 bool anchored,pauseError;
 static void CacheQuad(GameObject ____vrUiQuad){
  if(self&&____vrUiQuad)self.quad=____vrUiQuad.transform;
 }
 void CenterPause(Transform t){
  if(!quad||pauseError)return;
  try{
   bool pauseVisible=pause!=null&&Showing();
   int mode=pauseVisible?1:inventoryOpen?2:BillOpen?3:pcOpen?4:paintMenu?5:0;
   if(open||mode==0){anchored=false;return;}
   if(renderOwner)return;
   originalScale=quad.localScale;localPos=quad.localPosition;localRot=quad.localRotation;
   if(!anchored||layout!=mode){
    layout=mode;
    LocateDesk();
    anchorPos=mode==5?BenchPanel(-.39f,.32f):pauseVisible?BenchPanel(0,.49f):mode==3?BenchPanel(.46f,.36f):BenchPanel(-.36f,.54f);
    anchorRot=Quaternion.LookRotation(anchorPos-t.position,Vector3.up);if(mode==4)MonitorPose(t);
    if(mode==2){var inventorySpot=anchorPos;MonitorPose(t);anchorPos=inventorySpot;}anchored=true;
    Logger.LogInfo((pauseVisible?"Pause center ":"Inventory center ")+anchorPos);
   }
   renderOwner=t;quad.SetPositionAndRotation(anchorPos,anchorRot);
   var dim=quad.lossyScale;
   if(Mathf.Abs(dim.x)>.001f&&Mathf.Abs(dim.y)>.001f){
    float k=Mathf.Min(1.328f/Mathf.Abs(dim.x),.832f/Mathf.Abs(dim.y));
    if(mode==5)FitPaintMenu(dim,ref k);
    if(mode==2){k*=2.4f;FitInventory(dim,ref k);}
    if(mode==3){k=.8f;AlignPanel(paper,dim,k);}
    if(mode==4){k=bench ? .70f : 1f;var vpc=Field(pcScreen,"view");if(vpc!=null){var group=Field(vpc,"canvasGroup") as Component;if(group){AlignPanel(group.transform as RectTransform,dim,k);HidePcWash(group.transform);}}}
    quad.localScale=new Vector3(originalScale.x*k,originalScale.y*k,originalScale.z);
   }
  }catch(Exception ex){pauseError=true;Logger.LogWarning("Pause centering disabled: "+ex.Message);}
 }

 readonly System.Collections.Generic.List<UnityEngine.UI.Image> washes=new System.Collections.Generic.List<UnityEngine.UI.Image>();
 UnityEngine.UI.Image[] washCandidates;
 Transform washRoot;
 float washNext;
 void HidePcWash(Transform group){
  var root=group.GetComponentInParent<Canvas>();if(!root)return;
  var rt=root.rootCanvas.transform as RectTransform;if(!rt)return;
  if(washRoot!=rt||washCandidates==null||Time.unscaledTime>=washNext){
   washRoot=rt;washNext=Time.unscaledTime+1;washCandidates=rt.GetComponentsInChildren<UnityEngine.UI.Image>(false);
  }
  foreach(var im in washCandidates){
   if(!im||!im.gameObject.activeInHierarchy)continue;
   if(!im.enabled||im.sprite||im.color.a<=0||im.color.a>.5f||im.transform.IsChildOf(group))continue;
   var name=im.name.ToLowerInvariant();
   if(!(name=="bg"||name.Contains("background")||name.Contains("blocker")))continue;
   if(!RectInfo(im.rectTransform,out var c,out var size)||size.x<.94f||size.y<.94f)continue;
   washes.Add(im);im.enabled=false;
  }
 }
 void RestoreQuad(Transform t){
  if(renderOwner!=t)return;
  foreach(var im in washes)if(im)im.enabled=true;washes.Clear();renderOwner=null;
  if(quad){quad.localScale=originalScale;quad.localPosition=localPos;quad.localRotation=localRot;}
 }
 void InstallHold(){
  try{
   hooks.Patch(AccessTools.Method(dragType,"Enter"),transpiler:Patch("AddHold"));
   Logger.LogInfo("VR drag check ready");
  }catch(Exception e){Logger.LogError("Drag check unavailable: "+e);}
  try{
   hooks.Patch(AccessTools.Method(AccessTools.TypeByName("Uuvr.VrUi.VrUiManager"),"Update"),postfix:Patch("CacheQuad"));
  }catch(Exception e){Logger.LogWarning("Pause centering unavailable: "+e);}
 }
}









