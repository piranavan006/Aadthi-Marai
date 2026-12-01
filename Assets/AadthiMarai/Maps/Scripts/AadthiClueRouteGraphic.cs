using UnityEngine;using UnityEngine.UI;
[RequireComponent(typeof(CanvasRenderer))]
public sealed class AadthiClueRouteGraphic : MaskableGraphic {
 public AadthiMapData data;public Vector3[] worldRoute;
 public bool dashed=false;public float strokeWidth=1.8f;
 protected override void OnPopulateMesh(VertexHelper vh){
 // Keep the destination undisclosed as a route; the player explores the temple.
 vh.Clear();if(gameObject.name=="Surveyed route to northeast clue"||!data||worldRoute==null)return;var r=rectTransform.rect;
 Vector2 P(Vector3 w){var uv=data.WorldToUV(w);return new Vector2(r.xMin+uv.x*r.width,r.yMin+uv.y*r.height);}
 void Quad(Vector2 a,Vector2 b){var delta=b-a;if(delta.sqrMagnitude<.000001f)return;var n=new Vector2(-delta.y,delta.x).normalized*strokeWidth*.5f;int k=vh.currentVertCount;vh.AddVert(a-n,color,Vector2.zero);vh.AddVert(a+n,color,Vector2.zero);vh.AddVert(b+n,color,Vector2.zero);vh.AddVert(b-n,color,Vector2.zero);vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);}
 for(int i=1;i<worldRoute.Length;i++){var a=P(worldRoute[i-1]);var b=P(worldRoute[i]);float length=Vector2.Distance(a,b);if(length<.001f)continue;if(!dashed){Quad(a,b);continue;}var d=(b-a)/length;for(float t=0;t<length;t+=7)Quad(a+d*t,a+d*Mathf.Min(t+4.5f,length));}
 if(!dashed)foreach(var w in worldRoute){var p=P(w);int k=vh.currentVertCount;vh.AddVert(p,color,Vector2.zero);for(int j=0;j<8;j++){float theta=j*Mathf.PI*.25f;vh.AddVert(p+new Vector2(Mathf.Cos(theta),Mathf.Sin(theta))*strokeWidth*.5f,color,Vector2.zero);}for(int j=0;j<8;j++)vh.AddTriangle(k,k+1+j,k+1+(j+1)%8);}
 }}
