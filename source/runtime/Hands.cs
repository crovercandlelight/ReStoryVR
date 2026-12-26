using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Obj=UnityEngine.Object;

public sealed partial class Calibration {
 Obj activeVisual,shownVisual;
 Collider cleanTarget;
 GameObject toolGhost;
 float retryModel;
 bool failedHands;
 BepInEx.Configuration.ConfigEntry<int> handOpacity;
 class Ghost {
  public Transform root;
  public float curl=.5f,precision,can;
  public Mesh mesh;
  public readonly Vector3[] path=new Vector3[13];
  public float lastCurl=-1,lastPrecision,lastCan;
  public bool lastPressed;
  public Vector3[] verts=new Vector3[16*(10+5*15)];
  public Color[] light=new Color[16*(10+5*15)];
  public List<int> indices=new List<int>();
  public int offset;
  public void Ring(Vector3 center,Quaternion rot,float rx,float ry,bool first=false,float coverage=1){
   for(int k=0;k<16;k++){
    float a=k*Mathf.PI/8;
    int n=offset+k;
    verts[n]=center+rot*new Vector3(Mathf.Cos(a)*rx,Mathf.Sin(a)*ry,0);
    if(indices==null)continue;
    float v=.91f+.09f*Mathf.Sin(a);
    light[n]=new Color(v,v,v,coverage);
    if(first)continue;
    int m=offset+(k+1)%16;
    indices.Add(n-16);indices.Add(m-16);indices.Add(n);
    indices.Add(n);indices.Add(m-16);indices.Add(m);
   }
   offset+=16;
  }
 }
 readonly Ghost[] ghosts=new Ghost[2];
 Material[] ghostInk=new Material[2];
 void ClearHands(){
  ClearDetail();
  foreach(var g in ghosts)if(g!=null){if(g.root)Destroy(g.root.gameObject);if(g.mesh)Destroy(g.mesh);}
  foreach(var m in ghostInk)if(m)Destroy(m);
  if(toolGhost)Destroy(toolGhost);
 }
 Ghost MakeGhost(int i){
  var shader=Shader.Find("Sprites/Default")??Shader.Find("Unlit/Transparent");
  ghostInk[i]=new Material(shader);
  float opacity=Mathf.Clamp(handOpacity.Value,0,100)*.01f;
  // Sprite shader draws both the near and far surfaces.
  if(shader.name=="Sprites/Default")opacity=1-Mathf.Sqrt(1-opacity);
  ghostInk[i].color=i==0?new Color(.42f,.94f,1,opacity):new Color(1,.84f,.54f,opacity);
  var g=new Ghost{root=new GameObject("VR ghost "+i).transform};ghosts[i]=g;
  g.mesh=new Mesh{name="Candlelight glove"};g.mesh.MarkDynamic();
  g.root.gameObject.AddComponent<MeshFilter>().sharedMesh=g.mesh;
  var r=g.root.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=ghostInk[i];
  r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
  return g;
 }
 static readonly float[] palmZ={-80,-78,-72,-54,-31,-13,9,25,34,37};
 static readonly float[] palmX={0,22,29,31,36,42,44,42,36,0};
 static readonly float[] palmY={0,13,17,18,19,20,18,15,10,0};
 static void Sculpt(Ghost g,float side,bool pressed){
  if(Mathf.Abs(g.curl-g.lastCurl)<.001f&&g.precision==g.lastPrecision&&g.can==g.lastCan&&pressed==g.lastPressed)return;
  g.lastCurl=g.curl;g.lastPrecision=g.precision;g.lastCan=g.can;g.lastPressed=pressed;
  g.offset=0;
  for(int k=0;k<10;k++)g.Ring(new Vector3(0,0,palmZ[k]*.001f),Quaternion.identity,palmX[k]*.001f,palmY[k]*.001f,k==0);
  for(int f=0;f<5;f++){
   Vector3 p=f==4?new Vector3(side*.022f,-.005f,-.023f):new Vector3(side*(.029f-.019f*f),0,.027f-(f==3?.006f:f==2?.002f:0));
   Quaternion q=Quaternion.identity;
   float width=f==4?.012f:f==3?.0084f:.0097f;
   g.Ring(p,q,width*1.04f,width*1.08f,true,0);g.path[0]=p;
   for(int j=0;j<3;j++){
    float flex=g.curl+(f==3?.08f:f==0?-.06f:0);
    float bend=flex*(j==0?63:j==1?85:54);
    bend=Mathf.Lerp(bend,f==0?(j==0?27:39):f==1?49:f==4?68:59,g.precision);
    bend=Mathf.Lerp(bend,f==0?(j==0?15:pressed?43:27):j==0?52:j==1?64:42,g.can);
    var next=q*(f==4?Quaternion.Euler(bend*.44f,side*(j==0?46-15*g.precision:-18-g.curl*18-9*g.precision),0):
      Quaternion.Euler(bend,j==0?side*(1.5f-f)*4*(1-g.curl):0,0));
    float len=(j==0?.039f:j==1?.024f:.018f)*(f==3?.76f:f==2?.96f:f==1?1.08f:f==4?.93f:1);
    for(int n=1;n<=4;n++){
     p+=Quaternion.Slerp(q,next,Mathf.Min(1,n*.5f))*Vector3.forward*(len*.25f);
     g.path[4*j+n]=p;
    }
    q=next;
   }
   // Smooth the original grip path while pinning the fingertip and root.
   // Transport the section along the curve to avoid sharp joint seams.
   var frame=Quaternion.identity;
   for(int n=1;n<=12;n++){
    var path=g.path;
    int lo=Mathf.Max(0,n-2),hi=Mathf.Min(12,n+2);
    Vector3 center=n==12?p:(path[lo]+4*path[n-1]+6*path[n]+4*path[n+1]+path[hi])/16;
    Vector3 tangent=n==12?q*Vector3.forward:path[hi]-path[lo]+2*(path[n+1]-path[n-1]);
    frame=Quaternion.FromToRotation(frame*Vector3.forward,tangent)*frame;
    float w=width*(1.04f-.26f*n/12);
    g.Ring(center,frame,w,w*1.03f,false,Mathf.SmoothStep(0,1,n/(f==4?4f:2f)));
   }
   q=frame;
   g.Ring(p+q*Vector3.forward*width*.52f,q,width*.59f,width*.56f);
   g.Ring(p+q*Vector3.forward*width*.78f,q,0,0);
  }
  g.mesh.vertices=g.verts;
  if(g.indices!=null){g.mesh.colors=g.light;g.mesh.SetTriangles(g.indices,0);g.indices=null;}
  g.mesh.RecalculateBounds();
 }
 void UpdateHandsVR(bool blocked){
  if(failedHands)return;
  try{
   bool show=UseHands&&!mouseOnly&&Time.frameCount-renderFrame<=3&&!mainScreen;
   var basis=eyeRotation*Quaternion.Inverse(HeadRotation());
   for(int i=0;i<2;i++){
    var h=hands[i];var g=ghosts[i];
    if(!show||!h.pose){if(g!=null&&g.root)g.root.gameObject.SetActive(false);continue;}
    if(g==null||!g.root)g=MakeGhost(i);
    g.root.gameObject.SetActive(true);
    float side=i==0?1:-1;
    var pose=basis*Adjust(i,h.rot);
    g.root.SetPositionAndRotation(eye+basis*(h.pos-HeadPosition())-pose*Vector3.up*.029f,pose*Quaternion.Euler(0,0,side*64));
    bool aim=Time.frameCount-hoverAt[i]<=2&&!heldByVr;
    bool equipped=i==toolHand&&!blocked&&(AirbrushSelected||cleaning&&activeVisual);
    float step=Time.unscaledDeltaTime*7f;
    g.precision=Mathf.MoveTowards(g.precision,equipped&&!AirbrushSelected&&(visualKind==0||visualKind==1)?1:0,step);
    g.can=Mathf.MoveTowards(g.can,equipped&&(AirbrushSelected||visualKind==2)?1:0,step);
    float target=equipped?.76f:h.grip||h.pressed||heldByVr&&cursorHand==i?.94f:aim?.16f:.46f;
    g.curl=Mathf.MoveTowards(g.curl,target,Time.unscaledDeltaTime*4.8f);
    Sculpt(g,side,h.pressed);
   }
   bool spraying=AirbrushSelected;
   if(cleaning&&selectedToolVR&&(!activeVisual||selectedToolVR.GetType().Name=="SolderingToolInfo"))activeVisual=selectedToolVR;
   if(!show||blocked||(!spraying&&(!cleaning||!activeVisual))||!hands[toolHand].pose){if(toolGhost)toolGhost.SetActive(false);return;}
   if(spraying){
    if(visualKind!=4||!toolGhost){if(toolGhost)Destroy(toolGhost);shownVisual=null;visualKind=4;DetailModel(true);}
    toolGhost.SetActive(true);HoldVisualVR(rays[toolHand],Vector3.zero,basis,toolHand);return;
   }
   if(shownVisual!=activeVisual||!toolGhost&&Time.unscaledTime>retryModel){
    if(toolGhost)Destroy(toolGhost);toolGhost=null;shownVisual=activeVisual;retryModel=Time.unscaledTime+3;
    try{BuildHeldModel(activeVisual);}catch(Exception ex){Logger.LogWarning("VR tool mesh "+ex.Message);}
   }
   if(!toolGhost)return;
   var ray=rays[toolHand];var tip=ray.GetPoint(.16f);
   if(visualKind==1&&ironHit)tip=ironTip;
   else if(cleanTarget&&cleanTarget.enabled&&cleanTarget.Raycast(ray,out var hit,Range(toolHand)))tip=hit.point;
   else if(!cleanTarget&&Physics.Raycast(ray,out var other,.55f))tip=other.point;
   toolGhost.SetActive(true);HoldVisualVR(ray,tip,basis,toolHand);
  }catch(Exception ex){failedHands=true;ClearHands();Logger.LogWarning("VR hand display "+ex);}
 }
 GameObject NativeModel(Obj info,int kind){
  var prefab=ReadProp(info,"ViewPrefab") as GameObject;
  GameObject fallback=prefab;
  foreach(Component v in UnityEngine.Object.FindObjectsByType(AccessTools.TypeByName("Restory.Gameplay.Equipment.Views.ToolView"),FindObjectsSortMode.None)){
   string type=v.GetType().Name;
   
   if(kind==1&&type=="SolderingToolView"&&MemberVR(v,"model") is GameObject iron)return iron;
   if(MemberVR(v,"toolInfo") as Obj==info&&MemberVR(v,"viewInstance") is GameObject instance)return instance;
  }
  if(kind==2){
   var air=UnityEngine.Object.FindFirstObjectByType(AccessTools.TypeByName("Restory.Gameplay.Tooltips.CompressedAirTooltipActivator")) as Component;
   if(air&&air.GetComponentInChildren<MeshFilter>())return air.gameObject;
  }
  return fallback;
 }
 void BuildHeldModel(Obj info){
  var category=ReadProp(info,"ToolsCategory") as Obj;
  string id=(info.name+" "+info.GetType().Name+" "+(category?category.name:"")+" "+(ReadProp(info,"Icon") as Sprite)?.name).ToLowerInvariant();
  int kind=id.Contains("solder")?1:id.Contains("air")||id.Contains("aerosol")||id.Contains("spray")||id.Contains("dust")?2:id.Contains("brush")?0:3;
  visualKind=kind;
  if(kind==1){IronModelVR();return;}
  if(kind==0){DetailModel(false);Logger.LogInfo("VR standalone brush");return;}
  var source=NativeModel(info,kind);
  Logger.LogInfo("VR model "+id+" source="+(source?source.name:"none"));
  if(!source)return;
  var root=new GameObject("VR contact");root.SetActive(false);
  try{
   var hub=new GameObject("Visual only").transform;hub.SetParent(root.transform,false);
   var bounds=new Bounds();bool any=false;
   var frame=source.transform;
   var verts=new List<Vector3>();
   foreach(var filter in source.GetComponentsInChildren<MeshFilter>(true)){
    var mesh=filter.sharedMesh;var r=filter.GetComponent<MeshRenderer>();if(!mesh||!r||!r.enabled)continue;
    if(source.activeInHierarchy&&!filter.gameObject.activeInHierarchy)continue;
    var child=new GameObject("Surface").transform;child.SetParent(hub,false);
    var t=filter.transform;child.localPosition=Quaternion.Inverse(frame.rotation)*(t.position-frame.position);
    child.localRotation=Quaternion.Inverse(frame.rotation)*t.rotation;child.localScale=t.lossyScale;
    child.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
    var copy=child.gameObject.AddComponent<MeshRenderer>();copy.sharedMaterials=r.sharedMaterials;copy.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    var box=mesh.bounds;
    for(int n=0;n<8;n++){
     var p=child.TransformPoint(box.center+Vector3.Scale(box.extents,new Vector3((n&1)==0?-1:1,(n&2)==0?-1:1,(n&4)==0?-1:1)));
     if(!any)bounds=new Bounds(p,Vector3.zero);else bounds.Encapsulate(p);any=true;
    }
    if(mesh.isReadable&&mesh.vertexCount<80000)foreach(var vertex in mesh.vertices)verts.Add(child.TransformPoint(vertex));
   }
   if(!any)return;
   var sz=bounds.size;int axis=sz.y>=sz.x&&sz.y>=sz.z?1:sz.x>=sz.z?0:2;
   float length=sz[axis];if(length<.0001f)return;
   Vector3 forward=axis==0?Vector3.right:axis==1?Vector3.up:Vector3.forward;
   float low=0,high=0;
   foreach(var p in verts){
    var v=p-bounds.center;float z=v[axis]/length;v[axis]=0;
    if(z<-.36f)low=Mathf.Max(low,v.sqrMagnitude);if(z>.36f)high=Mathf.Max(high,v.sqrMagnitude);
   }
   if(low>0&&high>0&&(kind==0?low>high:low<high))forward=-forward;
   var end=bounds.center+forward*length*.5f;
   float scale=(kind==1?.205f:kind==2?.17f:.155f)/length;
   hub.localScale=Vector3.one*scale;
   hub.localRotation=Quaternion.FromToRotation(forward,kind==2?Vector3.up:Vector3.forward);
   if(kind==2)hub.localRotation=Quaternion.Euler(0,90,0)*hub.localRotation;
   hub.localPosition=-(hub.localRotation*end)*scale-(kind==2?Vector3.forward*.135f:Vector3.zero);
   toolGhost=root;
  }finally{if(toolGhost!=root)Destroy(root);}
 }
}



public sealed partial class Calibration {
 readonly int[] hoverAt={-10,-10};
 RectTransform splatter;
 Texture2D inkTexture;
 Sprite droplet;
 UnityEngine.UI.Image[] spots=new UnityEngine.UI.Image[32];
 float inkUntil;UnityEngine.UI.Image coat;
 Color sprayTint;
 bool inkFault;
 bool FaceSpray(object mode,int i){
  if(inkFault||Time.frameCount-renderFrame>2)return false;
  var r=rays[i];var delta=eye-r.origin;
  float depth=Vector3.Dot(delta,r.direction);
  if(depth<.15f||depth>.72f||Vector3.Dot(r.direction,eyeRotation*Vector3.forward)>-.55f||
     (delta-r.direction*depth).sqrMagnitude>.0081f)return false;
  try{
   var value=MemberVR(MemberVR(MemberVR(mode,"devicePainter"),"paintingBrush"),"paintingColor");
   if(!(value is Color c))return false;
   sprayTint=c;inkUntil=Time.unscaledTime+3.5f;return true;
  }catch(Exception e){DisableInk(e);return false;}
 }
 void ClearSplatter(){
  if(splatter)Destroy(splatter.gameObject);
  if(droplet)Destroy(droplet);
  if(inkTexture)Destroy(inkTexture);
 }
 void DisableInk(Exception e){inkFault=true;ClearSplatter();Logger.LogWarning("Spray overlay: "+e.Message);}
 void ShowSplatter(){
  if(inkFault)return;
  try{
   float left=inkUntil-Time.unscaledTime;
   if(left<=0||paused||open||mainScreen||!UseHands||mouseOnly){
    if(splatter&&splatter.gameObject.activeSelf)splatter.gameObject.SetActive(false);
    return;
   }
   if(!splatter){
    inkTexture=new Texture2D(64,64,TextureFormat.RGBA32,false);
    for(int y=0;y<64;y++)for(int x=0;x<64;x++){
     float radius=new Vector2(x-31.5f,y-31.5f).magnitude;
     inkTexture.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01((30-radius)*.4f)));
    }
    inkTexture.Apply(false,true);
    droplet=Sprite.Create(inkTexture,new Rect(0,0,64,64),Vector2.one*.5f);
    splatter=WorldPanel("VR paint drops",Vector2.one*1000,.001f);
    coat=Tile(splatter,0,3000);for(int n=0;n<spots.Length;n++){
     float theta=n/4*.7853982f+.21f+(n%4)*.112f;
     float radius=n%4==0?427:n%4==1?310:n%4==2?378:475;
     var im=spots[n]=Tile(splatter,0,n%4==0?202:n%4==1?32:n%4==2?81:47);
     im.sprite=droplet;im.rectTransform.anchoredPosition=new Vector2(Mathf.Cos(theta),Mathf.Sin(theta))*radius;
    }
   }
   splatter.gameObject.SetActive(true);
   splatter.SetPositionAndRotation(eye+eyeRotation*Vector3.forward*.55f,eyeRotation);
   var tint=sprayTint;tint.a=Mathf.SmoothStep(0,1,(left-1f)/.65f);coat.color=tint;tint.a=.75f*Mathf.SmoothStep(0,1,left/2.6f);
   foreach(var dot in spots)dot.color=tint;
  }catch(Exception e){DisableInk(e);}
 }
}








