using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

class Workshop:Form{
 const string URL="https://github.com/crovercandlelight/ReStoryVR/releases/latest/download/ReStoryVR.update";
 const string dll="ReStoryVR.dll",helper="ReStoryButtons-0187.exe",receipt="Candlelight.update";
 string root;
 string FileAt(string name)=>Path.Combine(root,"plugins",name);
 string ConfigFile=>Path.Combine(root,"config","roger.restory.calibration.cfg");
 string[] embedded;
 NumericUpDown alpha,width,tilt;
 Label status;
 Panel page;
 static string Hash(byte[] x){using(var s=SHA256.Create())return BitConverter.ToString(s.ComputeHash(x)).Replace("-","");}
 static string[] Verify(string raw){
  var a=raw.Split('|');
  if(a.Length!=4)throw new IOException("Invalid update file.");
  using(var k=new RSACryptoServiceProvider(new CspParameters(24))){
   k.PersistKeyInCsp=false;k.FromXmlString("<RSAKeyValue><Modulus>vXQh1AeF4/8OrIY7Xa4C7hc2aZfJ3FADOcrBazb1Mb/5sXVkXJhDrzb2nJEEwzmFPhbnBjrtNlPgALJL08jQK4tmfa41/I4b2vueLjx4+kFiLXxGZPS/6GbYDqy2EBBsJ2Ukd1mwjkT7qYjN6fYOJOklG/ihMqUaZkOi4FiYL0xTBzsc4DQ/Gk471avJUjuwgE+ndgyNEWmdnxnolZ6UMMZKmn3Pl2/ScCoMb1QcptGYdYmv+bTi/QudxXa6WMVF4bAJRD9nDQHCxCVjb1/aWiVwJ0d3InWXWeY0RTHdp4qs/HDxJF6dxKOh6bsAWAjnXSKdhl3RkrzO1VFTKiWtFpbCWF75zpCVtOpw6R6SaK1wkwcIqSX3Razr8q/Gq44y3eIjBoZwiICXrPuadXDEHfIyG+lj73l0fDB1JCBpA4JJmKQKySoSlTKYr3dvpDVOK2dOplX1txAAg+yMoMpJZynWOuCHKAIhLri4GMuVyoI54cgLkpLp9bKNW5bGLvPh</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>");
   if(!k.VerifyData(Encoding.ASCII.GetBytes(string.Join("|",a.Take(3))),"SHA256",Convert.FromBase64String(a[3])))throw new IOException("Update signature rejected.");
  }
  Version.Parse(a[0]);return a;
 }
 const string Rai="https://raicuparta.com/rai-pal/";
 static string Profiles=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"raicuparta","rai-pal","data","installed-mods");
 static bool IsGame(string path){
  try{
   using(var stream=File.Open(Path.Combine(path,"LogOutput.log"),FileMode.Open,FileAccess.Read,FileShare.ReadWrite))
   using(var r=new StreamReader(stream)){
    var line=r.ReadLine()??"";
    return line.Contains("BepInEx")&&line.IndexOf(" - Restory (",StringComparison.OrdinalIgnoreCase)>=0;
   }
  }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
 }
 static string Missing(string dir){
  if(string.IsNullOrEmpty(dir))return "ReStory profile not found. Open Setup to get started.";
  if(!File.Exists(Path.Combine(dir,"core","BepInEx.dll"))||!File.Exists(Path.Combine(dir,"core","BepInEx.Preloader.dll")))return "BepInEx missing or incomplete. Reinstall UUVR with its dependencies in Rai Pal.";
  if(!File.Exists(Path.Combine(dir,"plugins","uuvr-mono-modern","Uuvr.dll"))||!File.Exists(Path.Combine(dir,"patchers","uuvr-mono-modern","Uuvr.Patcher.dll")))return "UUVR missing or incomplete. Install UUVR for ReStory in Rai Pal.";
  return null;
 }
 static bool Ready(string dir)=>Missing(dir)==null;
 static string[] FindProfiles(string baseDir){
  if(!Directory.Exists(baseDir))return new string[0];
  return Directory.GetDirectories(baseDir).Select(x=>Path.Combine(x,"bepinex","BepInEx")).Where(IsGame).ToArray();
 }
 void Scan(){
  var matches=FindProfiles(Profiles);
  if(matches.Length>1){status.Text="Several ReStory profiles found. Choose the correct BepInEx folder.";return;}
  if(matches.Length==1)root=matches[0];
  if(Ready(root))LoadOptions();else status.Text=Missing(root);
 }
 const string Instructions=@"1. Download Rai Pal for Windows from the official page below. Extract the ZIP and open Rai Pal.

2. Select ReStory in Rai Pal. If it is missing, add the game using Restory.exe from its Steam folder.

3. Install UUVR for ReStory. Accept the required BepInEx dependency. Rai Pal selects the matching versions.

4. Launch ReStory once through Rai Pal, reach the menu and close the game. This creates the log used to identify your profile.

5. Return here and click Scan again, then Install & save. Launch through Rai Pal for VR.

If detection fails, use Choose BepInEx folder and select the BepInEx folder for ReStory in Rai Pal's installed mods.";
 void Setup(){
  using(var f=new Form{Text="Candlelight   /   First-time setup",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(480,490),BackColor=page.BackColor,Font=new Font("Segoe UI",10),MinimizeBox=false,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
   var info=new TextBox{Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=f.BackColor,Text=Instructions.Replace("\r\n","\n").Replace("\n","\r\n"),ScrollBars=ScrollBars.Vertical,Bounds=new Rectangle(24,24,432,385),TabStop=false};
   var get=new Button{Text="Get Rai Pal for Windows",Bounds=new Rectangle(24,420,223,44),FlatStyle=FlatStyle.Flat,ForeColor=Color.White,BackColor=Color.FromArgb(42,94,103)};
   get.Click+=(s,e)=>{try{Process.Start(new ProcessStartInfo(Rai){UseShellExecute=true});}catch{MessageBox.Show(f,Rai);}};
   var scan=new Button{Text="Scan again",DialogResult=DialogResult.OK,Bounds=new Rectangle(260,420,196,44),FlatStyle=FlatStyle.Flat,ForeColor=Color.White,BackColor=Color.Sienna};
   f.Controls.AddRange(new Control[]{get,scan,info});
   if(f.ShowDialog(this)==DialogResult.OK)Scan();
  }
 }
 string[] Current(){
  if(string.IsNullOrEmpty(root)||!File.Exists(FileAt(dll)))return null;
  string h=Hash(File.ReadAllBytes(FileAt(dll)));
  if(h=="6E22EBD77C8B6867B1A46702E487873233EC5C2CEB1FF8695D7F07C457B30B76")return new[]{"0.1.7.83"};
  if(h=="94910E8D7CB8DAE629FD9452918116CBEAF8F749BEF7BFA912D07133CBDE18BC")return new[]{"0.1.7.84"};
  if(h==Hash(Convert.FromBase64String(embedded[1])))return embedded;
  if(File.Exists(FileAt(receipt))){
   var a=Verify(File.ReadAllText(FileAt(receipt)));
   if(h==Hash(Convert.FromBase64String(a[1])))return a;
  }
  throw new IOException("Unknown plugin version. No files replaced.");
 }
 static string Setting(List<string> lines,string section,string key,string value=null){
  int i=lines.FindIndex(s=>s.Trim()=="["+section+"]");
  if(i<0){if(value==null)return "";i=lines.Count;lines.Add("["+section+"]");}
  for(i++;i<lines.Count&&!lines[i].TrimStart().StartsWith("[");i++){
   var p=lines[i].Split('=');
   if(p.Length!=2||p[0].Trim()!=key)continue;
   if(value!=null)lines[i]=key+" = "+value;
   return p[1].Trim();
  }
  if(value!=null)lines.Insert(i,key+" = "+value);return "";
 }
 List<string> Settings()=>File.Exists(ConfigFile)?File.ReadAllLines(ConfigFile).ToList():new List<string>();
 void LoadOptions(){
  var c=Settings();
  Read(alpha,Setting(c,"Workshop","Hand opacity"),50);
  Read(width,Setting(c,"Left ray","Thickness"),3);
  Read(tilt,Setting(c,"Repair","Close tilt degrees"),12);
  var v=Current();
  status.Text=v==null?"VR loader found. Ready to install.":"Installed   "+v[0]+"     /     VR loader found";
 }
 void Read(NumericUpDown box,string text,int fallback){
  decimal val;if(!decimal.TryParse(text,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out val))val=fallback;
  box.Value=Math.Min(box.Maximum,Math.Max(box.Minimum,val));
 }
 void RemoveVr(string game){
  if(Process.GetProcessesByName("Restory").Length>0)throw new IOException("Close ReStory first.");
  if(Current()==null||!Ready(root))throw new IOException("Select the installed VR profile first.");
  string ini=Path.Combine(game,"doorstop_config.ini");
  if(!File.Exists(Path.Combine(game,"Restory.exe"))||!File.Exists(ini))throw new IOException("Choose the ReStory game folder.");
  string text=File.ReadAllText(ini);
  string target=Path.GetFullPath(Path.Combine(root,"core","BepInEx.Preloader.dll"));
  if(!text.Replace('/','\\').Split('\n').Any(s=>s.Trim().Equals("target_assembly="+target,StringComparison.OrdinalIgnoreCase))||!text.Contains("enabled=true"))throw new IOException("Loader belongs to another profile or is already disabled.");
  string dir=Path.Combine(root,"CandlelightBackups","Removed-"+Guid.NewGuid());
  Directory.CreateDirectory(dir);
  var moved=new Stack<string>();
  string temp=ini+Guid.NewGuid()+".tmp";
  try{
   File.WriteAllText(temp,text.Replace("enabled=true","enabled=false"));
   foreach(string f in new[]{dll,receipt,helper,"ReStoryButtons-0177.exe"}){
    if(!File.Exists(FileAt(f)))continue;
    File.Move(FileAt(f),Path.Combine(dir,f));moved.Push(f);
   }
   File.Replace(temp,ini,ini+".Candlelight-"+Guid.NewGuid()+".bak");
  }catch{
   foreach(var f in moved)File.Move(Path.Combine(dir,f),FileAt(f));
   throw;
  }finally{if(File.Exists(temp))File.Delete(temp);}
  status.Text="VR removed. Launch normally in Steam. Rai Pal can enable the loader again.";
 }
 void Apply(string[] pack,bool save){
  if(!Ready(root))throw new IOException("Select the ReStory BepInEx folder with UUVR installed.");
  if(Process.GetProcessesByName("Restory").Length>0)throw new IOException("Close ReStory before installing or saving.");
  var current=Current();
  var changes=new Dictionary<string,byte[]>();
  if(pack!=null){
   if(current!=null&&Version.Parse(pack[0])<Version.Parse(current[0]))throw new IOException("A newer build is already installed.");
   var reader=Convert.FromBase64String(pack[2]);
   if(File.Exists(FileAt(helper))&&Hash(File.ReadAllBytes(FileAt(helper)))!=Hash(reader))throw new IOException("Unrecognized controller helper.");
   changes[FileAt(helper)]=reader;changes[FileAt(dll)]=Convert.FromBase64String(pack[1]);
   changes[FileAt(receipt)]=Encoding.ASCII.GetBytes(string.Join("|",pack));
  }
  if(save){
   var c=Settings();
   Setting(c,"Workshop","Hand opacity",alpha.Value.ToString("0"));
   Setting(c,"Repair","Close tilt degrees",tilt.Value.ToString("0"));
   foreach(string side in new[]{"Left ray","Right ray"})Setting(c,side,"Thickness",width.Value.ToString("0"));
   changes[ConfigFile]=Encoding.UTF8.GetBytes(string.Join(Environment.NewLine,c)+Environment.NewLine);
  }
  string backup=Path.Combine(root,"CandlelightBackups",DateTime.Now.ToString("yyyyMMdd-HHmmss-ffff"));
  Directory.CreateDirectory(backup);
  var done=new Stack<string>();
  try{
   foreach(var p in changes){
    Directory.CreateDirectory(Path.GetDirectoryName(p.Key));
    string tmp=p.Key+"."+Guid.NewGuid()+".tmp";
    try{
     File.WriteAllBytes(tmp,p.Value);
     if(File.Exists(p.Key))File.Replace(tmp,p.Key,Path.Combine(backup,Path.GetFileName(p.Key)));
     else File.Move(tmp,p.Key);
     done.Push(p.Key);
     if(Hash(File.ReadAllBytes(p.Key))!=Hash(p.Value))throw new IOException("File verification failed.");
    }finally{if(File.Exists(tmp))File.Delete(tmp);}
   }
  }catch{
   foreach(var path in done){
    string prev=Path.Combine(backup,Path.GetFileName(path));
    if(File.Exists(prev))File.Copy(prev,path,true);else File.Delete(path);
   }
   throw;
  }
  LoadOptions();
 }
 Label Caption(string t,int y,int size,int h=34){
  var l=new Label{Text=t,Left=26,Top=y,Width=425,Height=h,Font=new Font("Segoe UI",size,FontStyle.Regular),ForeColor=Color.FromArgb(46,57,64)};
  page.Controls.Add(l);return l;
 }
 NumericUpDown Option(string t,int y,int min,int max,int val){
  Caption(t,y,11).Width=280;
  var n=new NumericUpDown{Left=338,Top=y,Width=86,Font=new Font("Segoe UI",11),Maximum=max,Minimum=min,Value=val};
  page.Controls.Add(n);return n;
 }
 Button ActionButton(string t,int x,int y,int w,Color c){
  var b=new Button{Left=x,Top=y,Width=w,Height=46,Text=t,FlatStyle=FlatStyle.Flat,BackColor=c,ForeColor=Color.White,Font=new Font("Segoe UI",10,FontStyle.Bold)};
  b.FlatAppearance.BorderSize=0;page.Controls.Add(b);return b;
 }
 void Run(Action a){try{a();}catch(Exception ex){status.Text=ex.Message;}}
 Workshop(string test=null){
  using(var s=new StreamReader(typeof(Workshop).Assembly.GetManifestResourceStream("bundle")))embedded=Verify(s.ReadToEnd());
  Text="Candlelight   /   ReStory VR";ClientSize=new Size(520,598);StartPosition=FormStartPosition.CenterScreen;
  FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;BackColor=Color.FromArgb(37,73,82);
  page=new Panel{Left=24,Top=24,Width=472,Height=550,BackColor=Color.FromArgb(255,243,215)};Controls.Add(page);
  Caption("C A N D L E L I G H T     /     WORKSHOP     "+embedded[0],20,9);
  Caption("ReStory VR",43,24,53);
  status=Caption("",101,10,51);
  alpha=Option("Ghost hands   /   opacity %",160,0,100,50);
  width=Option("Both rays   /   width in mm",204,1,5,3);
  tilt=Option("Repair view   /   tilt in degrees",248,0,20,12);
  var blue=Color.FromArgb(42,94,103);
  var install=ActionButton("Install & save".Replace("&","&&"),26,303,199,Color.FromArgb(165,73,38));
  var update=ActionButton("Check for updates",237,303,207,blue);
  var browse=ActionButton("Choose BepInEx folder",26,361,199,blue);
  var save=ActionButton("Save settings",237,361,207,blue);
  var remove=ActionButton("Remove VR mod",26,418,199,Color.FromArgb(116,62,47));
  remove.Click+=(s,e)=>Run(()=>{using(var picker=new FolderBrowserDialog()){
   picker.Description="Select the game folder containing Restory.exe";picker.ShowNewFolderButton=false;
   if(picker.ShowDialog()==DialogResult.OK&&MessageBox.Show("Back up and remove Candlelight VR and disable ALL Doorstop mods for this game? Launch from Steam afterwards. Saves are untouched.","Return to flat play",MessageBoxButtons.YesNo)==DialogResult.Yes)RemoveVr(picker.SelectedPath);
  }});
  var setup=ActionButton("Setup / Get Rai Pal",237,418,207,blue);setup.Click+=(s,e)=>Run(Setup);
  Caption("Launch through Rai Pal. First time? Click Setup.",478,10,26);
  const string coffeeUrl="https://ko-fi.com/crovercandlelight";
  var support=new LinkLabel{Left=26,Top=507,Width=418,Height=30,Text="Support Candlelight on Ko-fi",TextAlign=ContentAlignment.MiddleCenter,Font=new Font("Segoe UI",10,FontStyle.Bold),LinkColor=blue,ActiveLinkColor=Color.Sienna,AccessibleDescription=coffeeUrl};
  support.LinkClicked+=(s,e)=>Run(()=>Process.Start(new ProcessStartInfo(coffeeUrl){UseShellExecute=true}));
  page.Controls.Add(support);
  root=test;
  if(test==null)Run(Scan);else Run(LoadOptions);
  browse.Click+=(s,e)=>Run(()=>{using(var f=new FolderBrowserDialog()){
   f.Description="Select the BepInEx folder for ReStory";f.ShowNewFolderButton=false;
   if(f.ShowDialog()!=DialogResult.OK)return;
   if(!Ready(f.SelectedPath))throw new IOException(Missing(f.SelectedPath));
   if(!IsGame(f.SelectedPath))throw new IOException("Cannot verify ReStory. Launch it once via Rai Pal, then close it and try again.");
   root=f.SelectedPath;LoadOptions();
  }});
  install.Click+=(s,e)=>Run(()=>{if(!Ready(root)){Setup();return;}Apply(embedded,true);});
  save.Click+=(s,e)=>Run(()=>{if(Current()==null)throw new IOException("Install ReStory VR first.");Apply(null,true);status.Text="Settings saved. Restart the game to apply.";});
  update.Click+=async(s,e)=>{
   page.Enabled=false;
   try{
    if(!Ready(root))throw new IOException("Set up Rai Pal first.");
    status.Text="Checking Candlelight releases...";
    using(var web=new WebClient()){
     web.Headers["User-Agent"]="Candlelight-ReStoryVR";
     var data=await web.DownloadDataTaskAsync(new Uri(URL));
     var pack=Verify(Encoding.ASCII.GetString(data));
     var old=Current();
     if(Version.Parse(pack[0])<Version.Parse(embedded[0])||old!=null&&Version.Parse(pack[0])<=Version.Parse(old[0]))status.Text="No newer signed build found.";
     else if(MessageBox.Show("Install signed build "+pack[0]+"?","Candlelight",MessageBoxButtons.YesNo)==DialogResult.Yes)Apply(pack,false);
     else LoadOptions();
    }
   }catch(WebException){status.Text="Signed release unavailable. Check GitHub or your connection.";}
   catch(Exception ex){status.Text=ex.Message;}finally{page.Enabled=true;}
  };
 }
 [STAThread]static int Main(string[] args){
  Application.EnableVisualStyles();
  try{
   if(args.Length==1&&args[0]=="--detect")return FindProfiles(Profiles).Count(Ready)==1?0:25;
   if(args.Length>=1&&args[0]=="--test"){
    string tmp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Candlelight-"+Guid.NewGuid())).FullName;
    Directory.CreateDirectory(Path.Combine(tmp,"plugins","uuvr-mono-modern"));Directory.CreateDirectory(Path.Combine(tmp,"core"));
    File.WriteAllText(Path.Combine(tmp,"plugins","uuvr-mono-modern","Uuvr.dll"),"");File.WriteAllText(Path.Combine(tmp,"core","BepInEx.dll"),"");
    if(Ready(tmp))return 20;
    File.WriteAllText(Path.Combine(tmp,"core","BepInEx.Preloader.dll"),"");
    if(Ready(tmp))return 21;
    Directory.CreateDirectory(Path.Combine(tmp,"patchers","uuvr-mono-modern"));
    File.WriteAllText(Path.Combine(tmp,"patchers","uuvr-mono-modern","Uuvr.Patcher.dll"),"");
    if(!Ready(tmp))return 22;
    var sample=Directory.CreateDirectory(Path.Combine(tmp,"other-id","bepinex","BepInEx")).FullName;
    File.WriteAllText(Path.Combine(sample,"LogOutput.log"),"BepInEx 5 - Another (date)");
    if(FindProfiles(tmp).Length!=0)return 23;
    File.WriteAllText(Path.Combine(sample,"LogOutput.log"),"BepInEx 5 - Restory (date)");
    if(FindProfiles(tmp).Single()!=sample)return 24;
    using(var w=new Workshop(tmp)){
     if(args.Length==2){
      File.Copy(args[1],w.FileAt(dll));
      Directory.CreateDirectory(Path.GetDirectoryName(w.ConfigFile));
      File.WriteAllText(w.ConfigFile,"[Calibration]\r\nHeight = -71\r\n");
     }
     var link=w.page.Controls.OfType<LinkLabel>().Single();
     if(link.Bottom>w.page.Height||link.AccessibleDescription!="https://ko-fi.com/crovercandlelight"||w.page.Controls.OfType<Button>().Any(b=>b.Bounds.IntersectsWith(link.Bounds)))return 10;
     w.Apply(w.embedded,true);
     if(args.Length==2&&(!File.ReadAllText(w.ConfigFile).Contains("Height = -71")||!Directory.GetFiles(Path.Combine(tmp,"CandlelightBackups"),dll,SearchOption.AllDirectories).Any()))return 4;
     w.alpha.Value=42;w.Apply(null,true);
     if(w.alpha.Value!=42||w.Current()[0]!=w.embedded[0])return 2;
     try{Verify("1"+string.Join("|",w.embedded));return 3;}catch(IOException){}
     File.WriteAllText(Path.Combine(tmp,"Restory.exe"),"");
     File.WriteAllText(Path.Combine(tmp,"doorstop_config.ini"),"enabled=true\ntarget_assembly="+Path.Combine(tmp,"core","BepInEx.Preloader.dll"));
     w.RemoveVr(tmp);
     if(File.Exists(w.FileAt(dll))||!File.ReadAllText(Path.Combine(tmp,"doorstop_config.ini")).Contains("enabled=false"))return 9;
    }return 0;
   }
   Application.Run(new Workshop());return 0;
  }catch(Exception ex){if(args.Length==0)MessageBox.Show(ex.Message);return 1;}
 }
}






