using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
namespace AadthiMarai.Royal {
// TMP retains accessible Unicode text and font fallbacks. Windows GDI supplies Indic shaping:
// unlike raw TMP glyph layout this reorders vowel signs and forms conjuncts.
[ExecuteAlways]
public class RoyalIndicText : MonoBehaviour {
 TMP_Text label; UnityEngine.UI.RawImage shaped;
 string previous; int prevW,prevH,prevSize,prevWeight;
 static Dictionary<string,Texture2D> cache=new Dictionary<string,Texture2D>();
 void SetTextAlpha(float alpha){label.canvasRenderer.SetAlpha(alpha);foreach(var sub in label.GetComponentsInChildren<TMP_SubMeshUI>(true))sub.canvasRenderer.SetAlpha(alpha);}
 void OnEnable(){Canvas.willRenderCanvases-=HideUnshapedText;Canvas.willRenderCanvases+=HideUnshapedText;Refresh();}
 void OnDisable(){Canvas.willRenderCanvases-=HideUnshapedText;if(label)SetTextAlpha(1);if(shaped)shaped.gameObject.SetActive(false);}
 void HideUnshapedText(){if(label&&label.enabled&&shaped&&shaped.isActiveAndEnabled&&shaped.texture)SetTextAlpha(0);}
 void LateUpdate(){Refresh();if(shaped&&shaped.gameObject.activeSelf)SetTextAlpha(0);}
 public void Refresh() {
  if(!label)label=GetComponent<TMP_Text>();if(!label)return;
  if(!label.enabled){if(shaped)shaped.gameObject.SetActive(false);return;}
  bool indic=false;foreach(char c in label.text??"")if(c>='\u0B80'&&c<='\u0DFF'){indic=true;break;}
  bool native=Application.platform==RuntimePlatform.WindowsEditor||Application.platform==RuntimePlatform.WindowsPlayer;
  if(!indic||!native){if(shaped)shaped.gameObject.SetActive(false);SetTextAlpha(1);return;}
  var r=label.rectTransform.rect;int w=Mathf.Clamp(Mathf.CeilToInt(r.width*1.5f),1,2400),h=Mathf.Clamp(Mathf.CeilToInt(r.height*1.5f),1,1200);
  if(w<2||h<2)return;
  if(!shaped){foreach(Transform child in transform){if(child.name=="IndicShaping"){child.gameObject.SetActive(false);if(Application.isPlaying)Destroy(child.gameObject);else DestroyImmediate(child.gameObject);}}var g=new GameObject("IndicShaping",typeof(RectTransform),typeof(UnityEngine.UI.RawImage));g.hideFlags=HideFlags.DontSave;g.transform.SetParent(transform,false);var rt=(RectTransform)g.transform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=Vector2.zero;rt.offsetMax=Vector2.zero;shaped=g.GetComponent<UnityEngine.UI.RawImage>();shaped.raycastTarget=false;}
  shaped.color=label.color;
  int size=Mathf.RoundToInt(label.fontSize*1.5f);int weight=(label.fontStyle&FontStyles.Bold)!=0?700:400;
  if(previous!=label.text||prevW!=w||prevH!=h||prevSize!=size||prevWeight!=weight||shaped.texture==null) {
   previous=label.text;prevW=w;prevH=h;prevSize=size;prevWeight=weight;
   int align=(label.alignment==TextAlignmentOptions.Center||label.alignment==TextAlignmentOptions.Midline)?1:0;
   string key=weight+"|"+previous+"|"+w+"|"+h+"|"+size+"|"+align;
   if(!cache.TryGetValue(key,out var texture)){texture=Raster(previous,w,h,size,align,weight);if(texture)cache[key]=texture;}
   shaped.texture=texture;
  }
  shaped.gameObject.SetActive(shaped.texture!=null);SetTextAlpha(shaped.texture?0:1);
 }
 [StructLayout(LayoutKind.Sequential)]struct RECT{public int left,top,right,bottom;}
 [StructLayout(LayoutKind.Sequential)]struct INFO{public uint size;public int width,height;public ushort planes,bits;public uint compression,imageSize;public int x,y;public uint used,important;}
 [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")]static extern IntPtr CreateDIBSection(IntPtr dc,ref INFO info,uint usage,out IntPtr bits,IntPtr section,uint offset);
 [DllImport("gdi32.dll",CharSet=CharSet.Unicode)]static extern IntPtr CreateFontW(int h,int w,int esc,int ori,int weight,uint italic,uint underline,uint strike,uint charset,uint precision,uint clip,uint quality,uint pitch,string face);
 [DllImport("gdi32.dll")]static extern uint SetTextColor(IntPtr dc,uint color);
 [DllImport("gdi32.dll")]static extern uint SetBkColor(IntPtr dc,uint color);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int DrawTextW(IntPtr dc,string text,int length,ref RECT rect,uint format);
 static Texture2D Raster(string text,int width,int height,int size,int align,int weight) {
  IntPtr dc=IntPtr.Zero,bmp=IntPtr.Zero,f=IntPtr.Zero,old=IntPtr.Zero,oldf=IntPtr.Zero;
  try{
   dc=CreateCompatibleDC(IntPtr.Zero);INFO info=new INFO{size=40,width=width,height=-height,planes=1,bits=32};
   IntPtr bits;bmp=CreateDIBSection(dc,ref info,0,out bits,IntPtr.Zero,0);old=SelectObject(dc,bmp);Marshal.Copy(new byte[width*height*4],0,bits,width*height*4);
   f=CreateFontW(-size,0,0,0,weight,0,0,0,1,0,0,4,0,"Nirmala UI");oldf=SelectObject(dc,f);
   SetTextColor(dc,0xFFFFFF);SetBkColor(dc,0);
   RECT measure=new RECT{right=width,bottom=height};DrawTextW(dc,text,text.Length,ref measure,(uint)(0x400|0x10|0x800|align));
   while(measure.bottom>height&&size>16){
    SelectObject(dc,oldf);DeleteObject(f);size-=2;
    f=CreateFontW(-size,0,0,0,weight,0,0,0,1,0,0,4,0,"Nirmala UI");SelectObject(dc,f);
    measure=new RECT{right=width,bottom=height};DrawTextW(dc,text,text.Length,ref measure,(uint)(0x400|0x10|0x800|align));
   }
   RECT rect=new RECT{top=Math.Max(0,(height-measure.bottom)/2),right=width,bottom=height};
   DrawTextW(dc,text,text.Length,ref rect,(uint)(0x10|0x800|align));
   byte[] bytes=new byte[width*height*4];Marshal.Copy(bits,bytes,0,bytes.Length);
   var pixels=new Color32[width*height];for(int y=0;y<height;y++)for(int x=0;x<width;x++){int i=(y*width+x)*4;byte a=Math.Max(bytes[i],Math.Max(bytes[i+1],bytes[i+2]));pixels[(height-y-1)*width+x]=new Color32(255,255,255,a);}
   var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);texture.name="Shaped Indic text";texture.SetPixels32(pixels);texture.Apply(false,true);return texture;
  }catch(Exception e){Debug.LogWarning("Royal Indic shaping: "+e.Message);return null;}
  finally{if(oldf!=IntPtr.Zero)SelectObject(dc,oldf);if(old!=IntPtr.Zero)SelectObject(dc,old);if(f!=IntPtr.Zero)DeleteObject(f);if(bmp!=IntPtr.Zero)DeleteObject(bmp);if(dc!=IntPtr.Zero)DeleteDC(dc);}
 }
}
}
