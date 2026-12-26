using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Net;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Win32;

partial class Workshop {
 string game;
 const string label="CandlelightVR";
 const string win="winhttp.dll", ini="doorstop_config.ini";
 const string be="6C57A714A892EFB4E9E1FEF63D608A3391F30EC984031C465404E4EE381A0755", uu="CD9D46E7F6D9D641034BA564617BA51204CA8F26991F7DC36D03CABCE81CFEA6";
 string own=>Path.Combine(game,label);
 string home=>Path.Combine(own,"BepInEx");
 string path(string f)=>Path.Combine(game,f);
 string target=>Path.Combine(home,"core","BepInEx.Preloader.dll");
 string config=>"[General]\nenabled=true\ntarget_assembly="+target+"\nredirect_output_log=false\nignore_disable_switch=true\n\n[UnityMono]\ndll_search_path_override=\n";
 static bool valid(string p){
  return !string.IsNullOrEmpty(p)&&File.Exists(Path.Combine(p,"Restory.exe"))&&File.Exists(Path.Combine(p,@"Restory_Data\Managed\Restory.Assembly.dll"))&&File.Exists(Path.Combine(p,@"Restory_Data\app.info"))&&File.ReadAllLines(Path.Combine(p,@"Restory_Data\app.info")).SequenceEqual(new[]{"Mandragora","Restory"},StringComparer.OrdinalIgnoreCase);
 }
 static string detect(){
  string steam=null;try{steam=(string)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null);}catch(System.Security.SecurityException){}catch(UnauthorizedAccessException){} steam=steam??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam");
  var dirs=new List<string>{steam};
  string vdf=Path.Combine(steam,@"steamapps\libraryfolders.vdf");
  if(File.Exists(vdf))foreach(Match m in Regex.Matches(File.ReadAllText(vdf),"\"path\"\\s+\"([^\"]+)\""))dirs.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
  foreach(string d in dirs){
   string m=Path.Combine(d,@"steamapps\appmanifest_3812600.acf");
   if(!File.Exists(m))continue;
   string name=Regex.Match(File.ReadAllText(m),"\"installdir\"\\s+\"([^\"]+)\"").Groups[1].Value;
   string p=Path.GetFullPath(Path.Combine(d,@"steamapps\common",name));
   if(valid(p))return p;
  }return null;
 }
 static void closed(){if(Process.GetProcessesByName("Restory").Length>0)throw new IOException("Close ReStory first.");}
 void select(string p){
  if(!valid(p))throw new IOException("Choose the Steam folder containing Restory.exe.");
  game=p;root=home;
  if(File.Exists(path(ini))){
   var a=File.ReadAllLines(path(ini)).FirstOrDefault(x=>x.StartsWith("target_assembly="));
   if(a!=null){
    var f=a.Substring(16).Replace('/','\\');
    if(f.StartsWith(Profiles+"\\",StringComparison.OrdinalIgnoreCase)&&Path.IsPathRooted(f)){
     var candidate=Path.GetFullPath(Path.Combine(Path.GetDirectoryName(f),".."));
     if(candidate.StartsWith(Profiles+"\\",StringComparison.OrdinalIgnoreCase)&&IsGame(candidate)&&Ready(candidate))root=candidate;
    }
   }
  }
  if(Ready(root)){LoadOptions();if(root!=home)status.Text="Existing Rai Pal profile detected. Shared loader protected."; }
  else status.Text="ReStory found. Click Install / Update VR.";
  if(!File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Steam\steamapps\common\SteamVR\bin\win64\openvr_api.dll")))status.Text="SteamVR missing from default Steam folder. Controllers may fail.";
 }
 static byte[] fetch(string id,string expected){
  var url=id=="uuvr-mono-modern"?"https://github.com/Raicuparta/uuvr/releases/download/v0.4.0/uuvr-mono-modern.zip":"https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip";
  byte[] data;
  using(var client=new WebClient()){
   Uri proxy;
   if(Uri.TryCreate(Environment.GetEnvironmentVariable("HTTPS_PROXY"),UriKind.Absolute,out proxy))client.Proxy=new WebProxy(proxy);
   client.Headers["User-Agent"]="Candlelight-ReStoryVR-Setup";
   data=client.DownloadData(url);
  }  if(Hash(data)!=expected)throw new IOException("Download verification failed for "+id);
  return data;
 }
 static Dictionary<string,byte[]> files(string cache=null){
  var d=new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);
  foreach(bool u in new[]{false,true}){
   string id=u?"uuvr-mono-modern":"bepinex-mono-x64",expected=u?uu:be;
   byte[] data=string.IsNullOrEmpty(cache)?fetch(id,expected):File.ReadAllBytes(Path.Combine(cache,id+".zip"));
   check(Hash(data)==expected,"Package mismatch");
   using(var z=new ZipArchive(new MemoryStream(data),ZipArchiveMode.Read)){
    foreach(var e in z.Entries){
     string n=e.FullName;
     if(n.EndsWith("/"))continue;
     if(u){
      if(!n.StartsWith("plugins/")&&!n.StartsWith("patchers/"))continue;
      n="BepInEx/"+n.Insert(n.IndexOf('/')+1,"uuvr-mono-modern/");
     }else if(n!=win&&!n.StartsWith("BepInEx/core/"))continue;
     if(n.Contains("..")||n.Contains(":")||n.Contains("\\"))throw new IOException("Invalid package path.");
     using(var a=e.Open())using(var b=new MemoryStream()){a.CopyTo(b);d.Add(n,b.ToArray());}
    }
   }
  }return d;
 }
 static string extra(string key){
  const string prefix="BepInEx/patchers/uuvr-mono-modern/CopyToGame/";
  if(key.StartsWith(prefix+"Data/"))return "Restory_Data/"+key.Substring(prefix.Length+5);
  if(key.StartsWith(prefix+"Plugins/x64/"))return "Restory_Data/Plugins/"+Path.GetFileName(key);
  return null;
 }
 static void check(bool ok,string msg){if(!ok)throw new IOException(msg);}
 static void safe(string p){
  for(var f=new FileInfo(p);f!=null;f=f.Directory==null?null:new FileInfo(f.Directory.FullName)){
   if(File.Exists(f.FullName)||Directory.Exists(f.FullName))check((File.GetAttributes(f.FullName)&FileAttributes.ReparsePoint)==0,"Linked folder detected. No changes made.");
  }
 }
 static void put(string p,byte[] b){
  Directory.CreateDirectory(Path.GetDirectoryName(p));
  using(var f=new FileStream(p,FileMode.CreateNew,FileAccess.Write))f.Write(b,0,b.Length);
 }
 const string marker="Candlelight ReStory VR setup 94";
 bool mine=>File.Exists(Path.Combine(own,"owner.txt"))&&File.ReadAllText(Path.Combine(own,"owner.txt"))==marker;
 void preflight(Dictionary<string,byte[]> d){
  closed();check(valid(game),"Select ReStory first.");safe(own);
  check(!Directory.Exists(own)||mine,"Existing CandlelightVR directory. Check its contents first.");
  foreach(var n in new[]{ini,win}){
   safe(path(n));
   if(File.Exists(path(n)))check(mine&&(n==ini?File.ReadAllText(path(n))==config:Hash(File.ReadAllBytes(path(n)))==Hash(d[win])),"Another loader is installed. No files replaced.");
  }
  foreach(var k in d.Keys){
   string rel=extra(k);if(rel==null)continue;
   var dest=path(rel);safe(dest);
   if(File.Exists(dest))check(Hash(File.ReadAllBytes(dest))==Hash(d[k]),"Conflicting XR file: "+Path.GetFileName(dest));
  }
 }
 void deploy(Dictionary<string,byte[]> d){
  preflight(d);
  string stage=path("CL-"+Guid.NewGuid().ToString("N").Substring(0,12));
  bool repair=mine;string origin=root;
  if(repair)check(!File.Exists(Path.Combine(home,"plugins",dll))||Version.Parse(Current()[0])<=Version.Parse(embedded[0]),"A newer build is installed.");
  string old=stage+".previous";
  string profile=Path.Combine(stage,"BepInEx");
  var created=new Stack<string>();
  bool moved=false,activated=false;
  try{
   foreach(var kv in d)if(kv.Key!=win)put(Path.Combine(stage,kv.Key),kv.Value);
   put(Path.Combine(stage,"owner.txt"),Encoding.UTF8.GetBytes(marker));
   var after=d.Keys.Where(k=>extra(k)!=null&&!File.Exists(path(extra(k)))).Select(k=>extra(k)).ToList();
   if(repair){
    var prior=Path.Combine(own,"generated.txt");
    if(File.Exists(prior))after.AddRange(File.ReadAllLines(prior));
    foreach(string name in new[]{"roger.restory.calibration.cfg","raicuparta.uuvr-modern.cfg","BepInEx.cfg"}){
     var src=Path.Combine(home,"config",name);safe(src);
     if(File.Exists(src))put(Path.Combine(profile,"config",name),File.ReadAllBytes(src));
    }
   }
   check(!File.Exists(Path.Combine(own,"original.ini")),"Restore your private test profile first.");   File.WriteAllLines(Path.Combine(stage,"generated.txt"),after.Distinct());
   var cfg=Path.Combine(profile,"config","raicuparta.uuvr-modern.cfg");
   if(!File.Exists(cfg))using(var s=new StreamReader(typeof(Workshop).Assembly.GetManifestResourceStream("vr")))put(cfg,Encoding.UTF8.GetBytes(s.ReadToEnd()));
   root=profile;Apply(embedded,true);
   preflight(d);
   if(repair){Directory.Move(own,old);moved=true;}
   Directory.Move(stage,own);activated=true;
   foreach(string n in new[]{ini,win})if(!File.Exists(path(n))){
    var temp=path("Candlelight-"+Guid.NewGuid()+".tmp");
    put(temp,n==win?d[win]:Encoding.UTF8.GetBytes(config));
    File.Move(temp,path(n));created.Push(path(n));
   }
  }catch{
   foreach(string p in created)File.Delete(p);
   if(activated)Directory.Move(own,stage);
   if(moved)Directory.Move(old,own);
   throw;
  }finally{root=mine?home:origin;}
  status.Text="VR installed. Start SteamVR, then click Play VR.";
 }
 void remove(){
  closed();check(valid(game)&&mine&&root==home,"Only standalone installs can be removed here.");
  safe(own);
  var backup=path("Candlelight-disabled-"+Guid.NewGuid().ToString("N"));
  var move=new List<string>();
  foreach(var n in new[]{win,ini}){
   safe(path(n));if(!File.Exists(path(n)))continue;
   check(n==ini?File.ReadAllText(path(n))==config:Hash(File.ReadAllBytes(path(n)))=="0F39399EBA05DEA9419781187AE2A6B0555AFCDF1859F1319B6213BE7729013B","Loader changed. Nothing removed.");
   move.Add(n);
  }
  check(!File.Exists(Path.Combine(own,"original.ini")),"Use the original private installer to restore your profile.");  var ledger=Path.Combine(own,"generated.txt");
  if(File.Exists(ledger))foreach(string rel in File.ReadAllLines(ledger).Distinct()){
   if(!Regex.IsMatch(rel,@"^Restory_Data/(Plugins/[^/]+|StreamingAssets/SteamVR/.+|UnitySubsystems/(UnityOpenXR|XRSDKOpenVR)/.+)$")||rel.Contains("..")||rel.Contains("\\")||rel.Contains(":"))continue;
   string source=Path.Combine(home,"patchers/uuvr-mono-modern/CopyToGame",rel.StartsWith("Restory_Data/Plugins/")?"Plugins/x64/"+Path.GetFileName(rel):"Data/"+rel.Substring(13));
   safe(path(rel));safe(source);
   if(File.Exists(source)&&File.Exists(path(rel))&&Hash(File.ReadAllBytes(source))==Hash(File.ReadAllBytes(path(rel))))move.Add(rel);
  }
  var done=new Stack<string>();
  try{
   foreach(string n in move){
    var f=Path.Combine(backup,n);Directory.CreateDirectory(Path.GetDirectoryName(f));File.Move(path(n),f);done.Push(n);
   }
   Directory.Move(own,Path.Combine(backup,label));
  }catch{foreach(string n in done)File.Move(Path.Combine(backup,n),path(n));throw;}
  status.Text="VR uninstalled. Saves unchanged. Mod backup kept.";
 }
}






