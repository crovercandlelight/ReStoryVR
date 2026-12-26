using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using K=UnityEngine.InputSystem.Keyboard;
using Mouse=UnityEngine.InputSystem.Mouse;
using U=UnityEngine.XR.CommonUsages;
using Device=UnityEngine.XR.InputDevice;

[BepInPlugin("roger.restory.calibration","ReStory VR Calibration","0.1.8.0")]
[BepInProcess("Restory.exe")]
public sealed partial class Calibration:BaseUnityPlugin {
 static Calibration self;
 Harmony hooks;
 PropertyInfo highest, cameraInUse;
 ConfigEntry<float>[] saved=new ConfigEntry<float>[7];
 ConfigEntry<float> uiScale;
 ConfigEntry<Vector3> uiPosition;
 readonly string[] names={"Height","Forward","Right","Pitch up","Turn right","UI size","UI distance"};
 readonly string[] units={" cm"," cm"," cm","°","°","%"," cm"};
 readonly float[] min={-150,-300,-100,-60,-180,50,30},max={150,300,100,60,180,200,500};
 readonly float[] defaults={-55,85,0,0,3.960754f,144,270};
 float[] v=new float[7], before=new float[7];
 bool markers=true;
 bool pointerError,desktop,open,chord,ready,prevL,prevR;
 int selected,drag=-1,owner=-1;
 float nextStep;
 string last="";
 Camera cam;
 RectTransform root;
 Text status;
 Text[] labels=new Text[12];
 RectTransform[] dots=new RectTransform[7], pointers=new RectTransform[2];
 Font font;
 static readonly Color ink=new Color(.04f,.085f,.13f,.98f), teal=new Color(.24f,.93f,.8f), gold=new Color(1,.73f,.25f);
 static readonly string[] buttons={"Recenter","Defaults","Markers","Cancel","Save"};
 const BindingFlags any=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
 void Start(){
  try{
   self=this;
   var type=AccessTools.TypeByName("Uuvr.VrCamera.VrCamera");
   highest=type.GetProperty("HighestDepthVrCamera",any);
   cameraInUse=type.GetProperty("CameraInUse",any);
   var ct=type.Assembly.GetType("Uuvr.ModConfiguration");
   var instance=ct.GetField("Instance",any).GetValue(null);
   uiScale=(ConfigEntry<float>)ct.GetField("VrUiScale",any).GetValue(instance);
   uiPosition=(ConfigEntry<Vector3>)ct.GetField("VrUiPosition",any).GetValue(instance);
   for(int i=0;i<7;i++){
    saved[i]=Config.Bind<float>("Calibration",names[i],defaults[i],units[i]);
    v[i]=Mathf.Clamp(saved[i].Value,min[i],max[i]);
   }
   handOpacity=Config.Bind<int>("Workshop","Hand opacity",50,"Ghost hand opacity percent");alignStreet=Config.Bind<bool>("Workshop","Align street",true,"Compensate distant street layers for lateral and vertical VR movement.");distSetting=Config.Bind<float>("Panel","Distance",.72f,"Panel distance in metres");sizeSetting=Config.Bind<float>("Panel","Size",100f,"Panel size percent");ReadPanel();ReadUI();SetupRays();
   hooks=new Harmony("roger.restory.calibration");
   hooks.Patch(type.GetMethod("OnEndFrameRendering",any),prefix:new HarmonyMethod(typeof(Calibration),"End"));
   hooks.Patch(type.GetMethod("OnBeginFrameRendering",any),postfix:new HarmonyMethod(typeof(Calibration),"Begin"));
   ready=true;InstallAoGuard();InstallHooks();InstallActions();InstallShop();InstallContext();InstallRepair();InstallTools();InstallReading();InstallAccess();InstallPolish();InstallWorkshop();Logger.LogInfo("Calibration ready. L3 + R3 or F6.");
  }catch(Exception e){Logger.LogError(e);enabled=false;}
 }
 void ReadUI(){v[5]=Mathf.Round(uiScale.Value*100);v[6]=Mathf.Round(uiPosition.Value.z*100);}
 void Preview(bool save=false){
  var cfg=uiScale.ConfigFile;bool auto=cfg.SaveOnConfigSet;
  try{cfg.SaveOnConfigSet=false;
   uiScale.Value=v[5]*.01f;
   var p=uiPosition.Value;p.z=v[6]*.01f;uiPosition.Value=p;
   if(save)cfg.Save();
  }finally{cfg.SaveOnConfigSet=auto;}
 }
 // Only adjust the VR render pass. UUVR restores its own original rotation after End.
 static Quaternion HeadRotation(){
  var d=InputDevices.GetDeviceAtXRNode(XRNode.Head);
  if(d.TryGetFeatureValue(U.centerEyeRotation,out var q)||d.TryGetFeatureValue(U.deviceRotation,out q))return q;
  return Quaternion.identity;
 }
 static Vector3 HeadPosition(){
  var d=InputDevices.GetDeviceAtXRNode(XRNode.Head);
  if(d.TryGetFeatureValue(U.centerEyePosition,out var p)||d.TryGetFeatureValue(U.devicePosition,out p))return p;
  return Vector3.zero;
 }
 struct Pose {public Vector3 position;public Quaternion rotation;}
 readonly Dictionary<Transform,Pose> active=new Dictionary<Transform,Pose>();
 ConfigEntry<bool> alignStreet;
 Component streetView;
 Renderer[] backdrop;
 Vector3 streetOrigin;
 float scanAfter;
 Transform streetCamera;
 readonly Dictionary<Transform,Vector3> streetHomes=new Dictionary<Transform,Vector3>();
 readonly Dictionary<Transform,Vector3> streetScales=new Dictionary<Transform,Vector3>();
 // HTrace schedules depth, motion and AO passes independently of camera post FX.
 // Follow the feature's own early-return path: clear the AO keyword, enqueue nothing.
 bool aoSeen;
 void InstallAoGuard(){
  try{
   var type=AccessTools.TypeByName("IPGames.HTraceAO.Runtime.URP.Infrastructure.HTraceAORendererFeature");
   if(type==null){Logger.LogInfo("HTrace absent, leaving rendering unchanged.");return;}
   var add=AccessTools.DeclaredMethod(type,"AddRenderPasses");
   var setup=AccessTools.DeclaredMethod(type,"SetupRenderPasses");
   if(add==null||add.ReturnType!=typeof(void)){Logger.LogWarning("Unknown HTrace API, skipping guard.");return;}
   hooks.Patch(add,prefix:new HarmonyMethod(typeof(Calibration),nameof(GuardAo)));
   if(setup!=null&&setup.ReturnType==typeof(void))
    hooks.Patch(setup,prefix:new HarmonyMethod(typeof(Calibration),nameof(GuardAoSetup)));
   Logger.LogInfo("HTrace guard ready. Clear View enabled.");
  }catch(Exception e){Logger.LogWarning("HTrace guard unavailable "+e);}
 }
 static bool GuardAoSetup(){
  var s=self;
  return !s||!s.ready||!s.isActiveAndEnabled||s.mainScreen||Time.frameCount-s.renderFrame>4;
 }
 static bool GuardAo(){
  if(GuardAoSetup())return true;
  Shader.DisableKeyword("_SCREEN_SPACE_OCCLUSION");
  if(!self.aoSeen){self.aoSeen=true;self.Logger.LogInfo("VR Clear View active");}
  return false;
 }
 RectTransform creditRoot,creditScroll;
 Transform creditHome;
 int creditIndex;
 Vector2 creditMin,creditMax,creditOffsets,creditSize;
 Vector3 creditScale;
 Quaternion creditRotation;
 bool creditFailed;
 void ReleaseCredits(){
  if(creditScroll&&creditHome){
   creditScroll.SetParent(creditHome,false);creditScroll.SetSiblingIndex(creditIndex);
   creditScroll.anchorMin=creditMin;creditScroll.anchorMax=creditMax;creditScroll.sizeDelta=creditSize;
   creditScroll.anchoredPosition=creditOffsets;creditScroll.localScale=creditScale;creditScroll.localRotation=creditRotation;
  }
  creditScroll=null;creditHome=null;
  if(creditRoot){creditRoot.gameObject.SetActive(false);Destroy(creditRoot.gameObject);}
  creditRoot=null;
 }
 void ShowCreditPanel(Transform viewCamera){
  if(!InCredits||creditFailed||!UseHands||mouseOnly)return;
  try{
   if(!creditRoot){
    var scroll=Field(creditPanel,"scrollRect") as ScrollRect;
    if(!scroll)return;
    var rect=scroll.transform as RectTransform;
    var size=rect.rect.size;
    if(size.x<1||size.y<1)return;
    creditRoot=WorldPanel("Candlelight credits",size,Mathf.Min(1.55f/size.x,.96f/size.y));
    var black=Tile(creditRoot,0,Mathf.Max(size.x,size.y)*5);black.color=Color.black;
    creditScroll=rect;creditHome=rect.parent;creditIndex=rect.GetSiblingIndex();
    creditMin=rect.anchorMin;creditMax=rect.anchorMax;creditOffsets=rect.anchoredPosition;
    creditSize=rect.sizeDelta;creditScale=rect.localScale;creditRotation=rect.localRotation;
    rect.SetParent(creditRoot,false);rect.anchorMin=rect.anchorMax=Vector2.one*.5f;
    rect.localScale=Vector3.one;rect.localRotation=Quaternion.identity;rect.sizeDelta=size;
    rect.localPosition=new Vector3((rect.pivot.x-.5f)*size.x,(rect.pivot.y-.5f)*size.y,0);

    Logger.LogInfo("VR credits panel "+size+" on "+viewCamera.name);
   }
   creditRoot.SetPositionAndRotation(viewCamera.position+viewCamera.forward*1.05f,viewCamera.rotation);
  }catch(Exception e){creditFailed=true;ReleaseCredits();Logger.LogWarning("Credits panel "+e);}
 }
 void RestoreStreet(){
  foreach(var pair in streetScales)if(pair.Key)pair.Key.localScale=pair.Value;
  streetScales.Clear();
  foreach(var pair in streetHomes)if(pair.Key)pair.Key.position=pair.Value;
  streetHomes.Clear();streetCamera=null;
 }
 void AlignStreet(Transform camera){
  if(!alignStreet.Value||mainScreen||!UseHands||mouseOnly||streetCamera)return;
  try{
   if(!streetView){
    if(bench||returning||Time.unscaledTime<scanAfter)return;
    scanAfter=Time.unscaledTime+3;
    var type=AccessTools.TypeByName("Restory.Gameplay.Background.BackgroundTimeView");
    if(type==null)return;
    streetView=UnityEngine.Object.FindFirstObjectByType(type) as Component;
    if(!streetView)return;
    
    var layers=new HashSet<Renderer>(streetView.GetComponentsInChildren<Renderer>(true));
    var listed=AccessTools.Field(streetView.GetType(),"materialsInstantiators")?.GetValue(streetView) as Component[];
    if(listed!=null)foreach(var item in listed)if(item)foreach(var rr in item.GetComponentsInChildren<Renderer>(true))layers.Add(rr);
    
    foreach(var layer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
     var b=layer.bounds;
     if((layer is MeshRenderer||layer is SpriteRenderer)&&b.size.x>1&&b.size.y>1&&b.size.z<.5f&&b.center.z>eye.z+4&&b.center.z<eye.z+50&&Mathf.Abs(b.center.x-eye.x)<b.extents.x+20)layers.Add(layer);
    }
    backdrop=new Renderer[layers.Count];layers.CopyTo(backdrop);
    streetOrigin=eye-shopOffset;
    if(backdrop!=null)foreach(var r in backdrop)if(r)Logger.LogInfo("VR street "+r.name+" "+r.bounds+" origin "+streetOrigin);
   }
   if(backdrop==null)return;
   streetCamera=camera;
   var delta=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(eye-streetOrigin,deskFacing*Vector3.forward),.65f);
   foreach(var r in backdrop){
    if(!r||!r.enabled||(r.transform.childCount!=0&&r.name!="Background_00")||r.isPartOfStaticBatch||r.GetComponent<Collider>()||streetHomes.ContainsKey(r.transform))continue;
    var bounds=r.bounds;
    string identity=(r.name+" "+(r.sharedMaterial?r.sharedMaterial.name:"")+" "+((r as SpriteRenderer)?.sprite?.name??"")).ToLowerInvariant();
    bool foliage=identity.Contains("tree")||identity.Contains("bush")||identity.Contains("foliage");
    bool store=identity.Contains("7-11")||identity.Contains("seven")||identity.Contains("konbini")||identity.Contains("convenience")||identity.Contains("711")||identity.Contains("minimart");
    if(bounds.size.y<1||(!foliage&&!store&&bounds.size.x<2)||Vector3.Dot(bounds.center-streetOrigin,deskFacing*Vector3.forward)<1.4f)continue;
    streetHomes.Add(r.transform,r.transform.position);

    if(foliage||store){
     var node=r.transform;var lateral=deskFacing*Vector3.right;
     float side=Vector3.Dot(bounds.center-streetOrigin,lateral);
     if(foliage){streetScales[node]=node.localScale;node.localScale*=side>0?1.48f:1.12f;node.position+=bounds.center-r.bounds.center+lateral*bounds.size.x*(side>0?-.06f:-.09f);}
     else node.position-=lateral*bounds.size.x*.055f;
    }
    else if(bounds.size.x>4&&bounds.size.y>2&&bounds.size.z<.3f&&!r.name.Contains("Silhouette")){
     var tr=r.transform;
     var sc=tr.localScale;
     streetScales.Add(tr,sc);
     var right=deskFacing*Vector3.right;
     var dir=Quaternion.Inverse(tr.rotation)*right;
     bool streetArt=r.name=="Background_00";
     if(Mathf.Abs(dir.x)>.96f)sc.x*=streetArt?1.78f:1.24f;
     else if(Mathf.Abs(dir.y)>.96f)sc.y*=1.24f;
     else if(Mathf.Abs(dir.z)>.96f)sc.z*=1.24f;
     tr.localScale=sc;

     tr.position+=bounds.center-r.bounds.center+right*Vector3.Dot(bounds.center-streetOrigin,right)*.24f;
     if(streetArt)tr.position+=right*(bounds.size.x*.224f);
    }
    r.transform.position+=delta;
   }
  }catch(Exception ex){RestoreStreet();scanAfter=float.PositiveInfinity;streetView=null;Logger.LogWarning("Street alignment "+ex);}
 }
 static void Begin(Component __instance){
  var s=self;if(!s||!s.ready||!__instance)return;
  var t=__instance.transform;
  if(s.active.ContainsKey(t))return;
  s.Darken(__instance);
  var a=s.v;
  if(s.creditScene||s.InCredits){s.ShowCreditPanel(t);return;}
  if(t.name.IndexOf("MainMenu",StringComparison.OrdinalIgnoreCase)>=0){s.CaptureUi(t);return;}
  if(s.RenderBench(t))return;
  if(s.shopOffset==Vector3.zero&&a[0]==0&&a[1]==0&&a[2]==0&&a[3]==0&&a[4]==0){s.Frame(t);s.CaptureUi(t);return;}
  var q=t.rotation;
  var head=HeadRotation();
  var basis=q*Quaternion.Inverse(head);
  var flat=Quaternion.Euler(0,basis.eulerAngles.y,0);
  s.active[t]=new Pose{position=t.position,rotation=q};
  t.position+=flat*new Vector3(a[2],a[0],a[1])*.01f+s.shopOffset;
  t.rotation=Quaternion.AngleAxis(a[4],Vector3.up)*basis*Quaternion.Euler(-a[3],0,0)*head;
  s.Frame(t);s.CaptureUi(t);
 }
 static void End(Component __instance){
  var s=self;if(!s||!__instance)return;
  var t=__instance.transform;
  
  if(s.streetCamera==t)s.RestoreStreet();s.RestoreDark();s.RestorePanel(t);s.RestoreQuad(t);
  if(s.active.TryGetValue(t,out var p)){t.SetPositionAndRotation(p.position,p.rotation);s.active.Remove(t);}
 }
 void OnDestroy(){ClearBorders();if(discSprite)Destroy(discSprite);if(disc)Destroy(disc);ReleaseCredits();
  UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=StartupClear;RestoreStreet();ClearSplatter();ClearMatLabels();DisposeGuide();StopCurtain();if(veil)Destroy(veil.transform.parent.gameObject);if(self!=this)return;EndStickerVR(true);RestorePalette();ClearHands();ClearPolish();SetLever(null);UnparkSheets();ReturnSheet();Filter(ref pcFilter,null);Filter(ref pauseFilter,null);RestoreDark();ShiftSpeech(null);RestoreReplies();if(binCircle)Destroy(binCircle.gameObject);if(matMarker)Destroy(matMarker.gameObject);RestoreArrow();ReleaseDock();UnbindPivot();ClearTint();CleanNote();if(ring)Destroy(ring.gameObject);
  foreach(var line in lines)if(line)Destroy(line.gameObject);if(rayMat)Destroy(rayMat);
  if(open)Close(false);
  if(root)Destroy(root.gameObject);
  foreach(var pair in active)if(pair.Key)pair.Key.SetPositionAndRotation(pair.Value.position,pair.Value.rotation);
  if(hooks!=null)hooks.UnpatchSelf();self=null;
 }
 RectTransform Rect(string name,float x,float y,float w,float h,Transform parent=null){
  var t=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
  t.SetParent(parent?parent:root,false);t.gameObject.layer=root.gameObject.layer;
  t.sizeDelta=new Vector2(w,h);t.anchoredPosition=new Vector2(x,-y);return t;
 }
 RectTransform Box(float x,float y,float w,float h,Color c){
  var t=Rect("Bar",x,y,w,h);var i=t.gameObject.AddComponent<Image>();i.color=c;i.raycastTarget=false;return t;
 }
 Text Label(string str,float x,float y,float w,int size,Color color){
  var l=Rect("Label",x,y,w,48).gameObject.AddComponent<Text>();l.font=font;l.text=str;l.fontSize=size;l.color=color;
  l.alignment=TextAnchor.MiddleCenter;l.raycastTarget=false;l.horizontalOverflow=HorizontalWrapMode.Wrap;l.resizeTextForBestFit=true;l.resizeTextMinSize=12;l.resizeTextMaxSize=size;return l;
 }
 ConfigEntry<float> distSetting,sizeSetting;
 float panelDistance=.72f,panelSize=100;
 float PanelScale=>panelDistance*.00115f*panelSize/100;
 void ReadPanel(){
  panelDistance=Mathf.Clamp(distSetting.Value,.4f,2f);
  panelSize=Mathf.Clamp(sizeSetting.Value,50,180);
 }
 void SizePanel(){
  root.localPosition=new Vector3(0,0,panelDistance);
  root.localScale=Vector3.one*PanelScale;
 }
 void Make(){
  if(!font)font=Font.CreateDynamicFontFromOSFont("Arial",32);
  root=(RectTransform)new GameObject("ReStory VR Calibration",typeof(RectTransform)).transform;
  root.SetParent(cam.transform,false);root.sizeDelta=new Vector2(860,676);
  SizePanel();
  for(int i=0;i<32;i++)if((cam.cullingMask&(1<<i))!=0){root.gameObject.layer=i;break;}
  var c=root.gameObject.AddComponent<Canvas>();c.renderMode=RenderMode.WorldSpace;c.worldCamera=cam;c.sortingOrder=32000;
  Box(0,0,860,676,ink);Box(0,-334,860,6,teal);
  title=Label("ReStory   /   Seated calibration",0,-294,800,34,teal);
  status=Label("",0,-251,820,21,Color.white);
  for(int i=0;i<7;i++){
   int y=-189+52*i;
   labels[i]=Label("",-271,y,305,23,Color.white);
   tracks[i]=Box(128,y,508,7,new Color(.28f,.39f,.48f));
   dots[i]=Box(0,y,15,31,teal);
  }
  for(int i=0;i<5;i++){
   int x=(i-2)*163;Box(x,209,152,55,new Color(.13f,.23f,.31f));
   labels[7+i]=Label(buttons[i],x,209,150,22,Color.white);
  }
  Label("Trigger to drag    /    Stick or arrows to fine-tune    /    Enter to select",0,270,830,21,Color.white);
  Label("L3 + R3 or F6 to cancel    /    Mouse stays active in game",0,304,830,19,teal);
  mouseDot=Box(0,0,11,11,Color.white);RoundPointer(mouseDot);mouseDot.gameObject.SetActive(false);
  for(int i=0;i<2;i++)RoundPointer(pointers[i]=Box(0,0,14,14,i==0?teal:gold));
 }
 void Draw(){
  title.text=Caption();
  for(int i=0;i<7;i++){
   labels[i].text=Row(i);bool slider=!page||i<4;
   tracks[i].gameObject.SetActive(slider);dots[i].gameObject.SetActive(slider);
   if(slider)dots[i].anchoredPosition=new Vector2(-126+508*Mathf.InverseLerp(Lo(i),Hi(i),Value(i)),189-52*i);
  }
  for(int i=0;i<5;i++)labels[7+i].text=Button(i);
  for(int i=0;i<12;i++)labels[i].color=i==selected?gold:Color.white;
 }
 void Close(bool save){
  EndMouse();if(save)SaveRays();else LoadRays();
  if(!save){Array.Copy(before,v,7);ReadPanel();}
  Preview(save);
  if(save){distSetting.Value=panelDistance;sizeSetting.Value=panelSize;for(int i=0;i<7;i++)saved[i].Value=v[i];Config.Save();}
  until=-1;open=false;drag=owner=-1;if(root)root.gameObject.SetActive(false);
  Logger.LogInfo(save?"Saved calibration":"Restored previous calibration");
 }
 void Select(int n){
  if(Special(n))return;
  if(n==7){
   var q=HeadRotation();
   var p=HeadPosition();
   if(p!=Vector3.zero){v[1]=Mathf.Clamp(-100*p.z,-300,300);v[2]=Mathf.Clamp(-100*p.x,-100,100);}
   v[4]=Mathf.DeltaAngle(q.eulerAngles.y,0);
  }
  if(n==8){Array.Copy(defaults,v,7);panelDistance=.72f;panelSize=100;Preview();}

  if(n==10||n==11)Close(n==11);
 }
 struct Hand{
  public bool grip,primary,secondary,steam,click,pressed,aimOnly,pose,hasClick,hasTrigger;
  public Vector3 pos;public Quaternion rot;public Vector2 stick;
  public string State=>(steam?"VR ":"XR ")+(pose?"tracked":"no pose")+(click?" L3/R3":"")+(pressed?" trigger":"")+(!hasClick?" ?stick":"")+(!hasTrigger?" ?trigger":"");
  public Hand(XRNode node){
   grip=primary=secondary=steam=false;var d=InputDevices.GetDeviceAtXRNode(node);
   d.TryGetFeatureValue(U.gripButton,out grip);
   d.TryGetFeatureValue(U.primaryButton,out primary);
   d.TryGetFeatureValue(U.secondaryButton,out secondary);
   hasClick=d.TryGetFeatureValue(U.primary2DAxisClick,out click);
   hasTrigger=d.TryGetFeatureValue(U.triggerButton,out pressed);
   if(d.TryGetFeatureValue(U.trigger,out float f)){hasTrigger=true;aimOnly=f>=.20f;pressed=f>.62f;}
   d.TryGetFeatureValue(U.primary2DAxis,out stick);
   pose=d.TryGetFeatureValue(U.devicePosition,out pos)&d.TryGetFeatureValue(U.deviceRotation,out rot);
   if(d.TryGetFeatureValue(U.isTracked,out bool tracked))pose&=tracked;
  }
 }
 static int Hit(Vector2 pt){
  if(Mathf.Abs(pt.x)>410)return -1;
  if(Mathf.Abs(pt.y-209)<28)return Mathf.Clamp(Mathf.RoundToInt(pt.x/163)+9,7,11);
  int i=Mathf.RoundToInt((pt.y+189)/52);
  return i>=0&&i<7&&Mathf.Abs(pt.y+189-52*i)<25?i:-1;
 }
 void Point(Hand h,int id,bool prev){
  var inv=Quaternion.Inverse(HeadRotation());
  var start=inv*(h.pos-HeadPosition());
  var dir=inv*Adjust(id,h.rot)*Vector3.forward;
  bool valid=h.pose&&dir.z>.02f&&start.z<panelDistance;
  var hit=valid?start+dir*((panelDistance-start.z)/dir.z):Vector3.zero;
  Vector2 pt=new Vector2(hit.x,-hit.y)/PanelScale;
  if(Time.frameCount-uiFrame<=4){
   valid=Project(h,id,out var pixel);
   pt=new Vector2(pixel.x-Screen.width*.5f,Screen.height*.5f-pixel.y)/UIScale;
  }
  bool inside=valid&&Mathf.Abs(pt.x)<430&&Mathf.Abs(pt.y)<338;
  var dot=pointers[id];dot.gameObject.SetActive(inside||(markers&&valid));
  dot.anchoredPosition=new Vector2(Mathf.Clamp(pt.x,-420,420),-Mathf.Clamp(pt.y,-327,327));
  dot.sizeDelta=Vector2.one*(markers?24:14);
  if(owner==id&&(!h.pressed||!valid)){drag=owner=-1;}
  if(owner<0&&inside&&h.pressed&&!prev){
   if(!page&&pt.x>=-145&&pt.y>248){Changed();drag=pt.y<290?12:13;owner=id;}
   int n=Hit(pt);if(n<0)return;selected=n;
   if(n>=7||(page&&n>=4)){Select(n);return;}
   if(pt.x>=-145){drag=n;owner=id;if(page&&n<2){dragPitch=tuning[id,0];dragYaw=tuning[id,1];dragStartX=pt.x;dragStartValue=Value(n);}}
  }
  if(owner==id&&drag>=0&&inside){
   float value=Mathf.Clamp01((pt.x+126)/508);
   if(drag==12)panelDistance=Mathf.Lerp(.4f,2,value);
   else if(drag==13)panelSize=Mathf.Lerp(50,180,value);
   else if(page&&drag<2){float dx=pt.x-dragStartX;Change(drag,dragStartValue+Mathf.Sign(dx)*Mathf.Max(0,Mathf.Abs(dx)-3)*(Hi(drag)-Lo(drag))/508f);}else Slide(drag,value);
  }
 }
 void OnGUI(){
  if(!ready)return;
  GUI.depth=-900;
  if(!open||!desktop){
   Dots();
   
   return;
  }
  Desktop();Dots();
 }
 void OnApplicationQuit(){if(open)Close(false);try{Steam.Release();}catch(Exception e){Logger.LogWarning(e.Message);}}
 void Update(){
  if(!ready)return;
  try{Tick();}catch(Exception e){Logger.LogError(e);ready=false;if(root)root.gameObject.SetActive(false);if(open)Close(false);}
 }
 void Tick(){
  Scan(out Hand l,out Hand r,out bool toggle,out bool f6);
  leftToolTap=l.primary&&!lastLeftToolButton;lastLeftToolButton=l.primary;
  HandOff(l,ref r,toggle);
  PaintMenuInput(ref r);
  try{Buttons(l,r);Context(l,r,toggle||open||l.click&&r.click);NativeUi(l,r,toggle||open||l.click&&r.click);}
  catch(Exception ex){if(!pointerError)Logger.LogWarning("VR menu: "+ex);pointerError=true;}
  bool blocked=dialogue||pcOpen||paused||mainScreen||open||toggle||l.click&&r.click;
  blocked|=inventoryOpen||dayPage||paintMenu;
  BenchClicks(l,r,blocked);Stance(l,r,blocked);
  SampleHands(l,r,blocked); if(!blocked)BillInput(l,r);
  if(blocked&&UseHands&&!mouseOnly)try{MenuBeams(l,r);}catch(Exception err){beamFailed=true;Logger.LogWarning("Menu beams "+err.Message);}
  if(blocked||!UseHands||mouseOnly||!l.primary||!l.pose)xStart=-1;
  MoveStickerVR();WorkshopInput(blocked);
  ReadListInput(blocked);
  ShopMotion(l,r,blocked||BillOpen||readingList);
  RouteAccess(blocked);
  if(binCircle&&(blocked||!(ownedPart&&broken||trash&&heldByVr&&(ShredActive||bin!=null))||cleaning||!hands[cursorHand].pose||Time.frameCount-circleFrame>1))binCircle.enabled=false;
  try{UpdateDock(blocked);}catch(Exception ex){ReleaseDock();if(!dockFailed)Logger.LogWarning("VR tray: "+ex);dockFailed=true;}
  if(leftToolTap&&bench&&!blocked&&UseHands&&!mouseOnly&&l.pose&&!heldByVr&&!cleaning&&!BillOpen&&painting==null&&stickerDrag==null&&hints!=null&&toolClick!=Time.frameCount){
   try{InvokeButton(AccessTools.Method(hints.GetType(),"ResolveGetTooltipButtonPressed"),hints);}catch(Exception ex){Logger.LogWarning("VR X hint "+ex.Message);}
  }
  UpdateHandsVR(blocked);
  try{UpdateNote(blocked);}catch(Exception e){CleanNote();if(!noteError)Logger.LogWarning("Desk list: "+e);noteError=true;}

  var k=desktopFocus?K.current:null;
  bool both=l.click&&r.click;
  if(toggle&&heldByVr){Logger.LogInfo("Finish grab before opening calibration");return;}
  if(toggle){
   if(open){Close(false);return;}
   desktop=true;page=false;edit=cursorHand;BeginMouse();ReadUI();Array.Copy(v,before,7);open=true;selected=0;prevL=l.pressed;prevR=r.pressed;
   Logger.LogInfo("Opening calibration");
  }
  if(!open)return;
  PanelMouse();if(!open)return;
  var h=highest.GetValue(null,null) as Component;
  var c=h?cameraInUse.GetValue(h,null) as Camera:Camera.main;
  if(!c||worldFailed)return;
  try{
  if(c!=cam||!root){if(root)Destroy(root.gameObject);cam=c;Make();Logger.LogInfo("Panel attached to "+cam.name);}
  SizePanel();root.gameObject.SetActive(false);
  status.text=diag;
  if(UseHands){Point(l,0,prevL);if(open)Point(r,1,prevR);}else{owner=drag=-1;foreach(var dot in pointers)dot.gameObject.SetActive(false);}
  prevL=l.pressed;prevR=r.pressed;
  if(!open)return;

  if(k!=null&&k.enterKey.wasPressedThisFrame){Select(selected);if(!open)return;}
  var axis=l.stick.sqrMagnitude>r.stick.sqrMagnitude?l.stick:r.stick;
  if(k!=null){
   if(k.leftArrowKey.isPressed)axis=Vector2.left;
   if(k.rightArrowKey.isPressed)axis=Vector2.right;
   if(k.upArrowKey.isPressed)axis=Vector2.up;
   if(k.downArrowKey.isPressed)axis=Vector2.down;
  }
  if(axis.sqrMagnitude<.3f)nextStep=0;
  else if(!both&&owner<0&&mouseRow<0&&Time.unscaledTime>=nextStep){
   nextStep=Time.unscaledTime+.18f;
   if(Mathf.Abs(axis.y)>Mathf.Abs(axis.x))selected=(selected+(axis.y>0?11:1))%12;
   else if(selected<7){if(page&&selected>=4)Select(selected);else Change(selected,Value(selected)+Mathf.Sign(axis.x));}
   else selected=7+(selected-7+(axis.x>0?1:4))%5;
  }
  Draw();
  }catch(Exception ex){worldFailed=true;desktop=true;if(root)root.gameObject.SetActive(false);Logger.LogError("VR panel unavailable, desktop fallback: "+ex);}
 }
}

























































