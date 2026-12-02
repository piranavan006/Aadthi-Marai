using UnityEngine;

public class AadthiFollowCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0, 2.4f, -4.5f);
    void LateUpdate()
    {
        if (!target) return;
        transform.position = Vector3.Lerp(transform.position, target.position + offset, 1 - Mathf.Exp(-8 * Time.deltaTime));
        transform.LookAt(target.position + Vector3.up);
    }
}
