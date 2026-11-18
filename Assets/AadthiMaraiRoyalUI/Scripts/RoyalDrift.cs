using UnityEngine;
namespace AadthiMarai.Royal {
public class RoyalDrift : MonoBehaviour {
 public float phase,amount=3,speed=.4f;
 Vector2 origin; RectTransform rect;
 void Awake(){rect=transform as RectTransform;origin=rect?rect.anchoredPosition:(Vector2)transform.localPosition;}
 void Update(){if(rect)rect.anchoredPosition=origin+new Vector2(Mathf.Sin(Time.unscaledTime*speed+phase)*amount,Mathf.Cos(Time.unscaledTime*speed*.7f+phase)*amount);}
}

}