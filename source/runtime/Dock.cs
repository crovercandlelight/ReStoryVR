using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using HarmonyLib;
public sealed partial class Calibration {
 Behaviour toolWindow;
 RectTransform dock,wrist;
 Image wristIcon;
 CanvasGroup trayMask;
 bool dockFailed,priorBlocks;
 float priorAlpha;
 Image[] icons;
 Button[] tiles;
 static RectTransform WorldPanel(string title,Vector2 size,float scale){
  var rt=(RectTransform)new GameObject(title,typeof(RectTransform),typeof(Canvas)).transform;
  var c=rt.GetComponent<Canvas>();c.renderMode=RenderMode.WorldSpace;c.sortingOrder=32002;
  rt.sizeDelta=size;rt.localScale=Vector3.one*scale;return rt;
 }
 static Image Tile(RectTransform parent,float x,float size){
  var t=(RectTransform)new GameObject("Tool",typeof(RectTransform),typeof(Image)).transform;
  t.SetParent(parent,false);t.sizeDelta=Vector2.one*size;t.anchoredPosition=new Vector2(x,0);
  var im=t.GetComponent<Image>();im.preserveAspect=true;im.raycastTarget=false;return im;
 }
 void ReleaseDock(){
  RestoreProgress();
  if(trayMask){trayMask.alpha=priorAlpha;trayMask.blocksRaycasts=priorBlocks;}
  trayMask=null;
  if(dock)Destroy(dock.gameObject);if(wrist)Destroy(wrist.gameObject);
  dock=wrist=null;tiles=null;icons=null;
 }
 bool HitPanel(RectTransform rect,int i,out Vector3 point){
  point=default;if(!hands[i].pose)return false;
  var ray=rays[i];
  if(!new Plane(rect.forward,rect.position).Raycast(ray,out float distance)||distance>Range(i))return false;
  point=ray.GetPoint(distance);return rect.rect.Contains(rect.InverseTransformPoint(point));
 }
 bool lastLeftToolButton, leftToolTap;
 void UpdateDock(bool blocked){
  activeVisual=null;
  if(!bench||!cleaning||!toolWindow||!toolWindow.isActiveAndEnabled||!UseHands||mouseOnly||dockFailed||
     !(bool)Field(toolWindow,"isShown")||Time.frameCount-renderFrame>3){
   if(dock||trayMask)ReleaseDock();return;
  }
  var tools=(IList)Field(toolWindow,"cleaningTools");
  int n=0;
  foreach(Behaviour tile in tools)if(tile&&tile.isActiveAndEnabled)n++;
  if(n==0){ReleaseDock();return;}
  if(!dock||tiles.Length!=n){
   ReleaseDock();LocateDesk();
   dock=WorldPanel("Bench tools",new Vector2(n*120,120),Mathf.Min(.0008f,.44f/(120*n)));
   var bg=dock.gameObject.AddComponent<Image>();bg.color=new Color(.21f,.11f,.055f,.97f);bg.raycastTarget=false;
   wrist=WorldPanel("Right wrist",Vector2.one*100,.00059f);
   Tile(wrist,0,100).color=new Color(.05f,.12f,.15f,.93f);wristIcon=Tile(wrist,0,88);
   icons=new Image[n];tiles=new Button[n];
   for(int j=0;j<n;j++){
    var border=Tile(dock,(j-(n-1)*.5f)*120,108);
    icons[j]=Tile(border.rectTransform,0,94);
   }
   trayMask=Field(toolWindow,"canvasGroup") as CanvasGroup;
   if(trayMask){priorAlpha=trayMask.alpha;priorBlocks=trayMask.blocksRaycasts;}
   Logger.LogInfo("VR cleaning tray tiles "+n);
  }
  if(trayMask){trayMask.alpha=0;trayMask.blocksRaycasts=false;}
  dock.gameObject.SetActive(!blocked);
  wrist.gameObject.SetActive(false);
  if(progressCanvas)progressCanvas.GetComponent<Canvas>().enabled=!blocked;
  if(blocked)return;
  var anchor=BenchPanel(.29f,.20f);
  var rotation=deskFacing*Quaternion.Euler(12,16,0);
  dock.SetPositionAndRotation(anchor,rotation);
  PlaceProgress(anchor,rotation);
  int selectedSlot=-1;int k=0;
  foreach(Behaviour tile in tools){
   if(!tile||!tile.isActiveAndEnabled)continue;
   var button=tiles[k]=Field(tile,"selectToolButton") as Button;
   var info=Field(tile,"toolInfo");
   var sprite=info==null?null:AccessTools.Property(info.GetType(),"Icon")?.GetValue(info,null) as Sprite;
   if(!sprite&&button&&button.image)sprite=button.image.sprite;
   if(!sprite)throw new InvalidOperationException("Missing tool image");
   bool selected=(bool)Field(tile,"isSelected");if(selected)selectedSlot=k;if(selected)activeVisual=info as UnityEngine.Object;
   var icon=icons[k++];icon.sprite=sprite;
   icon.color=button&&button.interactable?Color.white:Color.gray;
   icon.transform.parent.GetComponent<Image>().color=selected?gold:new Color(.64f,.43f,.25f);
   if(selected&&hands[toolHand].pose&&sprite){
    var pose=eyeRotation*Quaternion.Inverse(HeadRotation())*hands[toolHand].rot;
    var pos=rays[toolHand].origin+pose*new Vector3(.012f,.05f,-.085f);
    wrist.SetPositionAndRotation(pos,Quaternion.LookRotation(pos-eye,Vector3.up));
    wristIcon.sprite=sprite;wrist.gameObject.SetActive(true);
   }
  }
  if(heldByVr)return;
  for(int i=0;i<2;i++){
   if(!HitPanel(dock,i,out var hit))continue;
   LightRay(i);if(lines[i])lines[i].SetPosition(1,hit);
   int index=Mathf.Clamp(Mathf.FloorToInt(dock.InverseTransformPoint(hit).x/120+n*.5f),0,n-1);
   icons[index].transform.parent.GetComponent<Image>().color=teal;
   bool leftSelect=i==0&&(leftToolTap||(hands[1].primary&&cursorHand==1&&pressFrame==Time.frameCount&&!HitPanel(dock,1,out _)));
   if(!leftSelect&&(i!=cursorHand||pressFrame!=Time.frameCount||!hands[i].pressed))continue;
   if(usingTool||stroke!=null||heldByVr)continue;
   var b=tiles[index];
   toolClick=consumed=Time.frameCount;pressFrame=-100;armed=false;
   if(!b||!b.isActiveAndEnabled)return;
   bool same=selectedSlot==index;
   if(!same&&!b.IsInteractable())return;
   cursorHand=toolHand=i;ironHit=false;paintHand=-1;
   if(!same)b.onClick.Invoke();
   Logger.LogInfo("VR tool slot "+index+" hand "+i);
   return;
  }
 }
}











