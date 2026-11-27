using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AadthiMarai.Royal {
// Animates the painted background and its light sources without moving menu controls.
public sealed class RoyalMenuFire : MonoBehaviour {
 const int FlameWidth = 48, FlameHeight = 96;
 readonly List<Image> flames = new List<Image>();
 readonly List<Image> glows = new List<Image>();
 readonly List<float> strengths = new List<float>();
 readonly List<Image> embers = new List<Image>();
 readonly List<Image> mist = new List<Image>();
 Texture2D flameTexture, glowTexture, mistTexture;
 Sprite flameSprite, glowSprite, mistSprite;
 Image backgroundImage;
 Material backgroundMaterial, previousBackgroundMaterial;
 Color32[] pixels;
 float nextFrame;

 void Start() {
  var ui = GetComponent<RoyalUI>();
  var background = ui ? ui.Find<RectTransform>("ReferenceJungleBackground") : null;
  if (!background) { enabled = false; return; }
  // Fill wider and taller Game views as well as the 16:9 reference layout.
  var atmosphere=background.parent as RectTransform;
  if(atmosphere) Stretch(atmosphere);
  Stretch(background);
  backgroundImage = background.GetComponent<Image>();
  var backgroundShader = Resources.Load<Shader>("RoyalMenuAtmosphere");
  if (backgroundImage && backgroundShader) {
   previousBackgroundMaterial = backgroundImage.material;
   backgroundMaterial = new Material(backgroundShader) { name = "Animated menu atmosphere (runtime)" };
   backgroundImage.material = backgroundMaterial;
  }
  flameTexture = new Texture2D(FlameWidth, FlameHeight, TextureFormat.RGBA32, false);
  flameTexture.name = "Menu flame (runtime)";
  flameTexture.wrapMode = TextureWrapMode.Clamp;
  flameTexture.filterMode = FilterMode.Bilinear;
  pixels = new Color32[FlameWidth * FlameHeight];
  flameSprite = Sprite.Create(flameTexture, new Rect(0, 0, FlameWidth, FlameHeight), new Vector2(.5f, .5f));
  glowTexture = MakeGlowTexture();
  glowSprite = Sprite.Create(glowTexture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f));
  CreateFireSet(background, 1f);
  var flow = GetComponent<RoyalAccountFlow>();
  if (flow && flow.loadingPage) {
   var loadingRect = flow.loadingPage.transform as RectTransform;
   if (loadingRect) {
    Stretch(loadingRect); CreateFireSet(loadingRect, .48f); CreateLoadingAtmosphere(loadingRect);
   }
  }
  AnimateFlame(0f);
 }

 void Stretch(RectTransform rect) {
  rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
  rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
 }

 Texture2D MakeGlowTexture() {
  var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
  texture.name = "Menu fire glow (runtime)";
  texture.wrapMode = TextureWrapMode.Clamp;
  texture.filterMode = FilterMode.Bilinear;
  var colors = new Color32[64 * 64];
  for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) {
   float dx = (x - 31.5f) / 31.5f, dy = (y - 31.5f) / 31.5f;
   float falloff = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
   colors[y * 64 + x] = new Color(1f, .38f, .065f, falloff * falloff * .48f);
  }
  texture.SetPixels32(colors); texture.Apply(false, false); return texture;
 }

 void CreateFireSet(RectTransform parent, float strength) {
  var layerObject = new GameObject("Animated firelight", typeof(RectTransform));
  var layer = layerObject.GetComponent<RectTransform>();
  layer.SetParent(parent, false);
  layer.anchorMin = Vector2.zero; layer.anchorMax = Vector2.one;
  layer.offsetMin = layer.offsetMax = Vector2.zero;
  if (parent.name == "AdventureLoading") layer.SetAsFirstSibling();
  // Normalized positions match the painted lanterns and torches in Background.png.
  AddLight(layer, new Vector2(.057f, .315f), new Vector2(50, 72), new Vector2(205, 205), strength * .75f);
  AddLight(layer, new Vector2(.124f, .487f), new Vector2(23, 37), new Vector2(100, 110), strength * .8f);
  AddLight(layer, new Vector2(.833f, .617f), new Vector2(29, 58), new Vector2(128, 144), strength);
  AddLight(layer, new Vector2(.931f, .574f), new Vector2(12, 26), new Vector2(55, 65), strength * .9f);
 }

 void CreateLoadingAtmosphere(RectTransform parent) {
  mistTexture=new Texture2D(64,64,TextureFormat.RGBA32,false){name="Loading mist",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
  for(int y=0;y<64;y++)for(int x=0;x<64;x++){
   float dx=(x-31.5f)/31.5f,dy=(y-31.5f)/31.5f;
   float fall=Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dy*dy));mistTexture.SetPixel(x,y,new Color(.58f,.72f,.73f,fall*fall*.10f));
  }
  mistTexture.Apply();mistSprite=Sprite.Create(mistTexture,new Rect(0,0,64,64),new Vector2(.5f,.5f));
  var layer=new GameObject("Loading drifting mist and embers",typeof(RectTransform)).GetComponent<RectTransform>();
  layer.SetParent(parent,false);layer.anchorMin=Vector2.zero;layer.anchorMax=Vector2.one;layer.offsetMin=layer.offsetMax=Vector2.zero;layer.SetAsFirstSibling();
  mist.Add(CreateImage("Drifting mist left",layer,new Vector2(.22f,.31f),new Vector2(440,150),mistSprite));
  mist.Add(CreateImage("Drifting mist right",layer,new Vector2(.79f,.24f),new Vector2(380,130),mistSprite));
  for(int i=0;i<16;i++)embers.Add(CreateImage("Floating ember",layer,new Vector2(.12f,.2f),new Vector2(12,12),glowSprite));
 }
 void AddLight(RectTransform parent, Vector2 anchor, Vector2 size, Vector2 glowSize, float strength) {
  var glow = CreateImage("Fire glow", parent, anchor, glowSize, glowSprite);
  var flame = CreateImage("Moving flame", parent, anchor, size, flameSprite);
  glows.Add(glow); flames.Add(flame); strengths.Add(strength);
 }
 Image CreateImage(string name, RectTransform parent, Vector2 anchor, Vector2 size, Sprite sprite) {
  var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
  var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
  rect.anchorMin = rect.anchorMax = anchor; rect.anchoredPosition = Vector2.zero; rect.sizeDelta = size;
  var image = go.GetComponent<Image>(); image.sprite = sprite; image.raycastTarget = false;
  return image;
 }
 void Update() {
  if (!flameTexture) return;
  float t = Time.unscaledTime;
  if (backgroundMaterial) backgroundMaterial.SetFloat("_MenuTime", t);
  if (t >= nextFrame) { nextFrame = t + 1f / 24f; AnimateFlame(t); }
  for(int i=0;i<mist.Count;i++)if(mist[i]){
   float x=(i==0?.22f:.79f)+Mathf.Sin(t*.22f+i*1.8f)*.025f;
   var rect=mist[i].rectTransform;rect.anchorMin=rect.anchorMax=new Vector2(x,i==0?.31f:.24f);
  }
  for(int i=0;i<embers.Count;i++)if(embers[i]){
   float age=Mathf.Repeat(t*(.035f+(i%4)*.006f)+i*.137f,1f);
   float x=(i%2==0?.08f:.82f)+(i%5)*.025f+Mathf.Sin(t*.8f+i)*.009f;
   var rect=embers[i].rectTransform;rect.anchorMin=rect.anchorMax=new Vector2(x,.18f+age*.5f);
   embers[i].color=new Color(1f,.75f,.35f,Mathf.Sin(age*Mathf.PI)*.8f);
  }
  for (int i = 0; i < flames.Count; i++) {
   if (!flames[i]) continue;
   float flicker = .82f + .12f * Mathf.Sin(t * 8.1f + i * 1.7f) + .06f * Mathf.Sin(t * 15.3f + i);
   flames[i].color = new Color(1f, 1f, 1f, strengths[i] * flicker);
   glows[i].color = new Color(1f, 1f, 1f, strengths[i] * (.62f + .38f * flicker));
   flames[i].rectTransform.localScale = new Vector3(.91f + .10f * flicker, .90f + .16f * flicker, 1f);
   flames[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, 4f * Mathf.Sin(t * 3.4f + i * 2f));
  }
 }
 void AnimateFlame(float t) {
  for (int y = 0; y < FlameHeight; y++) for (int x = 0; x < FlameWidth; x++) {
   float v = y / (float)(FlameHeight - 1), u = x / (float)(FlameWidth - 1) - .5f;
   float noise = Mathf.PerlinNoise(u * 3.6f + 2.1f, v * 3.8f - t * 1.9f);
   float detail = Mathf.PerlinNoise(u * 7.4f + 7.3f + t * .22f, v * 8.6f - t * 3.2f);
   float sway = (noise - .5f) * .16f * v + Mathf.Sin(t * 4f + v * 7f) * .018f * v;
   float width = Mathf.Lerp(.27f, .015f, v) * (.8f + .35f * noise);
   float edge = Mathf.Clamp01((width - Mathf.Abs(u - sway)) * 17f);
   float baseFade = Mathf.Clamp01(v * 12f), tipFade = Mathf.Clamp01((1f - v) * 4f);
   float alpha = edge * baseFade * tipFade * Mathf.Clamp01(.62f + .55f * detail);
   var color = Color.Lerp(new Color(1f, .92f, .63f), new Color(1f, .31f, .025f), Mathf.Clamp01(v * .95f));
   color.a = alpha; pixels[y * FlameWidth + x] = color;
  }
  flameTexture.SetPixels32(pixels); flameTexture.Apply(false, false);
 }
 void OnDestroy() {
  if (backgroundImage && backgroundImage.material == backgroundMaterial) backgroundImage.material = previousBackgroundMaterial;
  if (backgroundMaterial) Destroy(backgroundMaterial);
  if (flameSprite) Destroy(flameSprite); if (glowSprite) Destroy(glowSprite); if(mistSprite)Destroy(mistSprite);
  if (flameTexture) Destroy(flameTexture); if (glowTexture) Destroy(glowTexture); if(mistTexture)Destroy(mistTexture);
 }
}
}
