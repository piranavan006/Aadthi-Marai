using System.Collections;
using UnityEngine;
namespace AadthiMarai.Royal {
public class RoyalReveal : MonoBehaviour {
 CanvasGroup group; Coroutine routine;
 public void Begin(){if(routine!=null)StopCoroutine(routine);routine=StartCoroutine(Reveal());}
 IEnumerator Reveal(){group=GetComponent<CanvasGroup>();float t=0;while(t<.32f){t+=Time.unscaledDeltaTime;float p=Mathf.SmoothStep(0,1,t/.32f);group.alpha=p;transform.localScale=new Vector3(1,Mathf.Lerp(.94f,1,p),1);yield return null;}group.alpha=1;transform.localScale=Vector3.one;routine=null;}
}

}