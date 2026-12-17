using System;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class Calibration {
 int visualKind=-1;
 Mesh singleBrush,paintGun;
 Material toolInk;
 void ClearDetail(){
  if(ironMesh)Destroy(ironMesh);if(singleBrush)Destroy(singleBrush);
  if(paintGun)Destroy(paintGun);
  if(toolInk)Destroy(toolInk);
 }
 // Revolved profiles in millimetres. Brush tip and spray nozzle sit at local zero.
 class ProfileVR{
  readonly List<Vector3> v=new List<Vector3>();
  readonly List<Color> c=new List<Color>();
  readonly List<int> ix=new List<int>();
  public void Add(int rgb,Vector3 origin,Quaternion rotation,float flat,bool metal,params float[] shape){
   const int count=32;
   Color tint=new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f);
   if(QualitySettings.activeColorSpace==ColorSpace.Linear)tint=tint.linear;
   for(int j=0;j<shape.Length;j+=2){
    int start=v.Count;
    for(int i=0;i<count;i++){
     float a=i*2*Mathf.PI/count,x=Mathf.Cos(a),y=Mathf.Sin(a),radius=shape[j+1];
     v.Add((origin+rotation*new Vector3(x*radius,y*flat*radius,shape[j]))*.001f);
     float l=.72f+.23f*y-.09f*x;
     float spec=metal?.55f*Mathf.Pow(Mathf.Max(0,y*.8f+x*.6f),22):0;
     Color color=tint*l+Color.white*spec;color.a=1;c.Add(color);
     if(j==0)continue;
     int b=start+i,n=start+(i+1)%count;
     ix.Add(b-count);ix.Add(n-count);ix.Add(b);
     ix.Add(b);ix.Add(n-count);ix.Add(n);
    }
   }
  }
  public Mesh Finish(){
   var mesh=new Mesh{name="VR handheld detail"};mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(ix,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
  }
 }
 void DetailModel(bool paint){
  if(!toolInk)toolInk=new Material(Shader.Find("Sprites/Default"));
  Mesh mesh=paint?paintGun:singleBrush;
  if(!mesh){
   var p=new ProfileVR();var z=Vector3.zero;var q=Quaternion.identity;
   if(!paint){
    p.Add(0xb05421,z,q,1,false,-165,0,-164,4,-160,6,-113,7,-70,6,-55,7,-53,0);
    p.Add(0x713119,z,q,1,false,-158,6,-155,6.4f,-151,6.4f);
    p.Add(0xc1c9c8,z,q,.89f,true,-62,0,-62,7.5f,-60,8,-58,7.6f,-35,8.4f,-33,9,-31,8.9f,-31,0);
    for(int i=0;i<3;i++)p.Add(0x657077,z,q,.89f,true,-57+i*3,7.9f,-56+i*3,7.9f);
    p.Add(0xb67436,z,q,.65f,false,-32,8,-24,11,-18,14);
    p.Add(0xf3ba68,z,q,.65f,false,-24,11,-12,16,-4,17,-1,14,0,0);
    for(int i=-6;i<=6;i++){
     var r=Quaternion.Euler(0,i*3,0);
     p.Add(i%2==0?0xe9ad5e:0xffcf81,new Vector3(i*.9f,0,-30),r,.85f,false,0,1,22,2,27,1.5f,28,0);
    }
    mesh=singleBrush=p.Finish();
   }else{
    p.Add(0x526377,z,q,1,true,-162,0,-161,6,-151,8,-99,8,-95,9,-38,9,-25,6,-14,5,-8,3,0,1,0,0);
    p.Add(0xbecbd2,z,q,1,true,-122,8.4f,-118,9,-111,9,-107,8.4f,-97,9,-94,10,-40,10,-28,7);
    for(int j=0;j<5;j++)p.Add(0x38424e,z,q,1,true,-120+j*2,9.3f,-119+j*2,9.3f);
    p.Add(0xe09941,z,q,1,true,-18,6,-14,6,-10,4);
    var up=Quaternion.Euler(-90,0,0);
    p.Add(0x9aa6b6,new Vector3(0,0,-46),up,1,true,7,5,14,7,24,16,35,17,36,16,36,0);
    p.Add(0x627385,new Vector3(0,0,-46),up,1,false,36.1f,15,36.2f,0);
    p.Add(0x525b6a,new Vector3(0,0,-84),up,1,true,-65,0,-65,7,-60,8,-15,9,-9,11,8,4,15,3,16,6,19,6,19,0);
    p.Add(0xb7bfc9,new Vector3(0,0,-84),up,1,true,-60,8.5f,-54,8.5f);
    mesh=paintGun=p.Finish();
   }
  }
  toolGhost=new GameObject(paint?"VR airbrush":"VR dust brush");
  toolGhost.AddComponent<MeshFilter>().sharedMesh=mesh;
  toolGhost.AddComponent<MeshRenderer>().sharedMaterial=toolInk;
 }
 void HoldVisualVR(Ray ray,Vector3 tip,Quaternion basis,int i){
  var g=ghosts[i];float side=i==0?1:-1;
  var pose=Quaternion.LookRotation(ray.direction,basis*hands[i].rot*Vector3.up);
  bool can=visualKind==2,gun=visualKind==4;
  if(can||gun)tip=ray.GetPoint(can?.164f:.113f);
  toolGhost.transform.SetPositionAndRotation(tip,pose);

  Vector3 grip=can?new Vector3(0,-.052f,-.135f):gun?new Vector3(0,-.029f,-.084f):new Vector3(0,0,-.103f);
  var wrist=pose*Quaternion.Euler(0,0,side*(can||gun?88:63))*Quaternion.Euler(0,can||gun?0:-side*22,0);
  var offset=new Vector3(0,can?-.044f:-.025f,can?.026f:.019f);
  g.root.SetPositionAndRotation(tip+pose*grip-wrist*offset,wrist);
 }
}
