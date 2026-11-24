using UnityEngine;
[RequireComponent(typeof(CanvasRenderer))]
public sealed class AadthiTempleBoundaryGraphic : UnityEngine.UI.MaskableGraphic {
 public AadthiMapData data;
 protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh){vh.Clear();if(!data)return;var r=rectTransform.rect;
 Vector2 P(float x,float z){var uv=data.WorldToUV(new Vector3(x,0,z));return new Vector2(r.xMin+uv.x*r.width,r.yMin+uv.y*r.height);}
 void Line(float x1,float z1,float x2,float z2){var a=P(x1,z1);var b=P(x2,z2);var n=new Vector2(-(b-a).y,(b-a).x).normalized*1.1f;int k=vh.currentVertCount;vh.AddVert(a-n,color,Vector2.zero);vh.AddVert(a+n,color,Vector2.zero);vh.AddVert(b+n,color,Vector2.zero);vh.AddVert(b-n,color,Vector2.zero);vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);}
 void Water(float x1,float z1,float x2,float z2){var a=P(x1,z1);var b=P(x2,z2);var tint=new Color(.15f,.46f,.54f,.88f);int k=vh.currentVertCount;vh.AddVert(new Vector2(a.x,a.y),tint,Vector2.zero);vh.AddVert(new Vector2(a.x,b.y),tint,Vector2.zero);vh.AddVert(new Vector2(b.x,b.y),tint,Vector2.zero);vh.AddVert(new Vector2(b.x,a.y),tint,Vector2.zero);vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);}
 Water(-574,164,54,186);Water(-574,710,54,740);Water(-574,186,-544,710);Water(24,186,54,710);
 Line(-540,198,-264,198);Line(-256,198,20,198);Line(-540,198,-540,710);Line(20,198,20,710);Line(-540,710,20,710);
 // Short gate cheeks make the single southern opening legible.
 Line(-264,194,-264,202);Line(-256,194,-256,202);
 }}
