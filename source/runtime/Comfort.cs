using System;
using UnityEngine;
using HarmonyLib;
public sealed partial class Calibration {
 Vector3 shopOffset,lockedPoint,stickShift;
 Ray lockedRay,restRay;
 bool fine;
 Component invView;
 RectTransform replies;
 Vector2 originalReply;
 readonly Vector3[] cornersUI=new Vector3[4];
 Vector3 BenchPanel(float side,float height){
  LocateDesk();
  return corner+deskFacing*new Vector3(side-halfWidth,height,.49f);
 }
 void FitInventory(Vector3 dim,ref float k){
  if(!invView)return;
  var group=Field(invView,"canvasGroup") as CanvasGroup;
  var panel=group?group.transform as RectTransform:invView.transform as RectTransform;
  if(!panel)return;
  var canvas=panel.GetComponentInParent<Canvas>();
  if(!canvas)return;
  var rt=canvas.rootCanvas.transform as RectTransform;
  if(!rt||rt.rect.width<1||rt.rect.height<1)return;
  panel.GetWorldCorners(cornersUI);
  Vector3 lo=rt.InverseTransformPoint(cornersUI[0]),hi=rt.InverseTransformPoint(cornersUI[2]);
  var center=(lo+hi)*.5f-(Vector3)rt.rect.center;
  float w=Mathf.Abs(dim.x)/rt.rect.width,h=Mathf.Abs(dim.y)/rt.rect.height;
  if(Mathf.Abs(hi.x-lo.x)<10||Mathf.Abs(hi.y-lo.y)<10)return;
  k=Mathf.Min(1.248f/(w*Mathf.Abs(hi.x-lo.x)),1.2f/(h*Mathf.Abs(hi.y-lo.y)));
  quad.position=anchorPos-anchorRot*new Vector3(center.x*w,center.y*h,0)*k;
 }
 void ShopMotion(Hand l,Hand r,bool blocked){
  if(!heldByVr||bench||returning||mouseOnly)fine=false;
  if(blocked||bench||returning||!UseHands||mouseOnly||!surface||!l.pose||l.click||r.click||Time.frameCount-renderFrame>3)return;
  if(l.stick.magnitude<.34f)return;
  LocateDesk();
  var delta=Vector2.ClampMagnitude(l.stick,1)*(.22f*Mathf.Min(Time.unscaledDeltaTime,.05f));
  var pos=Quaternion.Inverse(deskFacing)*shopOffset+new Vector3(delta.x,0,delta.y);
  shopOffset=deskFacing*new Vector3(Mathf.Clamp(pos.x,-.42f,.42f),shopOffset.y,Mathf.Clamp(pos.z,-.32f,.32f));
 }
 Ray FineRay(Ray raw,Hand right){
  bool push=right.pose&&!right.click&&!hands[0].click&&right.stick.magnitude>.34f;
  if(!fine&&!push)return raw;
  if(push)restRay=raw;
  if(!push&&hands[cursorHand].grip&&(Vector3.Angle(restRay.direction,raw.direction)>14f||Vector3.Distance(restRay.origin,raw.origin)>.14f)){
   fine=false;return raw;
  }
  if(!fine){
   LocateDesk();fine=true;lockedRay=raw;stickShift=Vector3.zero;
   var item=initial as Component;
   float d=item?Vector3.Dot(item.transform.position-raw.origin,raw.direction):.8f;
   lockedPoint=raw.GetPoint(Mathf.Clamp(d,.24f,Range(cursorHand)));
   Logger.LogInfo("VR precise placement "+cursorHand);
  }
  if(push){
   var axis=Vector2.ClampMagnitude(right.stick,1);
   stickShift=Vector3.ClampMagnitude(stickShift+deskFacing*new Vector3(axis.x,0,axis.y)*(.19f*Mathf.Min(Time.unscaledDeltaTime,.05f)),.72f);
  }
  var target=lockedPoint+stickShift;
  if(Vector3.Distance(target,lockedRay.origin)<.12f)return lockedRay;
  return new Ray(lockedRay.origin,target-lockedRay.origin);
 }
 readonly RaycastHit[] probe=new RaycastHit[32];
 Type interaction,element,buttonType,projectionType;
 readonly bool[] fastener=new bool[2];
 bool HasTarget(Ray ray,int i){
  fastener[i]=false;
  if(clickType==null||mainScreen||inventoryOpen||paused||choices||pcOpen)return false;
  if(interaction==null){
   interaction=AccessTools.TypeByName("Restory.Gameplay.Common.IInteractionTrigger");
   element=AccessTools.TypeByName("Restory.Gameplay.Elements.ElementBase");
   buttonType=AccessTools.TypeByName("Restory.Gameplay.Elements.ElementButton");
   projectionType=AccessTools.TypeByName("Restory.Gameplay.Elements.ElementProjection");
  }
  int count=Physics.RaycastNonAlloc(ray,probe,Range(i),~0,QueryTriggerInteraction.Collide);
  if(bench&&!heldByVr&&!cleaning){
   for(int k=0;k<count;k++){
    var hit=probe[k].collider;if(!hit)continue;
    var button=buttonType==null?null:hit.GetComponentInParent(buttonType);
    if(button||(element!=null&&hit.GetComponentInParent(element))||(projectionType!=null&&hit.GetComponentInParent(projectionType))||hit.name.IndexOf("screw",StringComparison.OrdinalIgnoreCase)>=0){fastener[i]=true;return true;}
   }
  }
  for(int j=0;j<count;j++){
   var c=probe[j].collider;if(!c)continue;
   var trigger=c.GetComponentInParent(clickType) as Behaviour;
   if(trigger&&trigger.isActiveAndEnabled)return true;
   if(bench){
    if(buttonType!=null&&c.GetComponentInParent(buttonType)||projectionType!=null&&c.GetComponentInParent(projectionType))return true;
    var part=element==null?null:c.GetComponentInParent(element);
    if(part&&!Flag(part,"IsBlocked"))return true;
   }else if(interaction!=null){
    var hit=c.GetComponent(interaction);
    if(hit&&Flag(ReadProp(hit,"InteractiveObject"),"IsInteractable"))return true;
   }
  }
  return false;
 }
 void LightRay(int i){if(lines[i]&&hands[i].pose&&!mouseOnly&&UseHands){hoverAt[i]=Time.frameCount;lines[i].enabled=hands[i].pressed||hands[i].aimOnly||fastener[i];}}
 void MenuBeams(Hand l,Hand r){
  if(beamFailed||Time.frameCount-uiFrame>3||!(paintMenu||dayPage||open||mainScreen||inventoryOpen||paused||choices||pcOpen))return;
  var basis=facing*Quaternion.Inverse(HeadRotation());
  for(int i=0;i<2;i++){
   var h=i==0?l:r;
   if(!h.pose||!visible[i])continue;
   var ray=new Ray(view+basis*(h.pos-HeadPosition()),basis*Adjust(i,h.rot)*Vector3.forward);
   var local=uiMatrix.MultiplyPoint3x4(ray.origin);
   var dir=uiMatrix.MultiplyVector(ray.direction);
   if(Mathf.Abs(dir.z)<.0001f)continue;
   float d=-local.z/dir.z;if(d<=0)continue;
   rays[i]=ray;Beam(i);LightRay(i);
   if(lines[i])lines[i].SetPosition(1,ray.GetPoint(d));
  }
 }
 void RestoreReplies(){if(replies)replies.anchoredPosition=originalReply;replies=null;}
 RectTransform speech;
 Vector2 speechHome;
 void ShiftSpeech(RectTransform panel){
  if(speech!=panel){if(speech)speech.anchoredPosition=speechHome;speech=panel;if(panel)speechHome=panel.anchoredPosition;}
  if(speech&&speech.parent)speech.anchoredPosition=speechHome+(Vector2)speech.parent.InverseTransformVector(Vector3.down*.04f);
 }
 readonly Vector3[] replyCorners=new Vector3[4];
 bool replyFailed;
 // Apply after targeting, including rays requested by sockets and tray previews.
 // Keep both raycasts live for placement and tool use in the other hand.
 void SyncPartRays(){
  for(int i=0;i<lines.Length;i++){
   var line=lines[i];if(!line)continue;
   bool carryingPart=ownedPart&&heldByVr&&i==cursorHand;
   bool turning=bench&&gripOwner==i&&hands[i].pose&&hands[i].grip;
   line.forceRenderingOff=ready&&UseHands&&!mouseOnly&&!paused&&!open&&!pcOpen&&!mainScreen&&!inventoryOpen&&!paintMenu&&!dayPage&&!dialogue&&(carryingPart||turning);
  }
 }
 void LateUpdate(){
  SyncPartRays();
  
  if(!matFault)try{ShowMatLabels();}catch(Exception e){matFault=true;ClearMatLabels();Logger.LogWarning("Mat labels "+e.Message);}
  if(!ready||replyFailed)return;
  try{
   var bubble=dialogue&&conversation&&UseHands&&!mouseOnly&&!choices?Field(conversation,"subtitlePanel") as Component:null;
   ShiftSpeech(bubble?bubble.transform as RectTransform:null);
   if(!choices||!conversation||!UseHands||mouseOnly){RestoreReplies();return;}
   var menu=Field(conversation,"menuPanel");
   var sub=Field(conversation,"subtitlePanel");
   var portrait=sub==null?null:Field(sub,"portraitImage") as Component;
   if(!portrait||!portrait.gameObject.activeInHierarchy)portrait=Field(menu,"pcImage") as Component;
   var face=portrait?portrait.transform as RectTransform:null;
   var holder=Field(menu,"buttonTemplateHolder") as Component;
   var list=holder?holder.transform as RectTransform:null;
   if(!face||!list||!list.parent||face.IsChildOf(list)||!face.gameObject.activeInHierarchy)return;
   if(replies!=list){RestoreReplies();replies=list;originalReply=list.anchoredPosition;}
   var parent=list.parent;
   face.GetWorldCorners(replyCorners);
   float bottom=float.PositiveInfinity;
   foreach(var corner in replyCorners)bottom=Mathf.Min(bottom,parent.InverseTransformPoint(corner).y);
   list.GetWorldCorners(replyCorners);
   float top=float.NegativeInfinity;
   foreach(var corner in replyCorners)top=Mathf.Max(top,parent.InverseTransformPoint(corner).y);
   var options=AccessTools.Property(menu.GetType(),"instantiatedButtons")?.GetValue(menu,null) as System.Collections.IList;
   if(options!=null)foreach(var entry in options){
    var button=entry as Component;
    if(!button||!button.gameObject.activeInHierarchy||!(button.transform is RectTransform box)||!box.IsChildOf(list))continue;
    box.GetWorldCorners(replyCorners);
    foreach(var corner in replyCorners)top=Mathf.Max(top,parent.InverseTransformPoint(corner).y);
   }
   float units=1f/Mathf.Max(.000001f,parent.TransformVector(Vector3.up).magnitude);
   float room=bottom-top-.012f*units;
   var center=parent.InverseTransformPoint(face.TransformPoint(face.rect.center))-parent.InverseTransformPoint(list.TransformPoint(list.rect.center));
   list.anchoredPosition+=new Vector2(center.x,Mathf.Min(room,originalReply.y+.05f*units-list.anchoredPosition.y));
  }catch(Exception ex){RestoreReplies();replyFailed=true;Logger.LogWarning("VR dialogue layout "+ex);}
 }
}





















