using UnityEngine;
using UnityEngine.XR;
using HarmonyLib;
using System.Collections;
public sealed partial class Calibration {
 object dragContext;
 bool cupSnap;
 Vector3 cupGoal;
 static void CupAim(ref bool __2){
  var s=self;
  if(!InScope()||!s.bench||!s.ownedPart||s.dragContext==null)return;
  var state=s.dragContext;
  var cleaner=Field(state,"elementCleaner") as Component;
  bool eligible=cleaner&&cleaner.gameObject.activeInHierarchy&&
    AccessTools.Property(cleaner.GetType(),"DraggingElementInitialCleaningData")?.GetValue(cleaner,null)!=null;
  bool next=false;
  if(!s.VRDestination(state)&&eligible&&!(bool)Field(state,"isOverInventory")&&!(bool)Field(state,"isOverSonicBath")&&!(bool)Field(state,"isOverDevice")){
   var holder=Field(cleaner,"holderPoint") as Transform;
   var ray=s.rays[s.cursorHand];
   var cup=cleaner.GetComponent<Collider>();
   if(!holder)holder=Field(cleaner,"elementDragMouseTooltipPoint") as Transform;
   if(holder||cup){
    s.cupGoal=cup&&cup.enabled?cup.bounds.center:holder.position;
    float along=Vector3.Dot(s.cupGoal-ray.origin,ray.direction);
    next=(bool)Field(state,"isOverCleaner")||(along>.03f&&along<s.Range(s.cursorHand)&&
      Vector3.Distance(ray.GetPoint(along),s.cupGoal)<(s.cupSnap ? .115f : .085f));
   }
  }
  if(s.destination!=0)__2=true;
  if(next!=s.cupSnap){
   s.ClearTint();s.cupSnap=next;
   if(next){
    s.Logger.LogInfo("VR cleaning cup snap "+s.cupGoal);
    InputDevices.GetDeviceAtXRNode(s.cursorHand==0?XRNode.LeftHand:XRNode.RightHand).SendHapticImpulse(0,.35f,.065f);
   }
  }
  if(next){
   AccessTools.Field(state.GetType(),"isOverCleaner").SetValue(state,true);
   __2=true; // Native equipment path clears the assembly preview and keeps release validation.
  }
 }
 Component lastSocket;
 bool latched;
 static bool RayDistance(Component __0,object ___elementProjectionData,float ___appearanceDistance,ref float __result){
  var s=self;
  if(!InScope()||!s.ownedPart||!s.bench)return true;
  __result=float.MaxValue;
  if(!__0||!Flag(__0,"IsAvailable")||___elementProjectionData==null)return false;
  var offset=(Vector3)AccessTools.Property(___elementProjectionData.GetType(),"ElementAttachmentPosition").GetValue(___elementProjectionData,null);
  var target=__0.transform.TransformPoint(offset);
  var ray=s.rays[s.cursorHand];
  float along=Vector3.Dot(target-ray.origin,ray.direction);
  if(along<=0||along>s.Range(s.cursorHand))return false;
  float miss=Vector3.Distance(ray.GetPoint(along),target);
  // Scale controller miss to the game's native projection threshold.
  float radius=s.lastSocket==__0 ? .076f:.060f;
  __result=___appearanceDistance*miss/radius;
  return false;
 }
 static void SocketCue(object __instance,IList ___availableSockets){
  var s=self;if(!InScope()||!s.ownedPart||!s.bench)return;
  if(s.destination!=0){s.lastSocket=null;return;}
  if(s.cupSnap){
   s.lastSocket=null;
   if(s.initial is Component part&&part)part.transform.position=s.cupGoal;
   s.BinFeedback(true,false,true);
   var beam=s.lines[s.cursorHand];
   if(beam){beam.SetPosition(1,s.cupGoal);beam.startColor=beam.endColor=new Color(.06f,.5f,1f);}
   return;
  }
  bool ok=false;
  if(___availableSockets!=null)foreach(Component socket in ___availableSockets)
   if(socket&&Flag(socket,"IsAvailable")){ok=true;break;}
  if(!s.latched){
   s.latched=true;s.Logger.LogInfo("VR part has matching socket: "+ok);
  }
  s.BinFeedback(ok,true);
  var selected=AccessTools.Property(__instance.GetType(),"SelectedSocket").GetValue(__instance,null) as Component;
  if(ok&&!selected&&___availableSockets.Count==1){
   var only=(Component)___availableSockets[0];
   var data=Field(__instance,"elementProjectionData");
   if(data!=null)s.ShowRing(only.transform.TransformPoint((Vector3)AccessTools.Property(data.GetType(),"ElementAttachmentPosition").GetValue(data,null)),.035f);
  }
  if(selected&&selected!=s.lastSocket){
   s.Logger.LogInfo("VR release ready "+selected.name);
   InputDevices.GetDeviceAtXRNode(s.cursorHand==0?XRNode.LeftHand:XRNode.RightHand).SendHapticImpulse(0,.4f,.07f);
  }
  s.lastSocket=selected;
  if(selected&&s.lines[s.cursorHand])s.lines[s.cursorHand].startColor=s.lines[s.cursorHand].endColor=Color.green;
 }
}









