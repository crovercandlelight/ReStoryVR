using System.IO.Compression;
using System.Text.RegularExpressions;
using Microsoft.Win32;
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

partial class Workshop:Form{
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
  if(!File.Exists(Path.Combine(dir,"core","BepInEx.dll"))||!File.Exists(Path.Combine(dir,"core","BepInEx.Preloader.dll")))return "BepInEx missing or incomplete. Run Install / Update VR.";
  if(!File.Exists(Path.Combine(dir,"plugins","uuvr-mono-modern","Uuvr.dll"))||!File.Exists(Path.Combine(dir,"patchers","uuvr-mono-modern","Uuvr.Patcher.dll")))return "UUVR missing or incomplete. Run Install / Update VR.";
  return null;
 }
 static bool Ready(string dir)=>Missing(dir)==null;
 string[] Current(){
  if(string.IsNullOrEmpty(root)||!File.Exists(FileAt(dll)))return null;
  string h=Hash(File.ReadAllBytes(FileAt(dll)));
  if(h=="6E22EBD77C8B6867B1A46702E487873233EC5C2CEB1FF8695D7F07C457B30B76")return new[]{"0.1.7.83"};
  if(h=="94910E8D7CB8DAE629FD9452918116CBEAF8F749BEF7BFA912D07133CBDE18BC")return new[]{"0.1.7.84"};
  if(h=="00BE3C298024FCA3C4682C117E8B5E1DEB67E871E07E420BA2D22969F3177E76")return new[]{"0.1.7.105"};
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
  Read(width,Setting(c,"Left ray","Thickness"),2);
  Read(tilt,Setting(c,"Repair","Close tilt degrees"),12);
  var v=Current();
  status.Text=v==null?"VR loader found. Ready to install.":"Installed   "+v[0]+"     /     VR loader found";
 }
 void Read(NumericUpDown box,string text,int fallback){
  decimal val;if(!decimal.TryParse(text,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out val))val=fallback;
  box.Value=Math.Min(box.Maximum,Math.Max(box.Minimum,val));
 }
 void Apply(string[] pack,bool save){
  if(!Ready(root))throw new IOException("Select the ReStory BepInEx folder with UUVR installed.");
  if(Process.GetProcessesByName("Restory").Length>0)throw new IOException("Close ReStory before installing or saving.");
  var current=Current();
  var changes=new Dictionary<string,byte[]>();
  if(pack!=null){
   if(current!=null&&Version.Parse(pack[0])<Version.Parse(current[0]))throw new IOException("A newer build is already installed.");
   var reader=Convert.FromBase64String(pack[2]);
   if(File.Exists(FileAt(helper))&&Hash(File.ReadAllBytes(FileAt(helper)))!=Hash(reader)&&Hash(File.ReadAllBytes(FileAt(helper)))!="9E5D7571CE56105510A7FE6BFEA8A6862420A5B27033A9165F8D4371AC754D07")throw new IOException("Unrecognized controller helper.");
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
 Workshop(bool test=false){
  using(var s=new StreamReader(typeof(Workshop).Assembly.GetManifestResourceStream("bundle")))embedded=Verify(s.ReadToEnd());
  Text="Candlelight   /   ReStory VR";ClientSize=new Size(520,598);StartPosition=FormStartPosition.CenterScreen;
  FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;BackColor=Color.FromArgb(37,73,82);
  page=new Panel{Left=24,Top=24,Width=472,Height=550,BackColor=Color.FromArgb(255,243,215)};Controls.Add(page);
  Caption("CANDLELIGHT    /    FULL RELEASE   /   "+embedded[0],20,9);
  Caption("ReStory VR",43,24,53);
  status=Caption("",101,10,51);
  alpha=Option("Ghost hands   /   opacity %",160,0,100,50);
  width=Option("Both rays   /   width in mm",204,1,5,2);
  tilt=Option("Repair view   /   tilt in degrees",248,0,20,12);
  var blue=Color.FromArgb(42,94,103);
  const string coffeeUrl="https://ko-fi.com/crovercandlelight";
  var support=new LinkLabel{Left=26,Top=507,Width=418,Height=30,Text="Support Candlelight on Ko-fi",TextAlign=ContentAlignment.MiddleCenter,Font=new Font("Segoe UI",10,FontStyle.Bold),LinkColor=blue,ActiveLinkColor=Color.Sienna,AccessibleDescription=coffeeUrl};
  support.LinkClicked+=(s,e)=>Run(()=>Process.Start(new ProcessStartInfo(coffeeUrl){UseShellExecute=true}));
  page.Controls.Add(support);
  var install=ActionButton("Install / Update VR",26,303,199,blue);
  var start=ActionButton("Play VR",237,303,207,Color.Sienna);
  var browse=ActionButton("Choose game",26,361,199,blue);
  var save=ActionButton("Save settings",237,361,207,blue);
  var uninstall=ActionButton("Uninstall VR",26,418,199,Color.Maroon);
  var update=ActionButton("View releases",237,418,207,blue);
  Caption("SteamVR required   /   Steam launches in VR while installed",478,9,26);
  FormClosing+=(s,e)=>{if(!page.Enabled)e.Cancel=true;};
  browse.Click+=(s,e)=>Run(()=>{using(var f=new OpenFileDialog{Filter="ReStory|Restory.exe"})if(f.ShowDialog()==DialogResult.OK)select(Path.GetDirectoryName(f.FileName));});
  save.Click+=(s,e)=>Run(()=>{check(Current()!=null,"Install VR first.");Apply(null,true);status.Text="Settings saved.";});
  install.Click+=async(s,e)=>{
   page.Enabled=false;
   try{
    closed();check(valid(game),"Choose Restory.exe first.");
    if(root!=home){Apply(embedded,true);status.Text="Existing Rai Pal profile updated. Launch through Rai Pal.";return;}    if(MessageBox.Show("Install ReStory VR? Setup downloads BepInEx 5.4.23.6 and UUVR 0.4.0 from GitHub.\n\nSteam will open the game in VR until you uninstall the mod. Game saves stay untouched.","Candlelight",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
    status.Text="Downloading and checking BepInEx and UUVR...";
    var data=await System.Threading.Tasks.Task.Run(()=>files());
    deploy(data);
   }catch(Exception ex){status.Text=ex.Message;MessageBox.Show(ex.Message,"Setup stopped");}finally{page.Enabled=true;}
  };
  start.Click+=(s,e)=>Run(()=>{
   closed();check(valid(game)&&Ready(root)&&Current()!=null&&File.Exists(path(win))&&File.Exists(path(ini))&&File.ReadAllLines(path(ini)).Contains("enabled=true")&&File.ReadAllLines(path(ini)).Any(x=>x.Replace('/','\\').Equals("target_assembly="+Path.Combine(root,"core","BepInEx.Preloader.dll"),StringComparison.OrdinalIgnoreCase)),"VR loader inactive. Install first or enable your profile.");
   Process.Start(new ProcessStartInfo("steam://rungameid/3812600"){UseShellExecute=true});
  });
  uninstall.Click+=(s,e)=>Run(()=>{
   if(game==null||root!=home)throw new IOException("Use your existing installer to remove the shared profile.");
   if(MessageBox.Show("Restore flat-screen play? Your game saves stay untouched. A backup of the mod stays in the game folder.","Candlelight",MessageBoxButtons.YesNo)==DialogResult.Yes)remove();
  });
  update.Click+=(s,e)=>Run(()=>Process.Start(new ProcessStartInfo("https://github.com/crovercandlelight/ReStoryVR/releases"){UseShellExecute=true}));
  if(!test)Run(()=>select(detect()));
 }
 [STAThread]static int Main(string[] args){
  AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling",false);AppContext.SetSwitch("Switch.System.IO.BlockLongPaths",false);Application.EnableVisualStyles();
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  try{
   using(var mutex=new System.Threading.Mutex(false,"Local\\CandlelightSetup94")){
    if(!mutex.WaitOne(0))return 5;
    if(args.Length==1&&args[0]=="--test"){using(var w=new Workshop(true))w.testAll();return 0;}
    Application.Run(new Workshop());
   }return 0;
  }catch(Exception e){if(args.Length==0)MessageBox.Show(e.Message);else Console.Error.WriteLine(e);return 1;}
 }
 void testAll(){
  var real=detect();check(valid(real),"Steam detection failed");
  Console.WriteLine("Detected Steam installation");
  select(real);Console.WriteLine("Detected existing profile: "+(root!=home));
  string tmp=Path.Combine(Environment.CurrentDirectory,"T-"+Guid.NewGuid().ToString("N").Substring(0,10));
  foreach(string n in new[]{"Restory.exe","Restory_Data/app.info","Restory_Data/Managed/Restory.Assembly.dll"})put(Path.Combine(tmp,n),File.ReadAllBytes(Path.Combine(real,n)));
  select(tmp);check(root==home,"Wrong profile");
  var d=files(Environment.GetEnvironmentVariable("RESTORY_TEST_CACHE"));
  Console.WriteLine("Verified packages "+d.Count+" files");
  put(path("Saves/slot1.sav"),new byte[]{11,22,33});
  var keeper=d.Keys.First(k=>extra(k)!=null);put(path(extra(keeper)),d[keeper]);
  put(path(win),new byte[]{1});
  try{deploy(d);throw new Exception("Did not refuse collision");}catch(IOException){}
  check(File.ReadAllBytes(path(win)).Length==1&&!Directory.Exists(own),"Conflict test");
  File.Delete(path(win));
  deploy(d);
  check(Ready(home)&&Current()[0]==embedded[0]&&File.ReadAllText(path(ini))==config,"Installation");
  foreach(var kv in d)check(Hash(File.ReadAllBytes(kv.Key==win?path(win):Path.Combine(own,kv.Key)))==Hash(kv.Value),"Wrong file "+kv.Key);
  Console.WriteLine("Conflict refusal, clean setup and file verification passed");
  alpha.Value=44;Apply(null,true);
  File.Delete(Path.Combine(home,"plugins/uuvr-mono-modern/Uuvr.dll"));
  deploy(d);check(Ready(home)&&alpha.Value==44,"Repair");
  foreach(var k in d.Keys.Where(k=>extra(k)!=null&&k!=keeper))put(path(extra(k)),d[k]);
  put(path("unrelated.txt"),new byte[]{12});
  File.AppendAllText(path(ini),"changed");try{remove();throw new Exception("Changed loader removed");}catch(IOException){}check(File.Exists(path(win)),"Partial removal");File.WriteAllText(path(ini),config);remove();
  check(!File.Exists(path(win))&&!File.Exists(path(ini))&&File.Exists(path("unrelated.txt"))&&!Directory.Exists(own),"Removal");
  foreach(var k in d.Keys.Where(k=>extra(k)!=null))check(File.Exists(path(extra(k)))==(k==keeper),"Leftover "+extra(k));
  check(File.ReadAllBytes(path("Saves/slot1.sav")).SequenceEqual(new byte[]{11,22,33}),"Save changed");
  Console.WriteLine("Save marker, repair, options, simulated XR output cleanup and removal passed");
  select(real);if(root==home)preflight(d);Console.WriteLine("Steam preflight passed");
 }
}

