using UnityEngine;
public sealed partial class Calibration {
 Renderer[] tinted;
 MaterialPropertyBlock[] previousBlocks;
 void ClearTint(){
  if(tinted==null)return;
  for(int i=0;i<tinted.Length;i++)if(tinted[i]&&previousBlocks[i]!=null)
   tinted[i].SetPropertyBlock(previousBlocks[i].isEmpty?null:previousBlocks[i]);
  tinted=null;previousBlocks=null;
 }
 void BinFeedback(bool valid,bool green=false,bool blue=false){
  if(!valid){ClearTint();return;}
  var item=initial as Component;
  if(!item||tinted!=null)return;
  tinted=item.GetComponentsInChildren<Renderer>();
  previousBlocks=new MaterialPropertyBlock[tinted.Length];
  var paint=new MaterialPropertyBlock();
  for(int i=0;i<tinted.Length;i++){
   var r=tinted[i];
   if(!(r is MeshRenderer||r is SkinnedMeshRenderer))continue;
   var old=previousBlocks[i]=new MaterialPropertyBlock();
   r.GetPropertyBlock(old);r.GetPropertyBlock(paint);
   var red=blue?new Color(.04f,.44f,1f,1):green?new Color(.04f,1f,.18f,1):new Color(1f,.045f,.02f,1);
   paint.SetColor("_BaseColor",red);paint.SetColor("_Color",red);
   paint.SetColor("_EmissionColor",blue?new Color(.01f,.36f,1.6f,1):green?new Color(.02f,1.4f,.1f,1):new Color(1.1f,.015f,.005f,1));
   r.SetPropertyBlock(paint);
  }
 }
}






