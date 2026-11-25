using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways, DisallowMultipleComponent]
public class TempleJungleWind : MonoBehaviour {
 [Range(0,2)] public float strength=.9f;
 [Range(.1f,3)] public float speed=.85f;
 [Range(0,1)] public float gusts=.35f;
 [Range(0,2)] public float leafFlutter=1;
 public Vector3 direction=new Vector3(.8f,0,.45f);
 public bool previewInEditor=true;
 [System.NonSerialized] public int observedFrames;
 [System.NonSerialized] public float observedTime;
 static readonly int Wind=Shader.PropertyToID("_TempleJungleWind");
 static readonly int Detail=Shader.PropertyToID("_TempleJungleWindDetail");
#if UNITY_EDITOR
 double nextPreview;
#endif
 void OnEnable(){Push();
#if UNITY_EDITOR
  EditorApplication.update+=Preview;
#endif
 }
 void OnDisable(){
#if UNITY_EDITOR
  EditorApplication.update-=Preview;
#endif
  Shader.SetGlobalVector(Wind,Vector4.zero);
 }
 void Update(){if(Application.isPlaying){observedFrames++;Push();}}
 void OnValidate(){Push();}
 void Push(){var d=new Vector2(direction.x,direction.z);if(d.sqrMagnitude<.001f)d=Vector2.right;d.Normalize();observedTime=(float)(Time.realtimeSinceStartupAsDouble%10000)*speed;Shader.SetGlobalVector(Wind,new Vector4(d.x,d.y,strength,observedTime));Shader.SetGlobalVector(Detail,new Vector4(gusts,leafFlutter,0,0));}
#if UNITY_EDITOR
 void Preview(){if(!this||!isActiveAndEnabled||Application.isPlaying||!previewInEditor)return;double now=EditorApplication.timeSinceStartup;if(now<nextPreview)return;nextPreview=now+1.0/24;Push();EditorApplication.QueuePlayerLoopUpdate();SceneView.RepaintAll();}
#endif
}
