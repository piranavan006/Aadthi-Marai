#pragma warning disable 0618
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using Object=UnityEngine.Object;
public static class TempleAnnexExpansion {
 static Transform parent;
 static Material[] stone;
 static Material edge,moss;
 static Mesh unit,column;
 static int counter;
 static GameObject Box(string name,Vector3 p,Vector3 size,Material m,bool collider=true){
  var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localScale=size;
  g.AddComponent<MeshFilter>().sharedMesh=unit;g.AddComponent<MeshRenderer>().sharedMaterial=m;
  if(collider)g.AddComponent<BoxCollider>();return g;
 }
 static Material Stone(int i){return stone[Math.Abs(i)%stone.Length];}
 static void Row(Vector3 start,int count,float step,float h,float depth,bool alongZ,int seed){
  for(int i=0;i<count;i++){float d=step-.06f;Vector3 p=start+(alongZ?Vector3.forward:Vector3.right)*(i*step);Box("Individual weathered ashlar",p,alongZ?new Vector3(depth,h-.05f,d):new Vector3(d,h-.05f,depth),Stone(seed+i));}
 }
 static void Pillar(float x,float z,float height){
  Box("Moulded granite pillar base",new Vector3(x,2.4f,z),new Vector3(5.2f,1.2f,5.2f),Stone(counter++));
  Box("Carved stepped pedestal",new Vector3(x,3.6f,z),new Vector3(4.1f,1.2f,4.1f),edge);
  var g=new GameObject("Ring-carved granite column");g.transform.SetParent(parent,false);g.transform.localPosition=new Vector3(x,4.2f,z);g.transform.localScale=new Vector3(1.6f,height-5.4f,1.6f);g.AddComponent<MeshFilter>().sharedMesh=column;g.AddComponent<MeshRenderer>().sharedMaterial=Stone(counter++);g.AddComponent<MeshCollider>().sharedMesh=column;
  for(int i=0;i<3;i++)Box("Corbel capital moulding",new Vector3(x,height-.6f+i*.38f,z),new Vector3(4+i, .4f,4+i),i==2?moss:edge);
 }
 static void Steps(float z,float width){for(int i=0;i<9;i++)Box("Worn entrance stone step",new Vector3(0,.1f+i*.1f,z+i*1.1f),new Vector3(width,.2f+i*.2f,1.2f),Stone(i));}
 static void Shrine(int index,Vector3 at,float height){
  var g=new GameObject("Temple sanctuary "+(index+1).ToString("00")+" • open porch and stone tower");g.transform.SetParent(parent,false);g.transform.localPosition=at;var outer=parent;parent=g.transform;
  Box("Raised sanctuary platform",new Vector3(0,.9f,0),new Vector3(68,1.8f,68),Stone(index));
  for(int i=0;i<3;i++)Box("Moulded sanctuary plinth",new Vector3(0,.25f+i*.55f,0),new Vector3(70-i,.32f,70-i),i==0?moss:edge);
  Steps(-44,18);
  float ceiling=25+index%3*2;
  for(int y=0;y<11;y++){
   float yy=2.8f+y*2;
   Row(new Vector3(-25,yy,26),9,6,2,3,false,index+y);
   Row(new Vector3(-26,yy,-9),6,6,2,3,true,index+y+1);
   Row(new Vector3(26,yy,-9),6,6,2,3,true,index+y+2);
   Row(new Vector3(-21,yy,-13),2,7,2,3,false,index+y+3);
   Row(new Vector3(14,yy,-13),2,7,2,3,false,index+y+4);
  }
  foreach(float x in new[]{-24f,-12f,12f,24f})Pillar(x,-27,ceiling);
  Box("Sanctuary deep door lintel",new Vector3(0,22,-13),new Vector3(18,3.8f,4.5f),edge);
  Box("Pillared portico roof",new Vector3(0,ceiling+1,0),new Vector3(63,2,63),Stone(index));
  Box("Portico roof eroded cornice",new Vector3(0,ceiling+2.4f,0),new Vector3(65,.65f,65),edge);
  for(int tier=0;tier<7;tier++){
   float w=56-tier*6.1f,step=w/6,y=ceiling+3+tier*(height-ceiling-12)/7,rise=(height-ceiling-12)/7;
   int rows=Math.Max(2,Mathf.RoundToInt((rise-1)/2));float h=(rise-1)/rows;
   for(int row=0;row<rows;row++){
    float yy=y+row*h+h*.5f;
    Row(new Vector3(-w*.5f+step*.5f,yy,-w*.5f),6,step,h,2.5f,false,index+tier+row);
    Row(new Vector3(-w*.5f+step*.5f,yy,w*.5f),6,step,h,2.5f,false,index+tier+row+2);
    Row(new Vector3(-w*.5f,yy,-w*.5f+step*.5f),6,step,h,2.5f,true,index+tier+row+1);
    Row(new Vector3(w*.5f,yy,-w*.5f+step*.5f),6,step,h,2.5f,true,index+tier+row+3);
   }
   for(int k=0;k<2;k++)Box("Broken-edge tower cornice",new Vector3(0,y+rise-.8f+k*.45f,0),new Vector3(w+3+k,.45f,w+3+k),k==1?moss:edge);
   for(int n=-2;n<=2;n++)foreach(int side in new[]{-1,1})Box("Tower moulded stone pilaster",new Vector3(n*w/5,y+rise*.45f,side*(w*.5f+1.4f)),new Vector3(.6f,rise*.75f,.6f),edge,false);
  }
  Box("Ancient crown stone platform",new Vector3(0,height-6,0),new Vector3(19,3,19),Stone(index));
  var crown=GameObject.CreatePrimitive(PrimitiveType.Sphere);crown.name="Weathered rounded shikhara crown";crown.transform.SetParent(parent,false);crown.transform.localPosition=new Vector3(0,height-3.8f,0);crown.transform.localScale=new Vector3(17,7,17);crown.GetComponent<Renderer>().sharedMaterial=edge;
  for(int i=-1;i<=1;i++)Box("Stone kalasha crest",new Vector3(i*5,height+.5f,0),new Vector3(1.4f,3,1.4f),edge,false);
  parent=outer;
 }
 static void Hall(string name,Vector3 at){
  var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=at;var outer=parent;parent=go.transform;
  Box("Raised cloister paving",new Vector3(0,.9f,0),new Vector3(188,1.8f,24),stone[0]);
  for(int i=0;i<15;i++){Pillar(-87+i*12.4f,-8,22);Pillar(-87+i*12.4f,8,22);}
  for(int i=0;i<15;i++)Box("Cloister spanning roof slab",new Vector3(-87+i*12.4f,23,0),new Vector3(12.35f,2,27),Stone(i));
  for(int i=0;i<2;i++)Box("Cloister long eroded cornice",new Vector3(0,24.3f+i*.5f,0),new Vector3(191+i,.4f,28+i),i==1?moss:edge);
  parent=outer;
 }
 public static string Build(){
  if(GameObject.Find("ADDED TEMPLE PRECINCT • eight sanctuaries and two cloisters"))throw new Exception("Expansion already exists; refusing to duplicate it.");
  var originals=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c).ToArray();
  var state=originals.ToDictionary(c=>c,EditorJsonUtility.ToJson);
  var render=Object.FindObjectsByType<MeshFilter>().First(m=>m.sharedMesh&&m.sharedMesh.name.StartsWith("Beveled_"));unit=render.sharedMesh;
  // A normalized existing beveled mesh is reused; no original mesh is edited.
  column=Object.FindObjectsByType<MeshFilter>().First(m=>m.name=="Ancient ring-carved granite pillar").sharedMesh;
  stone=AssetDatabase.FindAssets("t:Material",new[]{TempleStoneRefresh.Dir}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>System.IO.Path.GetFileName(p)[0]>='0'&&System.IO.Path.GetFileName(p)[0]<='9').OrderBy(p=>p).Take(5).Select(p=>AssetDatabase.LoadAssetAtPath<Material>(p)).ToArray();
  edge=AssetDatabase.LoadAssetAtPath<Material>(TempleStoneRefresh.Dir+"06 Eroded stone mouldings.mat");moss=AssetDatabase.LoadAssetAtPath<Material>(TempleStoneRefresh.Dir+"07 Sparsely mossed ledge stone.mat");
  var root=new GameObject("ADDED TEMPLE PRECINCT • eight sanctuaries and two cloisters");parent=root.transform;
  float[] xs={-165,-55,55,165};int n=0;
  for(int row=0;row<2;row++)for(int i=0;i<4;i++)Shrine(n++,new Vector3(xs[i],0,340+row*100),row==0?112+(i%2)*18:92+(i%2)*24);
  Hall("West pillared stone cloister",new Vector3(-110,0,390));Hall("East pillared stone cloister",new Vector3(110,0,390));
  for(int i=0;i<51;i++)Box("Annex processional flagstone",new Vector3(0,.08f,275+i*4),new Vector3(26,.3f,3.92f),Stone(i));
  var differences=state.Where(kv=>EditorJsonUtility.ToJson(kv.Key)!=kv.Value).Select(kv=>kv.Key.name+" "+kv.Key.GetType().Name).ToArray();
  string report="Added 8 enterable stone sanctuaries and 2 pillared cloisters.\nNew precinct bounds: approximately 400 x 210 metres, on the existing ground.\nExisting components changed by expansion: "+differences.Length+"\n"+string.Join("\n",differences);
  File.WriteAllText(TempleStoneRefresh.Evidence+"ExpansionAudit.txt",report);
  if(differences.Length>0)throw new Exception(report);
  EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());return report;
 }
}

