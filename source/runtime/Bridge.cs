using System;
using System.Diagnostics;
using System.IO;
public sealed partial class Calibration {
 Process reader;
 readonly object gate=new object();
 bool started;
 string message;
 int pair=-1,stamp,previous=-2;
 void Receive(object sender,DataReceivedEventArgs e){
  lock(gate){
   if(int.TryParse(e.Data,out int n)&&n>=0&&n<=1048575){pair=n;stamp=Environment.TickCount;}
   else {if(e.Data==null)pair=-1;if(message==null||e.Data!=null)message=e.Data??"Reader closed";}
  }
 }
 static void Merge(ref Hand h,int code){
  if(code<1||code>1023)return;
  int mask=code-1;h.aimOnly|=(mask&512)!=0;
  if((mask&384)!=0)h.stick.x=(mask&128)!=0?1:-1;
  if((mask&96)!=0)h.stick.y=(mask&32)!=0?1:-1;
  h.hasClick=h.hasTrigger=true;h.grip|=(mask&4)!=0;h.primary|=(mask&8)!=0;h.secondary|=(mask&16)!=0;
  h.click|=(mask&2)!=0;h.pressed|=(mask&1)!=0;
 }
 void ReadBridge(ref Hand l,ref Hand r){
  if(!started){
   started=true;
   try{
    string dir=BepInEx.Paths.PluginPath;
    var info=new ProcessStartInfo(Path.Combine(dir,"ReStoryButtons-0187.exe"),
      Process.GetCurrentProcess().Id+" \""+Path.Combine(dir,"uuvr-mono-modern")+"\""){
      CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,WindowStyle=ProcessWindowStyle.Hidden};
    reader=new Process{StartInfo=info};reader.OutputDataReceived+=Receive;
    reader.Start();reader.BeginOutputReadLine();
   }catch(Exception ex){Logger.LogWarning("SteamVR reader unavailable: "+ex.Message);}
  }
  int n;string report;
  lock(gate){n=unchecked((uint)(Environment.TickCount-stamp))<450?pair:-1;report=message;message=null;}
  if(report!=null)Logger.LogInfo("SteamVR reader "+report);
  int left=n<0?0:n&1023,right=n<0?0:n>>10;
  if(n!=previous){Logger.LogInfo("SteamVR masks L="+(left-1)+" R="+(right-1));previous=n;}
  Merge(ref l,left);Merge(ref r,right);
 }
}





