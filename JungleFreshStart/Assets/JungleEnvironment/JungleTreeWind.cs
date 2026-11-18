using UnityEngine;

[ExecuteAlways]
public sealed class JungleTreeWind : MonoBehaviour
{
 [Range(0,1.5f)] public float swayStrength=.42f;
 [Range(0,.2f)] public float leafFlutter=.065f;
 public float treeHeight;
 public void Configure()
 {
  var renderers=GetComponentsInChildren<Renderer>();
  float top=transform.position.y+1;
  foreach(var renderer in renderers)top=Mathf.Max(top,renderer.bounds.max.y);
  treeHeight=Mathf.Max(1,top-transform.position.y);
  float phase=Mathf.Repeat(transform.position.x*.19f+transform.position.z*.13f,Mathf.PI*2);
  foreach(var renderer in renderers)
  {
   if(renderer.sharedMaterial==null||renderer.sharedMaterial.shader.name!="Jungle/WindTrees")continue;
   var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);
   block.SetFloat("_TreeRootY",transform.position.y);
   block.SetFloat("_TreeHeight",treeHeight);
   block.SetFloat("_TreePhase",phase);
   block.SetFloat("_TreeFlex",swayStrength);
   bool leaves=renderer.name.Contains("Front")||renderer.sharedMaterial.name.ToLowerInvariant().Contains("leav")||renderer.sharedMaterial.name.ToLowerInvariant().Contains("canopy");
   block.SetFloat("_LeafFlutter",leaves?leafFlutter:leafFlutter*.06f);
   renderer.SetPropertyBlock(block);
  }
 }
 void OnEnable(){Configure();}
 void OnValidate(){Configure();}
}
