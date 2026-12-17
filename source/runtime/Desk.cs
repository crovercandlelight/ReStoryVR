using System;
using System.Collections;
using System.Text;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
public sealed partial class Calibration {
 BoxCollider boundary;
 Vector3 corner;
 Behaviour list;
 float halfWidth=.76f;
 bool noteOpen,noteError;
 RectTransform note,originalParent,card,holder;
 int sibling;
 void FindCorner(){
  corner=desk+deskFacing*new Vector3(.76f,0,-.30f);
  if(!boundary)return;
  var t=boundary.transform;
  var center=t.TransformPoint(boundary.center);
  var h=boundary.size*.5f;
  var x=t.TransformVector(Vector3.right*h.x);
  var z=t.TransformVector(Vector3.forward*h.z);
  var right=deskFacing*Vector3.right;
  var front=deskFacing*Vector3.back;
  if(Mathf.Abs(Vector3.Dot(x.normalized,right))<Mathf.Abs(Vector3.Dot(z.normalized,right))){
   var tmp=x;x=z;z=tmp;
  }
  if(Vector3.Dot(x,right)<0)x=-x;
  if(Vector3.Dot(z,front)<0)z=-z;
  if(x.magnitude<.15f||z.magnitude<.08f)return;
  halfWidth=x.magnitude;corner=center+x+z;corner.y=desk.y;
  deskFacing=Quaternion.LookRotation(Vector3.ProjectOnPlane(-z,Vector3.up),Vector3.up);
  Logger.LogInfo("Work surface right corner "+corner+" half width "+x.magnitude);
 }
 static void NoteReady(object __instance){if(self){self.CleanNote();self.list=__instance as Behaviour;}}
 static void NoteGone(object __instance){if(self&&ReferenceEquals(self.list,__instance)){self.CleanNote();self.list=null;}}

 void CleanNote(){
  if(card&&originalParent&&holder&&card.parent==holder){
   card.SetParent(originalParent,false);card.SetSiblingIndex(sibling);
   if(noteOpen&&list)AccessTools.Field(list.GetType(),"pointerEnter").SetValue(list,false);
  }
  if(note)Destroy(note.gameObject);
  card=holder=originalParent=note=null;noteOpen=false;
 }
 static bool AllowNoteHover()=>!self||!self.note;
 void ChangeNote(bool value){
  noteOpen=value;
  AccessTools.Field(list.GetType(),"pointerEnter").SetValue(list,value);
  AccessTools.Method(list.GetType(),"CancelAnim").Invoke(list,null);
  AccessTools.Method(list.GetType(),"UpdateToDoListState").Invoke(list,null);
 }
 void UpdateNote(bool blocked){
  if(noteError)return;
  if(!list||!list.isActiveAndEnabled||mouseOnly||!UseHands||!surface||Time.frameCount-renderFrame>3){
   if(note)CleanNote();return;
  }
  var view=Field(list,"view") as Component;if(!view)return;
  LocateDesk();
  if(!note){
   card=Field(view,"rootContainer") as RectTransform;
   if(!card||!(card.parent is RectTransform parent)||card.rect.width<10)return;
   originalParent=parent;sibling=card.GetSiblingIndex();
   note=WorldPanel("Original task list",card.rect.size,.255f/card.rect.width);
   note.pivot=new Vector2(.5f,0);
   note.gameObject.AddComponent<RectMask2D>();
   holder=(RectTransform)new GameObject("Task anchors",typeof(RectTransform)).transform;
   holder.SetParent(note,false);holder.sizeDelta=parent.rect.size;holder.pivot=parent.pivot;
   card.SetParent(holder,false);
   ChangeNote(false);
  }
  bool show=!blocked&&!heldByVr&&Convert.ToInt32(Field(list,"state"))!=1;
  note.localScale=Vector3.one*(show ? .255f/Mathf.Max(10,card.rect.width):0f);
  if(!show){if(noteOpen)ChangeNote(false);return;}
  if(!noteOpen&&Convert.ToInt32(Field(list,"state"))==2)ChangeNote(false);
  note.SetPositionAndRotation(corner+deskFacing*new Vector3(-.035f,.012f,-.19f),deskFacing*Quaternion.Euler(27,38,0));
  float shown=(float)Field(view,"showAnchorPosY");

  float height=Mathf.Max(70,card.rect.height);
  note.sizeDelta=new Vector2(card.rect.width,height);
  var bottom=card.localPosition+new Vector3(card.rect.center.x,card.rect.yMin,0);
  float slide=Mathf.Clamp(card.anchoredPosition.y-shown,-height+Mathf.Max(60,height*.14f),0);
  holder.localPosition=-bottom+Vector3.up*slide;
  if(!HitPanel(note,cursorHand,out var p)||note.InverseTransformPoint(p).y>height+slide)return;
  LightRay(cursorHand);if(lines[cursorHand])lines[cursorHand].SetPosition(1,p);
  if(pressFrame==Time.frameCount&&!gripAction){pressFrame=-100;ChangeNote(!noteOpen);}
 }
}


