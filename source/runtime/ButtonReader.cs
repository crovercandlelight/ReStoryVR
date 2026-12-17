using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Valve.VR;

// A separate SteamVR client with no scene, action manifest or keyboard access.
// Only output the two controller masks, and exit with the owning game.
class ButtonReader {
 static string lib;
 [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern IntPtr LoadLibraryW(string name);
 static int Main(string[] args){
  try{
   if(args.Length!=2)return 1;
   lib=Path.GetFullPath(args[1]);
   AppDomain.CurrentDomain.AssemblyResolve+=(sender,e)=>{
    if(new AssemblyName(e.Name).Name=="Uuvr.XR.OpenVR")return Assembly.LoadFrom(Path.Combine(lib,"Uuvr.XR.OpenVR.dll"));
    return null;
   };
   if(args[0]=="--probe")return Probe();
   if(args[0]=="--check"){
    string dll=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Steam\steamapps\common\SteamVR\bin\win64\openvr_api.dll");
    if(LoadLibraryW(dll)==IntPtr.Zero)throw new Exception("SteamVR DLL unavailable in default Steam folder");
    return CheckControllers();
   }
   using(var game=Process.GetProcessById(int.Parse(args[0]))){
    if(!game.ProcessName.Equals("Restory",StringComparison.OrdinalIgnoreCase))return 2;
    string runtime=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Steam\steamapps\common\SteamVR\bin\win64\openvr_api.dll");
    if(LoadLibraryW(runtime)==IntPtr.Zero)throw new Exception("SteamVR DLL unavailable");
    return Read(game);
   }
  }catch(Exception ex){Console.WriteLine("ERR "+ex.GetBaseException().Message);return 3;}
 }
 [MethodImpl(MethodImplOptions.NoInlining)]
 static int Probe(){
  var state=new VRControllerState_t();state.ulButtonPressed=1UL<<33;
  if(Mask(state)!=1)return 4;
  state.ulButtonPressed=1UL<<32;if(Mask(state)!=2)return 5;
  state.ulButtonPressed=1UL<<34;if(Mask(state)!=4)return 6;
  state.ulButtonPressed=0;state.rAxis1.x=.8f;if(Mask(state)!=1)return 7;
  state.rAxis1.x=.5f;if(Mask(state)!=512)return 29;state.rAxis1.x=0;state.rAxis0.y=.7f;if(Mask(state)!=32)return 9;
  state.rAxis0.y=-.8f;state.ulButtonPressed=1UL<<34;if(Mask(state)!=68)return 10;
  state.rAxis0.y=.1f;if(Mask(state)!=4)return 11;
  state.rAxis0.x=-.8f;if(Mask(state)!=260)return 12;
  state.rAxis0.x=.8f;if(Mask(state)!=132)return 13;
  
  for(int n=0;n<5;n++){
   int[] map={1,3,3,0,0};map[n]=2;
   if(LayoutVR.Select(map)!=n)return 21;
   state=new VRControllerState_t();state.ulButtonPressed=1UL<<(32+n);
   if(Mask(state,n)!=2)return 22;
  }
  state.rAxis2.x=.85f;state.ulButtonPressed=0;
  if(Mask(state,2)!=128||Mask(state,0)!=4)return 23;
  state.rAxis0.y=-.9f;state.ulButtonPressed=134;
  if(Mask(state,2)!=156)return 24;
  if(LayoutVR.Select(new int[]{0,0,0,1,0})!=3)return 25;
  Console.WriteLine("Button masks OK, state bytes "+Marshal.SizeOf(typeof(VRControllerState_t)));
  return 0;
 }
 static int Mask(VRControllerState_t s,int stick=0){ var axis=LayoutVR.Axis(s,stick);
  ulong bits=s.ulButtonPressed;
  int value=0;
  if(stick!=1){if(s.rAxis1.x>.62f||s.rAxis1.x<.01f&&(bits&(1UL<<33))!=0)value|=1;else if(s.rAxis1.x>=.20f)value|=512;}
  if((bits&(1UL<<(32+stick)))!=0)value|=2;
  if((bits&(1UL<<2))!=0||stick!=2&&((bits&(1UL<<34))!=0||s.rAxis2.x>.65f))value|=4;
  if((bits&(1UL<<7))!=0)value|=8;
  if((bits&(1UL<<1))!=0)value|=16;
  if(axis.y>.35f)value|=32;
  if(axis.y<-.35f)value|=64;
  if(axis.x>.35f)value|=128;
  if(axis.x<-.35f)value|=256;
  return value;
 }
 static int Poll(CVRSystem sys,ETrackedControllerRole role){
  uint i=sys.GetTrackedDeviceIndexForControllerRole(role);
  if(i==0||i>=64)return -1;
  var state=new VRControllerState_t();
  return sys.GetControllerState(i,ref state,(uint)Marshal.SizeOf(typeof(VRControllerState_t)))?Mask(state,LayoutVR.Stick(sys,i)):-1;
 }
 [MethodImpl(MethodImplOptions.NoInlining)]
 static int CheckControllers(){
  var error=EVRInitError.None;
  var sys=OpenVR.Init(ref error,EVRApplicationType.VRApplication_Background);
  if(sys==null){Console.WriteLine("SteamVR "+error);return 8;}
  try{
   Console.WriteLine("45 seconds. On BOTH controllers squeeze trigger, grip, click stick, press both face buttons and move stick in all four directions.");
   string[] labels={"Trigger","StickClick","Grip","A/X","B/Y","Up","Down","Right","Left"};
   int[] seen={0,0};var clock=Stopwatch.StartNew();
   while(clock.ElapsedMilliseconds<45000){
    for(int h=0;h<2;h++){
     int m=Poll(sys,h==0?ETrackedControllerRole.LeftHand:ETrackedControllerRole.RightHand);
     if(m<0)continue;
     for(int bit=0;bit<9;bit++)if((m&~seen[h]&(1<<bit))!=0)Console.WriteLine((h==0?"Left ":"Right ")+labels[bit]);
     seen[h]|=m;
    }
    if(seen[0]==511&&seen[1]==511){Console.WriteLine("All legacy input signals observed. Verify mappings and tracking in game.");return 0;}
    Thread.Sleep(12);
   }
   for(int h=0;h<2;h++)for(int bit=0;bit<9;bit++)if((seen[h]&(1<<bit))==0)Console.WriteLine("Missing "+(h==0?"Left ":"Right ")+labels[bit]);
   return 10;
  }finally{OpenVR.Shutdown();}
 }
 [MethodImpl(MethodImplOptions.NoInlining)]
 static int Read(Process parent){
  var error=EVRInitError.None;
  var sys=OpenVR.Init(ref error,EVRApplicationType.VRApplication_Background);
  if(sys==null){Console.WriteLine("ERR SteamVR "+error);return 8;}
  try{
   Console.WriteLine("READY");int prev=-1,ticks=0;
   while(!parent.HasExited){
    int left=Poll(sys,ETrackedControllerRole.LeftHand),right=Poll(sys,ETrackedControllerRole.RightHand);
    int pair=(left+1)|((right+1)<<10);
    if(pair!=prev||++ticks>=10){Console.WriteLine(pair);prev=pair;ticks=0;}
    Thread.Sleep(9);
   }
  }finally{OpenVR.Shutdown();}
  return 0;
 }
}






