using System;
using UnityEngine;
using UnityEngine.UI;
public sealed partial class Calibration {
 RawImage guide;
 Texture2D guideTexture;
 bool guideFailed;
 readonly Vector3[] guideCorners=new Vector3[4];
 readonly System.Collections.Generic.List<Graphic> guideItems=new System.Collections.Generic.List<Graphic>();
 void DisposeGuide(){
  if(guide)Destroy(guide.gameObject);
  if(guideTexture)Destroy(guideTexture);
 }
 void UpdateGuide(){
  try{
   if(guideFailed||!paused||pause==null||open||!UseHands||mouseOnly||mainScreen){if(guide)guide.gameObject.SetActive(false);return;}
   var menu=Field(pause,"pauseMenu");
   if(menu==null||Flag(Field(menu,"saveSlotsPanel"),"IsVisible")||Flag(Field(menu,"settingsMenu"),"IsVisible")){
    if(guide)guide.gameObject.SetActive(false);return;
   }
   var view=Field(menu,"view");
   var group=view==null?null:Field(view,"canvasGroup") as CanvasGroup;
   var cv=group&&group.gameObject.activeInHierarchy&&group.alpha>.95f?group.GetComponentInParent<Canvas>():null;
   var root=cv?cv.rootCanvas.transform as RectTransform:null;
   if(!root||root.rect.width<1||root.rect.height<1){if(guide)guide.gameObject.SetActive(false);return;}
   var area=root.rect;
   float gap=area.width*.012f;
   float left=area.xMin+area.width*.64f,right=area.xMax-gap;
   float bottom=area.yMin+area.height*.40f,top=area.yMax-area.height*.06f;
   root.GetComponentsInChildren<Graphic>(false,guideItems);
   foreach(var g in guideItems){
    if(!g||(guide&&g.transform.IsChildOf(guide.transform))||g==guide||g==pauseFilter||!g.enabled||g.color.a<=0||g.canvasRenderer.GetInheritedAlpha()<=0)continue;
    g.rectTransform.GetWorldCorners(guideCorners);
    Vector2 lo=root.InverseTransformPoint(guideCorners[0]),hi=lo;
    for(int i=1;i<4;i++){Vector2 pt=root.InverseTransformPoint(guideCorners[i]);lo=Vector2.Min(lo,pt);hi=Vector2.Max(hi,pt);}
    if(hi.x-lo.x>=area.width*.98f&&hi.y-lo.y>=area.height*.98f)continue;
    if(hi.x+gap<=left||lo.x-gap>=right||hi.y+gap<=bottom||lo.y-gap>=top)continue;
    if(hi.x<area.center.x+area.width*.24f)left=hi.x+gap;
    else if(hi.y<area.center.y+area.height*.12f)bottom=hi.y+gap;
    else if(lo.y>area.center.y+area.height*.2f)top=lo.y-gap;
    else {if(guide)guide.gameObject.SetActive(false);return;}
   }
   float width=Mathf.Min(right-left,(top-bottom)*1.5f);
   if(width<area.width*.20f){if(guide)guide.gameObject.SetActive(false);return;}
   if(!guideTexture){
    using(var stream=typeof(Calibration).Assembly.GetManifestResourceStream("Candlelight.Repair.png"))
    using(var ms=new System.IO.MemoryStream()){
     stream.CopyTo(ms);guideTexture=new Texture2D(2,2,TextureFormat.RGBA32,true);
     if(!ImageConversion.LoadImage(guideTexture,ms.ToArray(),true))throw new Exception("Cannot decode guide");
     guideTexture.wrapMode=TextureWrapMode.Clamp;
    }
   }
   if(!guide){
    guide=new GameObject("Candlelight repair controls",typeof(RectTransform),typeof(LayoutElement),typeof(RawImage)).GetComponent<RawImage>();
    guide.GetComponent<LayoutElement>().ignoreLayout=true;
    
    guide.raycastTarget=false;guide.texture=guideTexture;
    var patch=Tile(guide.rectTransform,0,1);
    patch.color=new Color(1f,.946f,.85f,1f);
    var pr=patch.rectTransform;
    pr.anchorMin=new Vector2(.695f,.127f);pr.anchorMax=new Vector2(.976f,.187f);
    pr.offsetMin=pr.offsetMax=Vector2.zero;
    var label=new GameObject("Confirm",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
    label.raycastTarget=false;label.text="Confirm";
    label.color=new Color(.23f,.12f,.065f);
    label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    label.fontSize=43;label.alignment=TextAnchor.MiddleLeft;
    label.rectTransform.SetParent(pr,false);
    label.rectTransform.sizeDelta=new Vector2(432,61);
    Logger.LogInfo("VR pause guide loaded");
   
   }
   var rt=guide.rectTransform;
   if(rt.parent!=root){rt.SetParent(root,false);guide.gameObject.layer=root.gameObject.layer;}
   rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(1536,1024);rt.localScale=Vector3.one*(width/1536f);
   rt.anchoredPosition=new Vector2((left+right)*.5f,(bottom+top)*.5f)-area.center;
   guide.gameObject.SetActive(true);
  }catch(Exception e){guideFailed=true;DisposeGuide();Logger.LogWarning("Controls guide disabled "+e.Message);}
 }
}

public sealed partial class Calibration {
 GameObject matMouse,matHint;
 bool matFault;
 RectTransform matLabels;
 UnityEngine.UI.Text labelVR;
 readonly System.Collections.Generic.List<Behaviour> mutedSigns=new System.Collections.Generic.List<Behaviour>();
 readonly System.Collections.Generic.List<Renderer> mutedMeshes=new System.Collections.Generic.List<Renderer>();
 void ClearMatLabels(){
  foreach(var x in mutedSigns)if(x)x.enabled=true;
  foreach(var x in mutedMeshes)if(x)x.forceRenderingOff=false;
  mutedSigns.Clear();mutedMeshes.Clear();
  if(matLabels)Destroy(matLabels.gameObject);
  matLabels=null;labelVR=null;
 }
 void MuteGuide(GameObject sign){
  if(!sign)return;
  foreach(var x in sign.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))if(x.enabled){mutedSigns.Add(x);x.enabled=false;}
  foreach(var x in sign.GetComponentsInChildren<Renderer>(true))if(!x.forceRenderingOff){mutedMeshes.Add(x);x.forceRenderingOff=true;}
 }
 void ShowMatLabels(){
  if(!ready||!UseHands||mouseOnly||!boundary||!matMouse||mainScreen){
   if(matLabels)ClearMatLabels();return;
  }
  if(!matLabels){
   matLabels=WorldPanel("VR mat controls",new Vector2(480,176),.00058f);
   matLabels.pivot=new Vector2(0,1);
   labelVR=matLabels.gameObject.AddComponent<UnityEngine.UI.Text>();
   labelVR.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
   if(!labelVR.font)throw new System.Exception("No label font");
   labelVR.fontSize=39;labelVR.fontStyle=FontStyle.Bold;
   labelVR.color=new Color(.94f,.98f,1);labelVR.raycastTarget=false;
   MuteGuide(matMouse);MuteGuide(matHint);
  }
  bool hint=matHint&&matHint.activeInHierarchy;
  bool show=bench&&(matMouse.activeInHierarchy||hint);
  if(matLabels.gameObject.activeSelf!=show)matLabels.gameObject.SetActive(show);
  if(!show)return;
  LocateDesk();
  var middle=boundary.transform.TransformPoint(boundary.center);middle.y=desk.y;
  var farLeft=middle*2-corner;
  matLabels.SetPositionAndRotation(farLeft+deskFacing*new Vector3(.36f,.007f,-.042f),deskFacing*Quaternion.Euler(90,0,0));
  labelVR.text=hint?"R stick   Rotate\nL stick   Move\nX           Hint":"R stick   Rotate\nL stick   Move";
 }
}



