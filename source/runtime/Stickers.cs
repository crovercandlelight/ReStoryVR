using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
public sealed partial class Calibration {
 object stickerDrag;
 int stickerHand;
 float stickerAngle,stickerScale=1;
 static void ScaleStickerVR(object __instance,ref Vector2 __result){
  var s=self;if(s&&s.stickerDrag!=null&&ReferenceEquals(__instance,ReadProp(MemberVR(s.stickerDrag,"stickerPanel"),"DragItem")))__result*=s.stickerScale;
 }
 RectTransform stickerPreview;
 Image stickerIcon;
 Type stickerTile;
 static bool StickerUpdateVR(object __instance){
  return !self||!ReferenceEquals(self.stickerDrag,__instance);
 }
 static void StickerLeaveVR(object __instance){
  if(self&&ReferenceEquals(self.stickerDrag,__instance))self.EndStickerVR(true);
 }
 bool BeginStickerVR(GameObject obj,int i,Vector2 point){
  if(painting==null||!paintMenu||stickerDrag!=null)return false;
  var mode=MemberVR(painting,"stickerMode");
  if(mode==null||!ReferenceEquals(mode,MemberVR(painting,"customizationMode")))return false;
  if(stickerTile==null)stickerTile=AccessTools.TypeByName("Restory.UI.Presenters.DevicePaintingTool.Stickers.GUI_DeviceSticker");
  var tile=stickerTile==null||!obj?null:obj.GetComponentInParent(stickerTile) as Component;
  if(!tile&&MemberVR(MemberVR(mode,"stickerPanel"),"stickers") is System.Collections.IList tilesVR){
   for(int n=tilesVR.Count-1;n>=0;n--){
    var candidate=tilesVR[n] as Component;
    if(!candidate||!candidate.gameObject.activeInHierarchy)continue;
    var icon=MemberVR(candidate,"stickerImage") as Image;
    if(icon&&icon.isActiveAndEnabled&&Inside(icon.rectTransform,point,0)){tile=candidate;break;}
   }
  }
  if(!tile||Flag(mode,"ProjectionAnimationInProgress"))return false;
  try{
   var panel=MemberVR(mode,"stickerPanel");
   var drag=ReadProp(panel,"DragItem") as Component;
   if(!drag||ReadProp(drag,"DraggedSticker") as Component)return false;
   AccessTools.Field(mode.GetType(),"selectedGuiSticker").SetValue(mode,tile);
   CallVR(mode,"PressExecuteButton",point);
   if(ReadProp(drag,"DraggedSticker") as Component!=tile)return false;
   stickerScale=1;stickerDrag=mode;stickerHand=i;stickerAngle=drag.transform.eulerAngles.z;
   stickerPreview=WorldPanel("VR sticker",Vector2.one*100,.00055f);
   stickerIcon=Tile(stickerPreview,0,100);
   stickerIcon.sprite=ReadProp(drag,"DraggedStickerIcon") as Sprite;
   Logger.LogInfo("VR sticker pickup "+tile.name+" hand "+i);
   return true;
  }catch(Exception e){Logger.LogWarning("Sticker pickup "+e);EndStickerVR(true);return true;}
 }
 void EndStickerVR(bool cancel){
  var mode=stickerDrag;stickerDrag=null;
  if(stickerPreview)Destroy(stickerPreview.gameObject);
  stickerPreview=null;stickerIcon=null;
  if(mode==null)return;
  pressFrame=-100;armed=false;
  try{
   var panel=MemberVR(mode,"stickerPanel");var drag=ReadProp(panel,"DragItem");
   if(cancel&&ReadProp(drag,"DraggedSticker") as Component){
    CallVR(drag,"SetImageVisible",true);
    CallVR(mode,"DisposeActiveSticker");
    CallVR(panel,"ReturnDraggedSticker");
    CallVR(MemberVR(mode,"deviceStickerEventsService"),"ProcessStickerReturnedToBoard");
    Logger.LogInfo("VR sticker returned");
   }
  }catch(Exception e){Logger.LogWarning("Sticker return "+e);}
 }
 void MoveStickerVR(){
  var mode=stickerDrag;if(mode==null)return;
  try{
   int i=stickerHand;var h=hands[i];
   if(!UseHands||mouseOnly||!h.pose||open||paused||!paintMenu||hands[1].secondary||Time.frameCount-renderFrame>3){EndStickerVR(true);return;}
   var drag=ReadProp(MemberVR(mode,"stickerPanel"),"DragItem") as Component;
   var cam=MemberVR(mode,"gameCamera") as Camera;
   if(!cam||!drag||!(ReadProp(drag,"DraggedSticker") as Component)){EndStickerVR(true);return;}
   var basis=eyeRotation*Quaternion.Inverse(HeadRotation());
   var ray=new Ray(eye+basis*(h.pos-HeadPosition()),basis*Adjust(i,h.rot)*Vector3.forward);
   var mask=(LayerMask)Field(mode,"detectionLayerMask");
   bool valid=Physics.Raycast(ray,out var hit,Range(i),mask.value,QueryTriggerInteraction.Collide);
   var pos=valid?hit.point:ray.GetPoint(.32f);
   if(!valid)stickerPreview.localScale=Vector3.one*(.00055f*stickerScale);
   var normal=valid?hit.normal:-ray.direction;
   if(Vector3.Dot(normal,ray.direction)>0)normal=-normal;
   var pixel=cam.WorldToScreenPoint(pos);
   valid&=pixel.z>0&&cam.pixelRect.Contains((Vector2)pixel);
   float axis=hands[1].stick.x,y=hands[1].stick.y;
   if(Mathf.Abs(y)>.25f&&Mathf.Abs(y)>Mathf.Abs(axis)){
    stickerScale=Mathf.Clamp(stickerScale*Mathf.Exp(y*.9f*Mathf.Min(.05f,Time.unscaledDeltaTime)),.5f,2f);axis=0;
   }
   if(Mathf.Abs(axis)>.2f)stickerAngle=Mathf.Repeat(stickerAngle+axis*105f*Mathf.Min(.05f,Time.unscaledDeltaTime),360);
   drag.transform.rotation=Quaternion.Euler(0,0,stickerAngle);
   var p=(Vector2)pixel;
   if(valid)CallVR(mode,"ProceedInDraggingMode",0f,p);
   var image=MemberVR(drag,"stickerImage") as Image;
   stickerIcon.color=valid&&image?new Color(image.color.r,image.color.g,image.color.b,.9f):new Color(1,.65f,.65f,.8f);
   CallVR(drag,"SetImageVisible",false);
   var up=Vector3.ProjectOnPlane(cam.transform.up,normal);
   if(up.sqrMagnitude<.001f)up=Vector3.ProjectOnPlane(cam.transform.right,normal);
   stickerPreview.SetPositionAndRotation(pos+normal*.003f,Quaternion.LookRotation(-normal,up)*Quaternion.Euler(0,0,stickerAngle));
   if(valid&&ReadProp(drag,"ImageScreenSize") is Vector2 size){
    float width=Vector3.Distance(cam.ScreenToWorldPoint(pixel),cam.ScreenToWorldPoint(pixel+Vector3.right*Mathf.Max(size.x,size.y)));
    stickerPreview.localScale=Vector3.one*Mathf.Clamp(width,.005f,.32f)*.01f;
   }
   LightRay(i);
   if(lines[i]){lines[i].SetPosition(0,ray.origin);lines[i].SetPosition(1,pos);}
   if(!h.pressed){
    if(valid){CallVR(drag,"SetImageVisible",true);CallVR(mode,"ReleaseExecuteButton",p);Logger.LogInfo("VR sticker release "+p);}
    EndStickerVR(!valid);
   }
  }catch(Exception e){Logger.LogWarning("VR sticker move "+e);EndStickerVR(true);}
 }
}
