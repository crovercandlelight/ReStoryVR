using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using HarmonyLib;
public sealed partial class Calibration {
 bool bootDone;
 float bootLimit;
 Camera covered;
 int oldMask;
 Color bootColor;
 CameraClearFlags bootFlags;
 void Awake(){
  bootLimit=Time.realtimeSinceStartup+12f;
  UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering+=StartupClear;
  UnityEngine.Rendering.RenderPipelineManager.endCameraRendering+=Uncover;
 }
 void Uncover(UnityEngine.Rendering.ScriptableRenderContext context,Camera cam){
  if(!covered||cam!=covered)return;
  cam.cullingMask=oldMask;cam.clearFlags=bootFlags;cam.backgroundColor=bootColor;covered=null;
 }
 void StopCurtain(){
  Uncover(default,covered);
  UnityEngine.Rendering.RenderPipelineManager.endCameraRendering-=Uncover;
  UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=StartupClear;
 }
 void StartupClear(UnityEngine.Rendering.ScriptableRenderContext context,Camera cam){
  if(creditScene||InCredits){
   if(cam&&!covered&&cam.cameraType==CameraType.Game&&!cam.targetTexture){
    covered=cam;oldMask=cam.cullingMask;bootFlags=cam.clearFlags;bootColor=cam.backgroundColor;
    cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;cam.cullingMask|=1;
    if(creditScroll)cam.cullingMask|=1<<creditScroll.gameObject.layer;
   }
   return;
  }
  if(startup&&Time.realtimeSinceStartup<bootLimit+12f&&cam&&!covered&&cam.cameraType==CameraType.Game&&!cam.targetTexture){
   covered=cam;oldMask=cam.cullingMask;bootFlags=cam.clearFlags;bootColor=cam.backgroundColor;
   cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
   if(!bootDone||cam.name.Contains("LoadingScreen"))cam.cullingMask=0;
   return;
  }
  if(cam&&!covered&&cam.cameraType==CameraType.Game&&Time.realtimeSinceStartup<bootLimit+18f&&cam.clearFlags==CameraClearFlags.SolidColor){
   var tint=cam.backgroundColor;
   if(tint.r>.65f&&tint.g>.45f&&tint.b<.27f){
    covered=cam;oldMask=cam.cullingMask;bootFlags=cam.clearFlags;bootColor=tint;cam.backgroundColor=Color.black;
    if(startup&&!bootDone&&cam.stereoEnabled&&!cam.targetTexture)cam.cullingMask=0;
    return;
   }
  }
  if(!startup||bootDone||Time.realtimeSinceStartup>bootLimit){
   if(!cam||cam.cameraType!=CameraType.Game||!cam.name.Contains("LoadingScreen"))return;
   if(!covered){covered=cam;oldMask=cam.cullingMask;bootFlags=cam.clearFlags;bootColor=cam.backgroundColor;
    cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
    if(cam.stereoEnabled&&!cam.targetTexture)cam.cullingMask=0;}
   return;
  }
  if(creditScene||InCredits){
   if(cam&&!covered&&cam.cameraType==CameraType.Game&&!cam.targetTexture){
    covered=cam;oldMask=cam.cullingMask;bootFlags=cam.clearFlags;bootColor=cam.backgroundColor;
    cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;cam.cullingMask|=1;
    if(creditScroll)cam.cullingMask|=1<<creditScroll.gameObject.layer;
   }
   return;
  }
  if(startup&&Time.realtimeSinceStartup<bootLimit+12f&&cam&&!covered&&cam.cameraType==CameraType.Game&&!cam.targetTexture){
   covered=cam;oldMask=cam.cullingMask;bootFlags=cam.clearFlags;bootColor=cam.backgroundColor;
   cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
   if(!bootDone||cam.name.Contains("LoadingScreen"))cam.cullingMask=0;
   return;
  }
  if(cam&&!covered&&cam.cameraType==CameraType.Game&&cam.stereoEnabled&&!cam.targetTexture){
   covered=cam;oldMask=cam.cullingMask;bootFlags=cam.clearFlags;bootColor=cam.backgroundColor;
   cam.cullingMask=0;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;return;
  }
  if(!cam||cam.clearFlags!=CameraClearFlags.SolidColor)return;
  var c=cam.backgroundColor;
  if(!covered&&c.r>.65f&&c.g>.45f&&c.b<.27f){cam.backgroundColor=new Color(0,0,0,c.a);Logger.LogInfo("Startup black "+cam.name);}
 }
 Behaviour bill;
 RectTransform paper;
 Button cross;
 bool BillOpen=>bill&&Flag(bill,"IsVisible")&&!paused&&!pcOpen&&!mainScreen&&!inventoryOpen&&!open;
 bool cash;
 int solo,layout,consumed=-100;
 static void BillShown(object __instance){
  if(!self)return;
  self.bill=__instance as Behaviour;
  self.paper=Field(__instance,"paymentTransform") as RectTransform;
  self.cross=Field(__instance,"closeButton") as Button;
  self.anchored=false;
 }
 void Stance(Hand l,Hand r,bool blocked){
  int mask=(l.click?1:0)|(r.click?2:0);
  if(blocked||BillOpen||mouseOnly||!UseHands||!surface||bench||returning||heldByVr||mask==3){
   solo=mask==0?0:-1;return;
  }
  if(mask!=0){if(solo==0)solo=mask;else if(solo!=mask)solo=-1;return;}
  if(solo==2)shopOffset=Vector3.zero;
  if(solo==1)shopOffset.y=shopOffset.y>.1f?0:.42f;
  if(solo>0)Logger.LogInfo("Shop stance "+shopOffset);
  solo=0;
 }
 bool RectInfo(RectTransform rect,out Vector2 center,out Vector2 size){
  center=size=Vector2.zero;
  if(!rect)return false;
  var c=rect.GetComponentInParent<Canvas>();if(!c)return false;
  var root=c.rootCanvas.transform as RectTransform;if(!root||root.rect.width<1||root.rect.height<1)return false;
  var a=root.rect;
  center=UnityEngine.Rect.PointToNormalized(a,root.InverseTransformPoint(rect.TransformPoint(rect.rect.center)));
  rect.GetWorldCorners(cornersUI);
  var diff=root.InverseTransformPoint(cornersUI[2])-root.InverseTransformPoint(cornersUI[0]);
  size=new Vector2(Mathf.Abs(diff.x/a.width),Mathf.Abs(diff.y/a.height));
  return true;
 }
 bool Inside(RectTransform rect,Vector2 pt,float padding){
  if(!RectInfo(rect,out var center,out var size))return false;
  return Mathf.Abs(pt.x-center.x*Screen.width)<=size.x*Screen.width*.5f+padding&&
   Mathf.Abs(pt.y-center.y*Screen.height)<=size.y*Screen.height*.5f+padding;
 }
 bool BillHit(int i,Hand h,out bool close){
  close=false;
  if(!BillOpen||layout!=3||!Project(h,i,out var pt))return false;
  close=cross&&cross.isActiveAndEnabled&&Inside(cross.transform as RectTransform,pt,12);
  return close||Inside(paper,pt,0);
 }
 void BillInput(Hand l,Hand r){
  if(!BillOpen||!UseHands||mouseOnly)return;
  for(int i=0;i<2;i++){
   var h=i==0?l:r;
   visible[i]=BillHit(i,h,out var close);
   if(!visible[i])continue;
   Project(h,i,out pixels[i]);LightRay(i);
   if(heldByVr||!h.pressed||pressFrame!=Time.frameCount||cursorHand!=i)continue;
   consumed=Time.frameCount;pressFrame=-100;
   if(close&&cross.IsInteractable()){Logger.LogInfo("VR bill close");cross.onClick.Invoke();return;}
  }
 }
 void ScrollMenu(Hand l,Hand r,GameObject obj,PointerEventData e){
  if(l.click||r.click||e.dragging)return;
  float y=Mathf.Abs(l.stick.y)>.25f?l.stick.y:r.stick.y;
  if(Mathf.Abs(y)<.25f)return;
  if(pcOpen&&!paused&&(downHand>=0||obj&&obj.name=="Blocker"&&!pcDrop))return;
  var sc=pcDrop?pcDrop:obj?obj.GetComponentInParent<ScrollRect>():null;
  if(!sc)foreach(var hit in results){
   if(!hit.gameObject)continue;
   sc=hit.gameObject.GetComponentInParent<ScrollRect>();if(sc)break;
  }
  if(!sc&&obj&&(mainScreen||paused)){
   var canvas=obj.GetComponentInParent<Canvas>();
   if(canvas)foreach(var candidate in canvas.GetComponentsInChildren<ScrollRect>()){
    if(!candidate.isActiveAndEnabled||!candidate.vertical||!candidate.content)continue;
    if(Inside(candidate.transform as RectTransform,e.position,8)){sc=candidate;break;}
   }
  }
  float dy=Mathf.Clamp(y,-1,1)*Mathf.Min(.05f,Time.unscaledDeltaTime);
  if(sc&&sc.vertical&&sc.content){
   var viewport=sc.viewport?sc.viewport:sc.transform as RectTransform;
   float gap=sc.content.rect.height-viewport.rect.height;
   if(gap>0){sc.StopMovement();sc.verticalNormalizedPosition=Mathf.Clamp01(sc.verticalNormalizedPosition+dy*viewport.rect.height/gap);return;}
  }
  if(pcOpen&&pcDrop&&!paused)return;
  if(obj){e.scrollDelta=new Vector2(0,dy*20);ExecuteEvents.ExecuteHierarchy(obj,e,ExecuteEvents.scrollHandler);e.scrollDelta=Vector2.zero;}
 }
 void MonitorPose(Transform t){
  anchorPos=BenchPanel(-.68f,.47f);
  anchorRot=Quaternion.LookRotation(anchorPos-t.position,Vector3.up);
  var kind=AccessTools.TypeByName("Restory.Gameplay.Equipment.PersonalComputers.PcInteractiveWorkplaceItemVisualizer");
  var item=kind==null?null:UnityEngine.Object.FindFirstObjectByType(kind);
  if(!item)return;
  var rend=Field(item,"renderer") as Renderer;if(!rend)return;
  var p=rend.transform;var center=rend.bounds.center;
  Vector3 normal=p.forward;
  var mf=rend.GetComponent<MeshFilter>();
  if(mf&&mf.sharedMesh){
   var mesh=mf.sharedMesh;int index=(int)Field(item,"materialIndex");
   if(index>=0&&index<mesh.subMeshCount){
    var box=mesh.GetSubMesh(index).bounds;
    if(box.size.sqrMagnitude>.000001f){
     center=p.TransformPoint(box.center);
     var d=box.size;
     normal=d.x<d.y&&d.x<d.z?p.right:d.y<d.z?p.up:p.forward;
    }
   }
  }
  var toward=(t.position-center).normalized;
  if(Vector3.Dot(normal,toward)<0)normal=-normal;
  if(Vector3.Dot(normal,toward)<.35f)normal=toward;
  anchorPos=center+normal*.13f+Vector3.up*.05f;anchorRot=Quaternion.LookRotation(-normal,Vector3.up);
  Logger.LogInfo("VR monitor "+rend.name+" "+anchorPos+" "+anchorRot.eulerAngles);
 }
 void AlignPanel(RectTransform rect,Vector3 dim,float k){
  if(!RectInfo(rect,out var center,out var size))return;
  quad.position=anchorPos-anchorRot*new Vector3((center.x-.5f)*Mathf.Abs(dim.x),(center.y-.5f)*Mathf.Abs(dim.y),0)*k;
 }
}






