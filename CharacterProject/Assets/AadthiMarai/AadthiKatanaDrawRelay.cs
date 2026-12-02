using UnityEngine;

// Animation events are delivered on the Animator GameObject.
public sealed class AadthiKatanaDrawRelay : MonoBehaviour
{
    public void KatanaDrawContact()
    {
        var owner=GetComponentInParent<AadthiHeroMovement>();
        if(owner)owner.OnKatanaDrawContact();
    }
}
