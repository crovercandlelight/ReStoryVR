using System;
using System.Reflection;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityEngine;
using UnityEngine.XR;
using Valve.VR;
using K=UnityEngine.InputSystem.Keyboard;

public sealed partial class Calibration {
 [DllImport("user32.dll")] static extern short GetKeyState(int key);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr handle,out uint pid);
 [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
 static bool Foreground(){
  GetWindowThreadProcessId(GetForegroundWindow(),out uint pid);
  return pid==GetCurrentProcessId() && Application.isFocused;
 }
 static bool Held(int key)=>GetKeyState(key)<0;
 bool wasF6,wasEsc,edgeSeen,worldFailed,vrFocus,desktopFocus,xrUnavailable;
 int xrState,steamFailures;
 [DllImport("UnityOpenXR",EntryPoint="session_GetSessionState",CallingConvention=CallingConvention.Cdecl)]
 static extern void SessionState(out int previous,out int current);
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 bool Hotkey(int vk){
  if(!desktopFocus&&!vrFocus)return false;
  return GetAsyncKeyState(vk)<0||(desktopFocus&&Held(vk));
 }
 bool HeadsetFocus(){
  if(!XRSettings.isDeviceActive)return false;
  if(!xrUnavailable){
   try{SessionState(out int prior,out xrState);if(xrState!=0)return xrState==5;}
   catch(Exception e){xrUnavailable=true;Logger.LogWarning("XR focus query: "+e.Message);}
  }
  return Steam.Focused();
 }
 bool UseHands=>vrFocus||(desktopFocus&&xrState==0&&XRSettings.isDeviceActive);

 float until=-1,retry;
 int lastNative=-100,escAt=-100;
 string diag="Waiting for devices",eventText="Startup";
 object pause;
 bool wasShown;
 void Hook(string target,string method,string callback,bool prefix=false){
  try{
   var orig=AccessTools.Method(AccessTools.TypeByName(target),method);
   var patch=new HarmonyMethod(typeof(Calibration),callback);
   hooks.Patch(orig,prefix?patch:null,prefix?null:patch);
   Logger.LogInfo("Patched "+method);
  }catch(Exception e){Logger.LogWarning(method+" unavailable: "+e.Message);}
 }
 void InstallHooks(){
  InstallDestinations();
  Hook("Restory.PostProcessing.PauseGameStateBlurEffectApplier","ResolveStateChanged","AllowBlur",true);
  Hook("Restory.Gameplay.GameView.CameraDirectionSwitcher","CheckMainDirection","AllowEdge",true);
  Hook("Restory.Infrastructure.StateMachine.MainMenuState","Enter","Menu");
  const string p="Restory.Gameplay.OverlayActivators.PauseMenuActivator";
  Hook(p,"Initialize","Register");Hook(p,"Dispose","Forget");
  Hook(p,"ShowWindow","NativeAction");Hook(p,"HideWindow","NativeAction");
  Hook("Restory.EventSystems.ExitEvents.ExitEventDispatcher","ResolveExitButtonJustPressed","Exiting",true);
 }
 static bool AllowEdge(){
  if(!self||!self.ready||!UnityEngine.XR.XRSettings.isDeviceActive)return true;
  if(!self.edgeSeen){self.edgeSeen=true;self.Logger.LogInfo("VR side-edge suppression active");}
  return false;
 }
 static void Menu(){if(self){self.startup=false;self.mainScreen=true;self.shopOffset=Vector3.zero;}}
 static void Register(object __instance){if(self){self.deskKnown=false;self.anchored=false;self.pause=__instance;self.Logger.LogInfo("Pause handler ready");}}
 static void Forget(object __instance){if(self&&ReferenceEquals(self.pause,__instance))self.pause=null;}
 static void NativeAction(){if(self)self.lastNative=Time.frameCount;}
 static void Exiting(object __instance){
  if(self&&HasHandler(__instance))self.lastNative=Time.frameCount;
 }
 static object Field(object o,string n)=>AccessTools.Field(o.GetType(),n).GetValue(o);
 static bool HasHandler(object o)=>(bool)AccessTools.Method(o.GetType(),"ContainsHandler").Invoke(o,null);
 bool Showing(){
  var menu=Field(pause,"pauseMenu");
  return (bool)AccessTools.Property(menu.GetType(),"IsShown").GetValue(menu,null);
 }
 void Escape(bool tapped){
  if(tapped){
   Logger.LogInfo("Escape detected, panel="+open+" shop="+(pause!=null));
   if(open){Close(false);return;}
   if(pause!=null&&!HasHandler(Field(pause,"exitEventDispatcher"))){
    wasShown=Showing();escAt=Time.frameCount;
   }
  }
  // Give the native dispatcher two frames. Never pop a second overlay.
  if(escAt<0||Time.frameCount-escAt<2)return;
  int sent=escAt;escAt=-100;
  if(pause==null||open||lastNative>=sent-1||!Foreground()||Showing()!=wasShown||
    HasHandler(Field(pause,"exitEventDispatcher")))return;
  var name=wasShown?"HideWindow":"ShowWindow";
  AccessTools.Method(pause.GetType(),name).Invoke(pause,null);
  Logger.LogInfo("Escape fallback "+name+" shown="+Showing());
 }
 void Scan(out Hand l,out Hand r,out bool toggle,out bool desktopMode){
  l=new Hand(XRNode.LeftHand);r=new Hand(XRNode.RightHand);
  bool focus=desktopFocus=Foreground();vrFocus=HeadsetFocus();var k=K.current;
  bool f=Hotkey(0x75)||(focus&&k!=null&&k.f6Key.isPressed);
  bool e=focus&&(Held(0x1b)||(k!=null&&k.escapeKey.isPressed));
  bool f6=f&&!wasF6,esc=e&&!wasEsc;wasF6=f;wasEsc=e;
  try{Escape(esc);}catch(Exception ex){escAt=-100;Logger.LogWarning("Pause fallback: "+ex.Message);}
  float now=Time.unscaledTime;
  if(now>=retry&&(!l.pose||!r.pose||!l.hasClick||!r.hasClick||!l.hasTrigger||!r.hasTrigger)
     &&UnityEngine.XR.XRSettings.isDeviceActive){
   try{if(!Steam.Read(ref l,ref r))retry=now+3;}
   catch(Exception ex){retry=now+Math.Min(15,2*++steamFailures);if(steamFailures<5)Logger.LogWarning("Steam input retry: "+ex.Message);}
  }
  UnityButtons(ref l,ref r);
  if(UseHands)ReadBridge(ref l,ref r);
  if(!UseHands){l=new Hand();r=new Hand();}
  bool both=l.click&&r.click;
  bool sticks=both&&!chord&&UseHands;chord=both;


  toggle=f6||sticks;desktopMode=f6;
  if(toggle){
   eventText=f6?"F6":"L3 + R3";
   until=-1;
   Logger.LogInfo("Toggle "+eventText+" open="+open);
  }else if(open&&until>=0&&now>=until){until=-1;Close(false);}
  diag="L "+l.State+"    R "+r.State+"    "+(focus?"PC":"bg")+(vrFocus?" +VR":" XR"+xrState)+(mouseOnly?" MOUSE":"")+"    "+eventText;
  if(diag!=last){Logger.LogInfo(diag);last=diag;}
 }
 // Use the OpenVR binding shipped with UUVR only if Unity XR lacks hand data.
 // Convert both hands to headset-relative space in the same tracking universe.
 static class Steam {
  static CVRSystem sys;
  static bool noCombined;
  static bool own;
  static uint token;
  static TrackedDevicePose_t[] poses=new TrackedDevicePose_t[64];
  static Vector3 Position(HmdMatrix34_t m)=>new Vector3(m.m3,m.m7,-m.m11);
  static Quaternion Rotation(HmdMatrix34_t m)=>Quaternion.LookRotation(
   new Vector3(-m.m2,-m.m6,m.m10),new Vector3(m.m1,m.m5,-m.m9));
  public static bool Focused(){
   if(sys==null)return false;
   try{var c=OpenVR.Compositor;return c!=null&&c.GetCurrentSceneFocusProcess()==GetCurrentProcessId()&&sys.IsInputAvailable();}
   catch{return false;}
  }
  public static bool Read(ref Hand left,ref Hand right){
   if(sys==null){
    if(OpenVR.GetInitToken()!=0)sys=OpenVR.System;
    if(sys==null){
     EVRInitError error=EVRInitError.None;
     sys=OpenVR.Init(ref error,EVRApplicationType.VRApplication_Background);
     if(sys==null)throw new InvalidOperationException(error.ToString());
     own=true;
    }
    token=OpenVR.GetInitToken();self.Logger.LogInfo("SteamVR input interface ready");
   }
   if(token!=OpenVR.GetInitToken())throw new InvalidOperationException("Runtime changed");
   sys.GetDeviceToAbsoluteTrackingPose(ETrackingUniverseOrigin.TrackingUniverseStanding,0,poses);
   ReadHand(ETrackedControllerRole.LeftHand,ref left);
   ReadHand(ETrackedControllerRole.RightHand,ref right);
   
   return true;
  }
  static void ReadHand(ETrackedControllerRole role,ref Hand h){
   uint i=sys.GetTrackedDeviceIndexForControllerRole(role);
   if(i==0||i>=poses.Length||!poses[i].bDeviceIsConnected)return;
   var state=new VRControllerState_t();
   var samplePose=new TrackedDevicePose_t();
   uint size=(uint)Marshal.SizeOf(typeof(VRControllerState_t));
   bool ok=false;
   if(!noCombined)try{ok=sys.GetControllerStateWithPose(ETrackingUniverseOrigin.TrackingUniverseStanding,i,ref state,size,ref samplePose);}
   catch(Exception ex){noCombined=true;self.Logger.LogWarning("Legacy pose fallback: "+ex.Message);}
   if(ok||sys.GetControllerState(i,ref state,size)){
    ulong buttons=state.ulButtonPressed;
    int idx=LayoutVR.Stick(sys,i);var axis=LayoutVR.Axis(state,idx);
    h.grip|=(buttons&4UL)!=0;h.primary|=(buttons&128UL)!=0;h.secondary|=(buttons&2UL)!=0;
    h.click|=(buttons&(1UL<<(32+idx)))!=0;
    h.aimOnly|=idx!=1&&state.rAxis1.x>=.20f;h.pressed|=idx!=1&&(state.rAxis1.x>.62f||state.rAxis1.x<.01f&&(buttons&(1UL<<33))!=0);
    h.hasClick=h.hasTrigger=true;h.steam=true;
    if(h.stick.sqrMagnitude<.01f)h.stick=new Vector2(axis.x,axis.y);
   }
   if(!h.pose&&poses[i].bPoseIsValid&&poses[0].bPoseIsValid){
    var head=poses[0].mDeviceToAbsoluteTracking;var hand=poses[i].mDeviceToAbsoluteTracking;
    var basis=HeadRotation()*Quaternion.Inverse(Rotation(head));
    h.pos=HeadPosition()+basis*(Position(hand)-Position(head));
    h.rot=basis*Rotation(hand);h.pose=true;h.steam=true;
   }
  }
  public static void Release(){if(own&&token==OpenVR.GetInitToken())OpenVR.Shutdown();sys=null;own=false;}
 }
}
















