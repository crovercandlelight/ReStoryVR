using System;
using HarmonyLib;
using UnityEngine;
public sealed partial class Calibration {
 object intro,hints;
 Component dispatcher;
 bool mainScreen,paused,oldB,oldY,startup=true;
 Camera darkCam;
 CameraClearFlags oldFlags;
 Color oldColor;
 void InstallActions(){
  const string logo="Restory.UserInterface.GUI_LogosIntroSequence", help="Restory.Gameplay.Disassemble.Tooltips.DisassembleTooltipService";
  Hook(logo,"StartSequence","IntroStart");
  Hook(logo,"OnDisable","IntroEnd");
  Hook(help,"Initialize","HintStart");Hook(help,"Dispose","HintEnd");
  Hook("Restory.EventSystems.ExitEvents.ExitEventDispatcher","Initialize","Dispatcher");
  Hook("Restory.Infrastructure.StateMachine.MainMenuState","Exit","LeaveMenu");
  Hook("Restory.Gameplay.Equipment.TrashCan","Initialize","RememberCan");
  Hook(Parts+"DraggingDisassembleState","OnRecycleResponse","ReportRecycle",true);
  Hook("Restory.Gameplay.Equipment.TrashCan","ResolveDiscardableObjectStartDrag","BinStart");
  Hook("Restory.Gameplay.Equipment.TrashCan","ResolveObjectStopDrag","BinStop");
 }
 static void IntroStart(object __instance){if(self){self.bootDone=true;self.intro=__instance;}}
 static void IntroEnd(){if(self)self.intro=null;}
 static void HintStart(object __instance){if(self)self.hints=__instance;}
 static void HintEnd(){if(self)self.hints=null;}
 static void Dispatcher(object __instance){if(self)self.dispatcher=__instance as Component;}
 static void LeaveMenu(){if(self)self.mainScreen=false;}
 void Darken(Component vr){
  if(!startup||darkCam||covered)return;
  var c=cameraInUse.GetValue(vr,null) as Camera;
  if(!c)return;
  darkCam=c;oldFlags=c.clearFlags;oldColor=c.backgroundColor;
  c.backgroundColor=Color.black;c.clearFlags=CameraClearFlags.SolidColor;
 }
 void RestoreDark(){
  if(darkCam){darkCam.backgroundColor=oldColor;darkCam.clearFlags=oldFlags;}darkCam=null;
 }
 float nextBack=-1f;
 int backBudget;
 void Buttons(Hand l,Hand r){
  bool b=r.secondary&&!oldB,y=l.secondary&&!oldY;
  oldB=r.secondary;oldY=l.secondary;
  paused=pause!=null&&!pauseError&&Showing();
  bool canRepeat=r.secondary&&r.pose&&UseHands&&!mouseOnly&&bench&&!returning&&!open&&!paused&&!mainScreen&&!dialogue&&!dayPage&&!heldByVr&&intro==null&&!y;
  if(!canRepeat)nextBack=-1f;
  else if(b){nextBack=Time.unscaledTime+.55f;backBudget=12;}
  else if(nextBack>=0&&Time.unscaledTime>=nextBack&&backBudget>0&&stickerDrag==null){
   nextBack=Time.unscaledTime+.32f;backBudget--;
   object handler=pause!=null?Field(pause,"exitEventDispatcher"):(dispatcher?dispatcher:null);
   if(handler!=null&&HasHandler(handler))
    InvokeButton(AccessTools.Method(handler.GetType(),"ResolveExitButtonJustPressed"),handler);
   return;
  }
  if(stickerDrag!=null||!UseHands||heldByVr||(!b&&!y))return;
  if(open){if(b)Close(false);return;}
  if(b&&intro!=null){
   AccessTools.Method(intro.GetType(),"SkipWholeSequence").Invoke(intro,null);
   Logger.LogInfo("B skip logos");return;
  }
  object exit=pause!=null?Field(pause,"exitEventDispatcher"):(dispatcher?dispatcher:null);
  if(exit!=null&&(b||paused)&&HasHandler(exit)){
   InvokeButton(AccessTools.Method(exit.GetType(),"ResolveExitButtonJustPressed"),exit);
   Logger.LogInfo("VR back");return;
  }
  if(pause!=null&&(y||b&&paused)){
   if(exit!=null&&HasHandler(exit))return;
   AccessTools.Method(pause.GetType(),paused?"HideWindow":"ShowWindow").Invoke(pause,null);
   paused=Showing();Logger.LogInfo("VR pause "+paused);return;
  }
  if(b&&hints!=null&&!mainScreen&&!paused&&!startup)
   InvokeButton(AccessTools.Method(hints.GetType(),"ResolveGetTooltipButtonPressed"),hints);
 }
}




