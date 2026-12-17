using Valve.VR;
using System;
static class LayoutVR {
 static int[] layouts=new int[64];
 static int[] frames=new int[64];
 public static int Select(int[] types){
  int pad=-1;
  for(int i=0;i<5;i++){if(types[i]==2)return i;if(types[i]==1&&pad<0)pad=i;}
  return pad<0?0:pad;
 }
 public static int Stick(CVRSystem sys,uint id){
  int now=Environment.TickCount;
  if(layouts[id]==0||unchecked((uint)(now-frames[id]))>5000){
   int[] types=new int[5];
   for(int n=0;n<5;n++){
    var err=ETrackedPropertyError.TrackedProp_Success;
    types[n]=sys.GetInt32TrackedDeviceProperty(id,(ETrackedDeviceProperty)((int)ETrackedDeviceProperty.Prop_Axis0Type_Int32+n),ref err);
    if(err!=ETrackedPropertyError.TrackedProp_Success)types[n]=0;
   }
   int pick=Select(types);
   if(layouts[id]!=pick+1)Console.WriteLine("Controller "+id+" axes "+string.Join(",",types)+" stick "+pick);
   layouts[id]=pick+1;frames[id]=now;
  }
  return layouts[id]-1;
 }
 public static VRControllerAxis_t Axis(VRControllerState_t s,int i){
  switch(i){case 1:return s.rAxis1;case 2:return s.rAxis2;case 3:return s.rAxis3;case 4:return s.rAxis4;default:return s.rAxis0;}
 }
}
