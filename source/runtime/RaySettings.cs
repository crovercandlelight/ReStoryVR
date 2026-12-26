using System;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using System.Runtime.InteropServices;
public sealed partial class Calibration {
 readonly float[,] tuning=new float[2,4];
 readonly ConfigEntry<float>[,] raySaved=new ConfigEntry<float>[2,4];
 ConfigEntry<bool> linkEntry;
 static readonly string[] desc={"Pitch","Yaw","Length","Thickness"};
 static readonly float[] low={-90,-45,50,1},high={90,45,500,5},factory={-36,0,403,2};
 static readonly string[] suffix={"°","°"," cm"," mm"};
 bool linked,page,mouseDown,wasVisible,gotCursor,mouseMoving;
 int edit,mouseRow=-1;
 CursorLockMode oldLock;
 UnityEngine.UI.Text title;
 RectTransform[] tracks=new RectTransform[7];
 RectTransform mouseDot;
 Vector2 mousePt,lastMouse;
 void SetupRays(){
  linkEntry=Config.Bind<bool>("Ray settings","Link hands",true,"Edit both hands together");
  for(int h=0;h<2;h++)for(int i=0;i<4;i++)
   raySaved[h,i]=Config.Bind<float>(h==0?"Left ray":"Right ray",desc[i],factory[i],suffix[i]);
  LoadRays();
 }
 void LoadRays(){
  linked=linkEntry.Value;
  for(int h=0;h<2;h++)for(int i=0;i<4;i++)
   tuning[h,i]=Mathf.Clamp(raySaved[linked?0:h,i].Value,low[i],high[i]);
 }
 void SaveRays(){
  linkEntry.Value=linked;
  for(int h=0;h<2;h++)for(int i=0;i<4;i++)raySaved[h,i].Value=tuning[h,i];
 }
 // Keep the pointing basis fixed while editing its own angles.
 float dragPitch,dragYaw,dragStartX,dragStartValue;
 Quaternion Adjust(int id,Quaternion pose){
  if(open&&page&&id==owner&&drag>=0&&drag<2)
   return pose*Quaternion.Euler(-dragPitch,dragYaw,0);
  return pose*Quaternion.Euler(-tuning[id,0],tuning[id,1],0);
 }
 float Range(int id)=>tuning[id,2]*.01f;
 float Width(int id)=>tuning[id,3]*.001f;
 float Value(int i)=>page?tuning[edit,i]:v[i];
 float Lo(int i)=>page?low[i]:min[i];
 float Hi(int i)=>page?high[i]:max[i];
 string Row(int i){
  if(!page)return names[i]+"   "+v[i].ToString("0")+units[i];
  if(i<4)return desc[i]+"   "+Value(i).ToString("0")+suffix[i];
  if(i==4)return linked?"[x] Link both hands":"[  ] Link both hands";
  if(i==5)return "Reset ray settings";
  return "Negative pitch aims down";
 }
 string Button(int i)=>i==2?(page?"View":"Rays"):page&&i<2?(i==0?"Left":"Right"):buttons[i];
 void Changed(){until=-1;}
 void Change(int i,float value){
  Changed();
  if(page&&i>=4)return;
  float f=Mathf.Clamp(Mathf.Round(value),Lo(i),Hi(i));
  if(page){tuning[edit,i]=f;if(linked)tuning[1-edit,i]=f;}
  else if(f!=v[i]){v[i]=f;if(i>=5)Preview();}
 }
 void Slide(int i,float t){if(!page||i<4)Change(i,Mathf.Lerp(Lo(i),Hi(i),t));}
 bool Special(int n){
  Changed();
  if(n==9){page=!page;selected=0;owner=drag=mouseRow=-1;return true;}
  if(!page)return false;
  if(n==7||n==8){edit=n-7;selected=0;return true;}
  if(n==4){linked=!linked;if(linked)for(int i=0;i<4;i++)tuning[1-edit,i]=tuning[edit,i];return true;}
  if(n==5){for(int i=0;i<4;i++)Change(i,factory[i]);return true;}
  return n==6;
 }
 static bool AllowBlur()=>!self||!self.ready||!UnityEngine.XR.XRSettings.isDeviceActive;
 // Map Win32 client coordinates to the same 860 x 676 layout in both views.
 [StructLayout(LayoutKind.Sequential)] struct XY{public int x,y;}
 [StructLayout(LayoutKind.Sequential)] struct Area{public int left,top,right,bottom;}
 [DllImport("user32.dll")] static extern bool GetCursorPos(out XY pos);
 [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr win,ref XY pos);
 [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr win,out Area a);
 static float UIScale=>Mathf.Max(.1f,Mathf.Min(1f,(Screen.width-16)/860f,(Screen.height-16)/676f));
 void BeginMouse(){
  oldLock=Cursor.lockState;wasVisible=Cursor.visible;gotCursor=true;
  mouseDown=GetAsyncKeyState(1)<0;mouseRow=-1;mouseMoving=false;
 }
 void EndMouse(){
  if(gotCursor){Cursor.lockState=oldLock;Cursor.visible=wasVisible;gotCursor=false;}
  mouseRow=-1;
 }
 void PanelMouse(){
  if(!desktopFocus){mouseRow=-1;mouseDown=true;return;}
  Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
  var w=GetForegroundWindow();
  if(!GetCursorPos(out XY pt)||!ScreenToClient(w,ref pt)||!GetClientRect(w,out Area a)||a.right<=0||a.bottom<=0)return;
  Vector2 point=new Vector2(pt.x*(float)Screen.width/a.right-Screen.width*.5f,pt.y*(float)Screen.height/a.bottom-Screen.height*.5f)/UIScale;
  bool down=GetAsyncKeyState(1)<0;
  if((point-lastMouse).sqrMagnitude>.25f||down)mouseMoving=true;
  lastMouse=mousePt=point;
  bool inside=Mathf.Abs(point.x)<430&&Mathf.Abs(point.y)<338;
  if(mouseDot){mouseDot.gameObject.SetActive(inside&&mouseMoving);
   mouseDot.anchoredPosition=new Vector2(point.x,-point.y);}
  bool rising=down&&!mouseDown;mouseDown=down;
  if(!down){mouseRow=-1;return;}
  if(owner>=0)return;
  if(rising&&inside){
   int n=Hit(point);
   if(n>=0){selected=n;if(n>=7||(page&&n>=4)){Select(n);return;}
    if(point.x>=-145)mouseRow=n;
   }else if(!page&&point.y>248&&point.x>=-145)mouseRow=point.y<290?12:13;
  }
  if(mouseRow<0)return;
  Changed();float t=Mathf.Clamp01((point.x+126)/508f);
  if(mouseRow==12)panelDistance=Mathf.Lerp(.4f,2,t);
  else if(mouseRow==13)panelSize=Mathf.Lerp(50,180,t);
  else Slide(mouseRow,t);
 }
 void Desktop(){
  if(Event.current.type!=EventType.Repaint)return;
  var matrix=GUI.matrix;
  try{
   GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width*.5f,Screen.height*.5f,0),Quaternion.identity,Vector3.one*UIScale);
   GUI.Box(new UnityEngine.Rect(-430,-338,860,676),"ReStory VR   /   0.1.8.0");
   GUI.Box(new UnityEngine.Rect(-420,-308,840,38),Caption());
   GUI.Box(new UnityEngine.Rect(-420,-266,840,34),diag);
   for(int i=0;i<7;i++){
    float y=-189+52*i;
    GUI.Box(new UnityEngine.Rect(-416,y-19,264,38),(selected==i?"> ":"")+Row(i));
    if(!page||i<4)Bar(y,Mathf.InverseLerp(Lo(i),Hi(i),Value(i)));
   }
   for(int i=0;i<5;i++)GUI.Box(new UnityEngine.Rect((i-2)*163-76,182,152,54),Button(i));
   if(page)GUI.Box(new UnityEngine.Rect(-400,258,800,45),"Select Left or Right. Unlink for separate adjustments. F6 cancels.");
   else{
    GUI.Label(new UnityEngine.Rect(-400,256,235,32),"Panel distance "+Mathf.Round(panelDistance*100)+" cm");
    Bar(270,Mathf.InverseLerp(.4f,2,panelDistance));
    GUI.Label(new UnityEngine.Rect(-400,291,235,32),"Panel size "+Mathf.Round(panelSize)+"%");
    Bar(305,Mathf.InverseLerp(50,180,panelSize));
   }
   if(mouseMoving)GUI.DrawTexture(new UnityEngine.Rect(mousePt.x-4,mousePt.y-4,8,8),PointerDisc());
  }finally{GUI.matrix=matrix;}
 }
 string Caption()=>page?"Rays   /   "+(linked?"Linked":edit==0?"Left hand":"Right hand"):"Seated calibration";
 static void Bar(float y,float f){
  GUI.DrawTexture(new UnityEngine.Rect(-126,y-1,508,2),Texture2D.whiteTexture);
  GUI.DrawTexture(new UnityEngine.Rect(-133+508*f,y-14,14,28),Texture2D.whiteTexture);
 }
}








