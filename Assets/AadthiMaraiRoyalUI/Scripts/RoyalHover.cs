using UnityEngine;
using UnityEngine.EventSystems;
namespace AadthiMarai.Royal {
public class RoyalHover : MonoBehaviour, IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler,ISelectHandler,IDeselectHandler {
 bool hover,down; Vector3 initial; UnityEngine.UI.Graphic graphic; Color original;
 void Awake(){initial=transform.localScale;graphic=GetComponent<UnityEngine.UI.Graphic>();if(graphic)original=graphic.color;}
 public void OnPointerEnter(PointerEventData e){hover=true;} public void OnPointerExit(PointerEventData e){hover=false;down=false;}
 public void OnPointerDown(PointerEventData e){down=true;} public void OnPointerUp(PointerEventData e){down=false;}
 public void OnSelect(BaseEventData e){hover=true;}public void OnDeselect(BaseEventData e){hover=false;}
 void Update(){transform.localScale=Vector3.Lerp(transform.localScale,initial*(down?.97f:hover?1.025f:1),Time.unscaledDeltaTime*14);if(graphic)graphic.color=Color.Lerp(graphic.color,hover?Color.Lerp(original,new Color(1,.76f,.35f),.28f):original,Time.unscaledDeltaTime*10);}
}

}