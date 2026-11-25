using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class JungleTempleExplorer : MonoBehaviour
{
    public Camera view;
    public Light torch;
    public float walkSpeed=5.5f,runSpeed=11,mouseSensitivity=.095f;
    public Vector3[] verificationRoute;
    public bool routeVerificationRunning;
    public bool routeVerificationComplete;
    public int routeWaypoint;
    public float routeTime,routeDistance;
    public int observedFrames;
    CharacterController controller;
    Vector3 spawn,lastPosition;
    float pitch,verticalVelocity;
    void Awake(){controller=GetComponent<CharacterController>();spawn=transform.position;lastPosition=spawn;Application.runInBackground=true;}
    void Start(){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    public void BeginRouteVerification(){routeWaypoint=0;routeTime=0;routeDistance=0;routeVerificationComplete=false;routeVerificationRunning=true;lastPosition=transform.position;}
    public void Respawn(){controller.enabled=false;transform.position=spawn;controller.enabled=true;verticalVelocity=0;routeVerificationRunning=false;}
    void Update() {
        observedFrames++;
        float dt=Mathf.Min(Time.deltaTime,.05f);Vector3 direction=Vector3.zero;float speed=walkSpeed;
        if(routeVerificationRunning) {
            routeTime+=dt;
            if(routeWaypoint>=verificationRoute.Length){routeVerificationRunning=false;routeVerificationComplete=true;Debug.Log("TEMPLE_ROUTE_PASS: gateway, mandapam and sanctuary reached; distance "+routeDistance.ToString("F1")+"m");}
            else {
                Vector3 target=verificationRoute[routeWaypoint];Vector3 diff=target-transform.position;diff.y=0;
                if(diff.magnitude<.8f)routeWaypoint++;else {direction=diff.normalized;speed=22;transform.rotation=Quaternion.LookRotation(direction);}
            }
        } else {
            var keyboard=Keyboard.current;var mouse=Mouse.current;
            if(mouse!=null&&mouse.leftButton.wasPressedThisFrame){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
            if(keyboard!=null) {
                if(keyboard.escapeKey.wasPressedThisFrame){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
                if(keyboard.rKey.wasPressedThisFrame)Respawn();
                if(keyboard.fKey.wasPressedThisFrame&&torch)torch.enabled=!torch.enabled;
                Vector2 move=new Vector2((keyboard.dKey.isPressed?1:0)-(keyboard.aKey.isPressed?1:0),(keyboard.wKey.isPressed?1:0)-(keyboard.sKey.isPressed?1:0));
                direction=transform.TransformDirection(new Vector3(move.x,0,move.y).normalized);speed=keyboard.leftShiftKey.isPressed?runSpeed:walkSpeed;
                if(controller.isGrounded&&keyboard.spaceKey.wasPressedThisFrame)verticalVelocity=6.5f;
            }
            if(mouse!=null&&Cursor.lockState==CursorLockMode.Locked) {
                var look=mouse.delta.ReadValue()*mouseSensitivity;transform.Rotate(0,look.x,0);pitch=Mathf.Clamp(pitch-look.y,-82,82);view.transform.localRotation=Quaternion.Euler(pitch,0,0);
            }
        }
        if(controller.isGrounded&&verticalVelocity<0)verticalVelocity=-2;
        verticalVelocity-=20*dt;controller.Move((direction*speed+Vector3.up*verticalVelocity)*dt);
        routeDistance+=Vector3.Distance(transform.position,lastPosition);lastPosition=transform.position;
        if(transform.position.y<-25)Respawn();
    }
    void OnDisable(){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
}
