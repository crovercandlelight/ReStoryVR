using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
public sealed partial class Calibration {
 Type verticalType,bookType;
 Behaviour litLever,bookView,workView;
 RectTransform sheet,sheetParent,sheetCanvas;
 Transform physicalBook;
 int sheetIndex;
 Image pcFilter;
 bool bookFault,leverFault;
 void InstallReading(){
  verticalType=AccessTools.TypeByName("Restory.Gameplay.Equipment.Levers.VerticalLever");
  bookType=AccessTools.TypeByName("Restory.Gameplay.Equipment.NotepadInteractiveWorkplaceItem");
  Hook("Restory.UI.Presenters.Notepad.GUI_NotepadWindow","Show","BookShown");
  Hook("Restory.UI.Views.Notepad.GUI_NonInteractiveAnimatedNotepadWindowForWorkTasksView","Show","WorkShown");
 }
 bool pageRetired;
 static void BookShown(object __instance){
  if(!self)return;
  if(self.bench){self.pageRetired=false;self.UnparkSheets();}self.bookView=__instance as Behaviour;
  var item=Field(__instance,"notepadInteractiveWorkplaceItem") as Component;
  if(item)self.physicalBook=item.transform;
 }
 static void WorkShown(object __instance){if(self)self.workView=__instance as Behaviour;}
 void SetLever(Behaviour next){
  if(litLever==next)return;
  var old=litLever;litLever=next;
  if(old&&old.isActiveAndEnabled) (old as IPointerExitHandler)?.OnPointerExit(null);
  if(next){(next as IPointerEnterHandler)?.OnPointerEnter(null);Logger.LogInfo("VR lever hover "+next.name);}
 }
 void LeverHover(bool blocked){
  Behaviour hit=null;
  if(!blocked&&verticalType!=null&&!heldByVr&&!bench&&UseHands&&!mouseOnly&&!BillOpen&&Time.frameCount-renderFrame<=3){
   for(int n=0;n<2&&!hit;n++){
    int i=n==0?cursorHand:1-cursorHand;if(!hands[i].pose)continue;
    var ray=rays[i];
    int count=Physics.RaycastNonAlloc(ray,probe,Range(i),~0,QueryTriggerInteraction.Collide);
    float nearest=Range(i);
    for(int j=0;j<count;j++){
     var h=probe[j];if(!h.collider||h.distance>nearest)continue;
     var lever=h.collider.GetComponentInParent(verticalType) as Behaviour;
     if(!lever||!lever.isActiveAndEnabled||!Flag(lever,"IsActive"))continue;
     nearest=h.distance;hit=lever;
    }
    if(hit){LightRay(i);if(lines[i])lines[i].SetPosition(1,ray.GetPoint(nearest));}
   }
  }
  SetLever(hit);
 }
 static void Filter(ref Image shade,Transform parent){
  if(shade&&shade.transform.parent!=parent){shade.enabled=false;Destroy(shade.gameObject);shade=null;}
  if(!parent)return;
  if(!shade){
   shade=new GameObject("VR reading shade",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
   shade.raycastTarget=false;shade.color=new Color(0,0,0,.25f);
   var rt=shade.rectTransform;rt.SetParent(parent,false);
   rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
  }
  if(shade.transform.GetSiblingIndex()!=parent.childCount-1)shade.transform.SetAsLastSibling();
 }
 ScrollRect[] listRects;
 Scrollbar[] listBars;
 bool readingList,listReported,listFault;
 void ReadListInput(bool blocked){
  var l=hands[0];
  if(blocked||!UseHands||mouseOnly||heldByVr||BillOpen||!sheet||listFault){
   readingList=false;return;
  }
  if(l.click||hands[1].click||Time.frameCount-renderFrame>3){readingList=false;return;}
  try{
   bool hit=false;Vector3 point=default;
   for(int n=0;n<2;n++){
    int i=n==0?cursorHand:1-cursorHand;
    if(!VisiblePageHit(i,out var pos))continue;
    if(!hit)point=pos;
    hit=true;LightRay(i);
    if(lines[i]){lines[i].SetPosition(0,rays[i].origin);lines[i].SetPosition(1,pos);lines[i].startColor=lines[i].endColor=Color.white;}
   }
   if(!hit||!l.pose||l.stick.magnitude<.21f)readingList=false;
   if(!hit||!l.pose)return;
   readingList=l.stick.magnitude>=.21f;
   float y=l.stick.y;
   if(Mathf.Abs(y)<.24f)return;
   float delta=Mathf.Sign(y)*(Mathf.Abs(y)-.24f)/.76f*Mathf.Min(.05f,Time.unscaledDeltaTime);
   if(!listReported){listRects=sheet.GetComponentsInChildren<ScrollRect>(true);listBars=sheet.GetComponentsInChildren<Scrollbar>(true);}
   ScrollRect best=null;float score=float.NegativeInfinity;
   foreach(var sc in listRects){
    if(!sc||!sc.isActiveAndEnabled||!sc.vertical||!sc.content)continue;
    var vp=sc.viewport?sc.viewport:sc.transform as RectTransform;
    if(!vp||vp.rect.height<=0)continue;
    float gap=sc.content.rect.height-vp.rect.height;
    if(gap<1)continue;
    float rank=(vp.rect.Contains(vp.InverseTransformPoint(point))?1000:0)+gap/vp.rect.height;
    if(rank>score){best=sc;score=rank;}
   }
   if(best){
    var vp=best.viewport?best.viewport:best.transform as RectTransform;
    best.StopMovement();
    float position=Mathf.Clamp01(best.verticalNormalizedPosition+
      delta*Mathf.Clamp(vp.rect.height/(best.content.rect.height-vp.rect.height),.15f,1.8f));
    if(best.verticalScrollbar)best.verticalScrollbar.value=best.verticalScrollbar.direction==Scrollbar.Direction.TopToBottom?1-position:position;
    best.verticalNormalizedPosition=position;
    if(!listReported)Logger.LogInfo("VR status scroll "+best.name);
   }else{
    foreach(var bar in listBars){
     if(!bar||!bar.isActiveAndEnabled)continue;
     if(bar.direction!=Scrollbar.Direction.BottomToTop&&bar.direction!=Scrollbar.Direction.TopToBottom)continue;
     bar.value=Mathf.Clamp01(bar.value+delta*(bar.direction==Scrollbar.Direction.BottomToTop?1:-1));
     if(!listReported)Logger.LogInfo("VR status scrollbar "+bar.name);
     listReported=true;return;
    }
    if(!listReported)Logger.LogInfo("VR status no overflow "+listRects.Length+" lists "+listBars.Length+" bars");
   }
   listReported=true;
  }catch(Exception ex){listFault=true;readingList=false;Logger.LogWarning("Status scroll "+ex);}
 }
 // The game can keep a sliver of either sliding panel visible after the VR canvas is gone.
 readonly System.Collections.Generic.Dictionary<RectTransform,Vector3> parkedSheets=new System.Collections.Generic.Dictionary<RectTransform,Vector3>();
 void ParkSheet(object view){
  var panel=MemberVR(MemberVR(view,"slidingPanelTweener"),"rectTransform") as RectTransform;
  if(!panel)return;
  if(!parkedSheets.ContainsKey(panel))parkedSheets.Add(panel,panel.localScale);
  panel.localScale=Vector3.zero;
 }
 void UnparkSheets(){
  foreach(var pair in parkedSheets)if(pair.Key)pair.Key.localScale=pair.Value;
  parkedSheets.Clear();
 }
 RectTransform lastBoard;
 void ReturnSheet(){
  listRects=null;listBars=null;readingList=false;
  RestoreDuplicate();
  if(sheet&&sheetParent&&sheet.parent==sheetCanvas){
   lastBoard=sheet;
   sheet.SetParent(sheetParent,false);sheet.SetSiblingIndex(sheetIndex);
  }
  if(sheetCanvas)Destroy(sheetCanvas.gameObject);
  sheet=sheetParent=sheetCanvas=null;
 }
 void Reading(){
  if(UseHands&&!mouseOnly&&!mainScreen&&surface&&!bench){
   if(sheetCanvas)ReturnSheet();
   if(lastBoard){
    if(!parkedSheets.ContainsKey(lastBoard))parkedSheets.Add(lastBoard,lastBoard.localScale);
    lastBoard.localScale=Vector3.zero;
   }
   if(bookView)ParkSheet(Field(bookView,"view"));
   if(workView)ParkSheet(workView);
   return;
  }
  if(parkedSheets.Count>0)UnparkSheets();
  if(!UseHands||mouseOnly||!surface||mainScreen){if(sheetCanvas)ReturnSheet();return;}
  var page=bookView&&Flag(bookView,"IsVisible")?Field(bookView,"view") as Component:
   null;
  if(!page){if(sheetCanvas)ReturnSheet();if(workView)ParkSheet(workView);return;}
  var tween=Field(page,"slidingPanelTweener");
  var rect=tween==null?null:Field(tween,"rectTransform") as RectTransform;
  if(sheet!=rect||!sheetCanvas){
   ReturnSheet();
   if(!rect||!(rect.parent is RectTransform parent)||rect.rect.width<10||rect.rect.height<10)return;
   LocateDesk();
   if(!physicalBook&&bookType!=null){
    var item=UnityEngine.Object.FindFirstObjectByType(bookType) as Component;
    if(item)physicalBook=item.transform;
   }
   var pos=BenchPanel(.55f,0);
   if(physicalBook){
    var col=physicalBook.GetComponentInChildren<Collider>();
    var p=col?col.bounds.center:physicalBook.position;
    if(Vector3.Distance(p,desk)<1.55f&&Mathf.Abs(p.y-desk.y)<.35f)pos=p;
   }
   pos+=deskFacing*Vector3.right*.08f;pos.y=desk.y+.205f;
   sheet=rect;sheetParent=parent;sheetIndex=rect.GetSiblingIndex();
   sheetCanvas=WorldPanel("VR item status",parent.rect.size,1);
   sheetCanvas.pivot=parent.pivot;
   rect.SetParent(sheetCanvas,false);
   sheetCanvas.SetPositionAndRotation(pos,Quaternion.LookRotation(pos-eye,Vector3.up));
   // Anchor from the final page center. Positive yaw turns the printed face toward the left.
   sheetCenter=pos-sheetCanvas.right*.175f-sheetCanvas.forward*.10f;
   sheetCenter.y=Mathf.Max(sheetCenter.y,desk.y+.025f+rect.rect.height*1.7f*Mathf.Min(.43f/rect.rect.width,.34f/rect.rect.height)*.5f)+.315f;
   sheetCanvas.rotation=Quaternion.AngleAxis(22f,Vector3.up)*Quaternion.LookRotation(sheetCenter-eye,Vector3.up);
   listRects=rect.GetComponentsInChildren<ScrollRect>(true);
   listBars=rect.GetComponentsInChildren<Scrollbar>(true);
   listReported=false;
   Logger.LogInfo("VR clipboard lists="+listRects.Length+" scrollbars="+listBars.Length);
   Logger.LogInfo("VR status "+page.name+" above book "+pos+" size "+rect.rect.size);
  }
  sheetCanvas.GetComponent<Canvas>().enabled=!(returning||(!bench&&pageRetired)||open||paused||(pcOpen&&!bench)||inventoryOpen||BillOpen||dialogue);
  var visibility=sheetCanvas.GetComponent<CanvasGroup>()??sheetCanvas.gameObject.AddComponent<CanvasGroup>();
  visibility.alpha=sheetCanvas.GetComponent<Canvas>().enabled?1f:0f;
  visibility.blocksRaycasts=visibility.interactable=visibility.alpha>0&&!pcOpen;
  float previousScale=1.7f*Mathf.Min(.43f/Mathf.Max(1,rect.rect.width),.34f/Mathf.Max(1,rect.rect.height));
  const float enlargement=2.2f*1.15f*1.35f;
  float k=previousScale*enlargement;
  sheetCanvas.localScale=Vector3.one*k;
  var targetCenter=sheetCenter;
  HideDuplicate(page);
  if(workView)ParkSheet(workView);
  sheetCanvas.position+=targetCenter-rect.TransformPoint(rect.rect.center);

  if(pcOpen||!sheetCanvas.GetComponent<Canvas>().enabled||heldByVr||!page.GetType().Name.Equals("GUI_NotepadWindowView"))return;
  foreach(var key in sheetKeys){
   var button=Field(page,key) as Button;
   if(!button||!button.isActiveAndEnabled||!button.IsInteractable())continue;
   for(int i=0;i<2;i++){
    if(!HitPanel(button.transform as RectTransform,i,out var pt))continue;
    LightRay(i);if(lines[i])lines[i].SetPosition(1,pt);
    if(i==cursorHand&&pressFrame==Time.frameCount&&!gripAction){
     pressFrame=-100;button.onClick.Invoke();return;
    }
   }
  }
 }
 readonly string[] sheetKeys={"closeButton","pinButton"};Vector3 sheetCenter;
 Image pauseFilter;
 bool pauseShadeError;
 void ShadePause(){
  Transform parent=null;
  if(paused&&pause!=null&&!open){
   var menu=Field(pause,"pauseMenu");
   var slots=Field(menu,"saveSlotsPanel");
   var settings=Field(menu,"settingsMenu");
   var current=Flag(slots,"IsVisible")?Field(slots,"view"):Flag(settings,"IsVisible")?Field(settings,"mainView"):Field(menu,"view");
   var group=current==null?null:Field(current,"canvasGroup") as CanvasGroup;
   if(group)parent=group.transform;
  }
  Filter(ref pauseFilter,parent);
  if(pauseFilter)pauseFilter.color=new Color(0,0,0,.30f);
 }
 void UpdateReading(bool blocked){
  MenuBorders();UpdateGuide();
  if(!pauseShadeError)try{ShadePause();}catch(Exception ex){pauseShadeError=true;Filter(ref pauseFilter,null);Logger.LogWarning("Pause shade "+ex);}
  if(!leverFault)try{LeverHover(blocked);}catch(Exception ex){leverFault=true;Logger.LogWarning("Lever hover "+ex);}
  if(!bookFault)try{Reading();}catch(Exception ex){bookFault=true;ReturnSheet();Logger.LogWarning("Reading panels "+ex);}
 }
}







