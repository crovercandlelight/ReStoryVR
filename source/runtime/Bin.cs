using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.XR;
public sealed partial class Calibration {
 object bin;


 bool over,trash;
 Vector3 home;
 static void BinStart(object __instance){if(self){self.bin=__instance;RememberCan(__instance);}}
 static void BinStop(object __instance){if(self&&ReferenceEquals(self.bin,__instance)){self.bin=null;self.HideZone();}}
 void PrepareZone(Component item){
  trash=item&&item.GetComponent(AccessTools.TypeByName("Restory.Gameplay.InteractiveObjects.TrashObject"))!=null;
  if(!trash)return;
 }
 void HideZone(){ClearTint();over=trash=false;}
 void UpdateZone(){
  if(!trash||!heldByVr||!inDrag||!UseHands||paused||!hands[cursorHand].pose||
     (!ShredActive&&(bin==null||!Flag(bin,"IsActive")))){
   ClearTint();over=false;return;
  }
  home=BinStation();
  bool hit=NearRay(home,over?.20f:.16f);
  DrawBin(home,hit);
  BinFeedback(hit);
  if(hit&&!over){
   Logger.LogInfo("VR physical bin "+home);
   InputDevices.GetDeviceAtXRNode(cursorHand==0?XRNode.LeftHand:XRNode.RightHand).SendHapticImpulse(0,.35f,.07f);
  }
  over=hit;
  if(hit&&lines[cursorHand]){
   lines[cursorHand].SetPosition(1,home);
   lines[cursorHand].startColor=lines[cursorHand].endColor=Color.red;
  }
 }
 void DropAtZone(object state,object target){
  ClearTint();var can=ShredActive?shredder:bin;
  bool enter=trash&&over&&can!=null&&ReferenceEquals(target,initial)&&
   (bool)AccessTools.Property(can.GetType(),"IsActive").GetValue(can,null)&&
   !(bool)AccessTools.Property(can.GetType(),"IsDetected").GetValue(can,null);
  try{
   if(enter){
    Logger.LogInfo("VR trash release");
    AccessTools.Method(can.GetType(),"OnPointerEnter").Invoke(can,new object[]{null});
   }
   InvokeButton(drop,state);
  }finally{
   HideZone();
   if(enter)AccessTools.Method(can.GetType(),"OnPointerExit").Invoke(can,new object[]{null});
  }
 }
}





