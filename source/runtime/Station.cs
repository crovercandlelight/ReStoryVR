using UnityEngine;
public sealed partial class Calibration {
 Component physicalCan,progressPanel;
 LineRenderer binCircle;
 int circleFrame;
 static void RememberCan(object __instance){if(self)self.physicalCan=__instance as Component;}
 static void ReportRecycle(bool __0){if(self)self.Logger.LogInfo("Native recycling accepted="+__0);}
 Vector3 BinStation(){
  LocateDesk();
  // One desk target for all recycling stations.
  var point=physicalCan?Field(physicalCan,"effectPoint") as Transform:null;
  var p=point?point.position:physicalCan?physicalCan.transform.position:corner+deskFacing*new Vector3(-halfWidth+.22f,0,0);
  var col=physicalCan?physicalCan.GetComponent<Collider>():null;
  if(col&&col.enabled&&col.bounds.size.sqrMagnitude>.001f)p=col.bounds.center;
  var front=corner-deskFacing*Vector3.right*halfWidth;
  var forward=deskFacing*Vector3.forward;
  p+=forward*Mathf.Max(0,-.035f-Vector3.Dot(p-front,forward));
  p.y=desk.y+.085f;
  return p;
 }
 void DrawBin(Vector3 center,bool active){
  if(!rayMat)return;
  if(!binCircle){
   binCircle=new GameObject("VR recycling target").AddComponent<LineRenderer>();
   binCircle.loop=true;binCircle.positionCount=48;binCircle.useWorldSpace=true;
   binCircle.sharedMaterial=rayMat;binCircle.startColor=binCircle.endColor=new Color(1,.025f,.02f,1);
   binCircle.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  }
  circleFrame=Time.frameCount;
  binCircle.enabled=true;
  var rot=Quaternion.LookRotation(center-eye,Vector3.up);
  float radius=active ? .024f : .038f;
  binCircle.startWidth=binCircle.endWidth=active ? .049f : .007f;
  for(int j=0;j<48;j++){
   float a=j*Mathf.PI/24;
   binCircle.SetPosition(j,center+rot*new Vector3(radius*Mathf.Cos(a),radius*Mathf.Sin(a),active ? -.09f : -.005f));
  }
 }
 RectTransform progressCanvas,progressRoot,progressParent,progressModal;
 int progressIndex;
 void RestoreProgress(){
  if(progressRoot&&progressParent&&progressRoot.parent==progressCanvas){
   progressRoot.SetParent(progressParent,false);progressRoot.SetSiblingIndex(progressIndex);
  }
  if(progressCanvas)Destroy(progressCanvas.gameObject);
  progressCanvas=progressRoot=progressParent=progressModal=null;
 }
 void PlaceProgress(Vector3 anchor,Quaternion rotation){
  if(!progressPanel)return;
  if(!progressCanvas){
   var modal=Field(progressPanel,"cleaningProgressModal") as Component;
   var group=Field(progressPanel,"canvasGroup") as CanvasGroup;
   if(!modal||!group)return;
   progressModal=modal.transform as RectTransform;
   progressRoot=group.transform as RectTransform;
   if(!progressModal||!progressRoot||!progressModal.IsChildOf(progressRoot)||dock.IsChildOf(progressRoot))return;
   progressParent=progressRoot.parent as RectTransform;
   if(!progressParent||progressRoot.GetComponent<Canvas>()||toolWindow.transform.IsChildOf(progressRoot))return;
   progressIndex=progressRoot.GetSiblingIndex();
   progressCanvas=WorldPanel("VR cleaning objectives",progressParent.rect.size,1);
   progressCanvas.pivot=progressParent.pivot;
   progressRoot.SetParent(progressCanvas,false);
   Logger.LogInfo("VR cleaning station "+anchor+" progress "+progressModal.rect.size);
  }
  if(!progressModal)return;
  var p=progressCanvas;
  var mid=p.InverseTransformPoint(progressModal.TransformPoint(progressModal.rect.center));
  var size=progressModal.rect.size;
  float scale=Mathf.Min(.27f/Mathf.Max(1,size.x),.16f/Mathf.Max(1,size.y),.001f);
  p.localScale=Vector3.one*scale;
  var offset=rotation*Vector3.up*.155f;
  p.SetPositionAndRotation(anchor+offset-rotation*(mid*scale),rotation);
 }
}



