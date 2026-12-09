using UnityEngine;
using UnityEngine.InputSystem;
namespace AadthiMarai.GuardianAI
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class GuardianLabWalker : MonoBehaviour
    {
        public Camera view;
        float pitch;
        void Update()
        {
            if(GuardianConversationUI.HasActiveConversation)return;
            var keys=Keyboard.current;if(keys==null)return;
            Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
            var mouse=Mouse.current;if(mouse!=null){var d=mouse.delta.ReadValue();transform.Rotate(0,d.x*.13f,0);pitch=Mathf.Clamp(pitch-d.y*.13f,-65,65);view.transform.localRotation=Quaternion.Euler(pitch,0,0);}
            float x=(keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0),z=(keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0);
            GetComponent<CharacterController>().Move((transform.right*x+transform.forward*z).normalized*(3f*Time.unscaledDeltaTime)+Vector3.down*.03f);
        }
        void OnDisable(){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    }
}
