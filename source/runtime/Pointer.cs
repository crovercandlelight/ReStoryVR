using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
public sealed partial class Calibration {
 Matrix4x4 uiMatrix;
 Vector3 view;
 Quaternion facing;
 int uiFrame=-100,uiHand=1,downHand=-1;
 bool[] down=new bool[2],visible=new bool[2];
 Vector2[] pixels=new Vector2[2];
 Vector2 lastPixel;
 GameObject hover,pressedUI;
 PointerEventData pointer;
 readonly List<RaycastResult> results=new List<RaycastResult>();
 Transform settingsOwner;
 Vector3 priorPos,priorScale;
 Quaternion priorRot;
 void RestorePanel(Transform t){
  if(!settingsOwner||settingsOwner!=t)return;
  if(quad){quad.localScale=priorScale;quad.localPosition=priorPos;quad.localRotation=priorRot;}
  settingsOwner=null;
 }
 void CaptureUi(Transform t){
  if(!quad||!quad.gameObject.activeInHierarchy)return;
  if(open&&!settingsOwner){
   settingsOwner=t;priorPos=quad.localPosition;priorRot=quad.localRotation;priorScale=quad.localScale;
   quad.SetPositionAndRotation(t.position+t.forward*panelDistance,t.rotation);
   var dim=quad.lossyScale;
   float k=PanelScale/UIScale;
   if(Mathf.Abs(dim.x)>.001f&&Mathf.Abs(dim.y)>.001f)
    quad.localScale=new Vector3(priorScale.x*Screen.width*k/Mathf.Abs(dim.x),priorScale.y*Screen.height*k/Mathf.Abs(dim.y),priorScale.z);
  }
  uiMatrix=quad.worldToLocalMatrix;view=t.position;facing=t.rotation;uiFrame=Time.frameCount;
 }
 bool Project(Hand h,int i,out Vector2 pixel){
  pixel=default;
  if(!h.pose||Time.frameCount-uiFrame>4)return false;
  var basis=facing*Quaternion.Inverse(HeadRotation());
  var p=uiMatrix.MultiplyPoint3x4(view+basis*(h.pos-HeadPosition()));
  var dir=uiMatrix.MultiplyVector(basis*Adjust(i,h.rot)*Vector3.forward);
  if(Mathf.Abs(dir.z)<.0001f||-p.z/dir.z<=0)return false;
  var q=p-dir*(p.z/dir.z);
  pixel=new Vector2((.5f+q.x)*Screen.width,(.5f-q.y)*Screen.height);
  return Mathf.Abs(q.x)<=.5f&&Mathf.Abs(q.y)<=.5f;
 }
 void Dots(){
  if(Event.current.type!=EventType.Repaint)return;
  var color=GUI.color;
  for(int i=0;i<2;i++)if(visible[i]){
   GUI.color=down[i]?Color.white:i==0?teal:gold;
   GUI.DrawTexture(new Rect(pixels[i].x-8,Screen.height-pixels[i].y-8,16,16),Texture2D.whiteTexture);
  }
  GUI.color=color;
 }
 void LeavePointer(){
  if(pointer!=null){
   if(hover)ExecuteEvents.Execute(hover,pointer,ExecuteEvents.pointerExitHandler);
   if(pressedUI)ExecuteEvents.Execute(pressedUI,pointer,ExecuteEvents.pointerUpHandler);
   if(pointer.dragging&&pointer.pointerDrag)ExecuteEvents.Execute(pointer.pointerDrag,pointer,ExecuteEvents.endDragHandler);
  }
  pointer=null;hover=pressedUI=null;downHand=-1;
 }
 ScrollRect pcDrop;
 int nextDropScan;
 readonly Vector3[] dropCorners=new Vector3[4];
 void TrackDropdown(){
  if(!pcOpen||paused){pcDrop=null;return;}
  if(pcDrop&&pcDrop.isActiveAndEnabled)return;
  pcDrop=null;
  if(Time.frameCount<nextDropScan)return;
  nextDropScan=Time.frameCount+5;
  foreach(var hit in results){
   if(!hit.gameObject)continue;
   var canvas=hit.gameObject.GetComponentInParent<Canvas>();
   if(!canvas)continue;
   foreach(var sc in canvas.rootCanvas.GetComponentsInChildren<ScrollRect>()){
    if(!sc.isActiveAndEnabled||!sc.vertical||!sc.content)continue;
    if(sc.name!="Dropdown List"&&sc.name!="Dropdown List(Clone)")continue;
    pcDrop=sc;
    var rt=(RectTransform)sc.transform;
    var root=(RectTransform)canvas.rootCanvas.transform;
    rt.GetWorldCorners(dropCorners);
    float bottom=root.InverseTransformPoint(dropCorners[0]).y;
    float top=root.InverseTransformPoint(dropCorners[1]).y;
    float extra=root.rect.yMin+root.rect.height*.08f-bottom;
    if(extra>0&&top-bottom>extra+root.rect.height*.12f){
     float cut=rt.rect.height*extra/(top-bottom);
     rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,rt.rect.height-cut);
     rt.anchoredPosition+=Vector2.up*cut*(1-rt.pivot.y);
     Canvas.ForceUpdateCanvases();
    }
    sc.StopMovement();return;
   }
   break;
  }
 } 
 void NativeUi(Hand l,Hand r,bool blocked){
  bool enabled=stickerDrag==null&&UseHands&&!mouseOnly&&!blocked&&!heldByVr&&(paintMenu||dayPage||mainScreen||paused||pcOpen||choices||inventoryOpen||(cleaning&&!dock));
  bool fresh=false;
  float maxDelta=2;
  for(int i=0;i<2;i++){
   Hand h=i==0?l:r;
   var last=pixels[i];
   visible[i]=(enabled||open&&UseHands)&&Project(h,i,out pixels[i]);
   bool edge=h.pressed&&!down[i];down[i]=h.pressed;
   if(TypeAtPc(i,h,edge,enabled))edge=false;
   if(enabled&&downHand<0&&visible[i]){
    float delta=(pixels[i]-last).sqrMagnitude;
    if(edge||!fresh&&delta>maxDelta){uiHand=i;maxDelta=delta;fresh=edge;}
   }
  }
  var es=EventSystem.current;
  if(!enabled||!es){if(pointer!=null)LeavePointer();return;}
  if(downHand>=0)uiHand=downHand;
  if(!visible[uiHand]&&downHand<0)uiHand=1-uiHand;
  if(!visible[uiHand]){LeavePointer();return;}
  var pt=pixels[uiHand];
  if(pointer==null){pointer=new PointerEventData(es){pointerId=-101,button=PointerEventData.InputButton.Left};lastPixel=pt;}
  var e=pointer;e.position=pt;e.delta=pt-lastPixel;lastPixel=pt;
  results.Clear();es.RaycastAll(e,results);
  TrackDropdown();
  RaycastResult result=default;
  foreach(var rr in results)if(rr.module is GraphicRaycaster&&rr.gameObject){result=rr;break;}
  e.pointerCurrentRaycast=result;
  var obj=result.gameObject;
  if(fresh&&paintMenu&&BeginStickerVR(obj,uiHand,pt)){LeavePointer();return;}
  if(!fresh&&(paintMenu||mainScreen||paused||inventoryOpen||pcOpen))ScrollMenu(l,r,obj,e);
  if(cleaning&&!paused&&!mainScreen&&!pcOpen&&!choices&&!inventoryOpen){
   if(toolTile==null||!obj||!obj.GetComponentInParent(toolTile)){
    visible[uiHand]=false;LeavePointer();return;
   }
   if(fresh&&cleaning&&(uiHand!=1||!r.primary))fresh=false;
   if(fresh)toolClick=Time.frameCount;
  }
  if(choices&&!paused&&!mainScreen&&responseType!=null){
   var response=obj?obj.GetComponentInParent(responseType) as Behaviour:null;
   if(!response||!response.isActiveAndEnabled)obj=null;
   else if(fresh&&downHand<0){
    var button=response.GetComponent<Button>();
    if(!button||button.IsInteractable()){
     Logger.LogInfo("VR reply "+response.name);
     HarmonyLib.AccessTools.Method(responseType,"OnClick").Invoke(response,null);
    }
    LeavePointer();return;
   }
  }
  var next=obj?ExecuteEvents.GetEventHandler<IPointerEnterHandler>(obj):null;
  if(next!=hover){
   if(hover)ExecuteEvents.Execute(hover,e,ExecuteEvents.pointerExitHandler);
   hover=e.pointerEnter=next;
   if(hover)ExecuteEvents.Execute(hover,e,ExecuteEvents.pointerEnterHandler);
  }
  if(fresh&&obj&&downHand<0){
   downHand=uiHand;e.pressPosition=pt;e.pointerPressRaycast=result;e.clickCount=1;e.clickTime=Time.unscaledTime;
   e.eligibleForClick=true;
   pressedUI=ExecuteEvents.ExecuteHierarchy(obj,e,ExecuteEvents.pointerDownHandler);
   if(!pressedUI)pressedUI=ExecuteEvents.GetEventHandler<IPointerClickHandler>(obj);
   e.pointerPress=pressedUI;e.rawPointerPress=obj;
   e.pointerDrag=ExecuteEvents.GetEventHandler<IDragHandler>(obj);
   if(e.pointerDrag)ExecuteEvents.Execute(e.pointerDrag,e,ExecuteEvents.initializePotentialDrag);
   Logger.LogInfo("Menu press "+obj.name+" "+pt);
  }
  if(downHand<0)return;
  if(down[downHand]){
   if(e.pointerDrag&&!(pcDrop&&e.pointerDrag==pcDrop.gameObject&&pressedUI)&&(pt-e.pressPosition).sqrMagnitude>100&&!e.dragging){
    ExecuteEvents.Execute(e.pointerDrag,e,ExecuteEvents.beginDragHandler);e.dragging=true;
   }
   if(e.dragging&&e.pointerDrag)ExecuteEvents.Execute(e.pointerDrag,e,ExecuteEvents.dragHandler);
   return;
  }
  if(pressedUI)ExecuteEvents.Execute(pressedUI,e,ExecuteEvents.pointerUpHandler);
  if(pressedUI&&obj&&ExecuteEvents.GetEventHandler<IPointerClickHandler>(obj)==pressedUI&&
    (!e.dragging||e.pointerDrag==pressedUI))ExecuteEvents.Execute(pressedUI,e,ExecuteEvents.pointerClickHandler);
  if(e.dragging&&e.pointerDrag)ExecuteEvents.Execute(e.pointerDrag,e,ExecuteEvents.endDragHandler);
  downHand=-1;e.dragging=false;e.eligibleForClick=false;pressedUI=e.pointerPress=e.pointerDrag=null;
 }
}










