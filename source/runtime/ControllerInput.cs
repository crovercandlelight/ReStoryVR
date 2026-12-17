using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
public sealed partial class Calibration{
 bool inputUnavailable;
 bool[] fromUnity=new bool[2];
 bool wasF8,simulating;
 int simulatedHand;
 void UnityButtons(ref Hand left,ref Hand right){
  if(inputUnavailable)return;
  try{
   foreach(var device in InputSystem.devices){
    if(!(device is XRController)||!device.enabled)continue;
    int id=-1;
    foreach(var usage in device.usages){
     if(usage==CommonUsages.LeftHand)id=0;
     if(usage==CommonUsages.RightHand)id=1;
    }
    if(id<0)continue;
    var t=device.TryGetChildControl<AxisControl>("trigger");
    var b=device.TryGetChildControl<ButtonControl>("triggerPressed")??device.TryGetChildControl<ButtonControl>("triggerButton");
    var c=device.TryGetChildControl<ButtonControl>("thumbstickClicked")??device.TryGetChildControl<ButtonControl>("primary2DAxisClick")??device.TryGetChildControl<ButtonControl>("joystickClicked");
    var a=device.TryGetChildControl<Vector2Control>("thumbstick")??device.TryGetChildControl<Vector2Control>("primary2DAxis");
    if(!fromUnity[id]){fromUnity[id]=true;Logger.LogInfo("Unity XR input "+id+" "+device.layout+" trigger="+(t!=null||b!=null)+" click="+(c!=null));}
    Hand h=id==0?left:right;
    h.primary|=device.TryGetChildControl<ButtonControl>("primaryButton")?.isPressed==true;
    h.secondary|=device.TryGetChildControl<ButtonControl>("secondaryButton")?.isPressed==true;
    h.grip|=device.TryGetChildControl<ButtonControl>("gripPressed")?.isPressed==true;
    if(t!=null||b!=null){h.hasTrigger=true;h.aimOnly|=t!=null&&t.ReadValue()>=.20f;h.pressed|=t!=null?t.ReadValue()>.62f:b.isPressed;}
    if(c!=null){h.hasClick=true;h.click|=c.isPressed;}
    if(a!=null&&h.stick.sqrMagnitude<.01f)h.stick=a.ReadValue();
    if(id==0)left=h;else right=h;
   }
  }catch(Exception ex){inputUnavailable=true;Logger.LogWarning("Unity controller fallback: "+ex.Message);}
 }
 void Simulate(ref Hand l,ref Hand r,bool blocked){
  bool f8=Hotkey(0x77);
  if(f8&&!wasF8&&!blocked&&!mouseOnly&&!heldByVr&&UseHands&&pause!=null){
   simulatedHand=cursorHand;
   if(!(simulatedHand==0?l.pose:r.pose))simulatedHand=1-simulatedHand;
   if(simulatedHand==0?l.pose:r.pose){
    simulating=true;armed=true;
    Logger.LogInfo("F8 down on "+(simulatedHand==0?"left":"right"));
   }
  }
  wasF8=f8;
  if(!simulating)return;
  cursorHand=simulatedHand;
  if(simulatedHand==0){l.hasTrigger=true;l.pressed=f8;}
  else{r.hasTrigger=true;r.pressed=f8;}
  if(!f8&&!heldByVr){simulating=false;Logger.LogInfo("F8 released");}
 }
}




