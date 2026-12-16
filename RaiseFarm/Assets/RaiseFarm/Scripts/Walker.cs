using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace RaiseFarm
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class Walker : MonoBehaviour
    {
        public Camera Eye { get; private set; }
        public CharacterController Body { get; private set; }
        public bool Bob {get; private set;} = true;
        int grabbedFrame;
        public bool Active => Cursor.lockState == CursorLockMode.Locked && Time.frameCount>grabbedFrame;
        void OnApplicationFocus(bool hasFocus)
        {
            if(hasFocus) grabbedFrame=Time.frameCount+2;
        }
        public float Pace {get; private set;}
        public float Phase {get; private set;}
        Vector3 velocity;
        float pitch=13, vertical, grace, buffered, dip, stride;
        const float EyeHeight=1.56f;

        public bool Guided {get;set;}
        public void Face(Vector3 direction)
        {
            var rotation=Quaternion.LookRotation(direction);
            pitch=Clamp(Mathf.DeltaAngle(0,rotation.eulerAngles.x),-83,85);
            transform.rotation=Quaternion.Euler(0,rotation.eulerAngles.y,0);
            Look(Vector2.zero);
        }

        void Awake()
        {
            Body=GetComponent<CharacterController>();
            Body.height=1.78f; Body.radius=.32f; Body.center=Vector3.up*.89f;
            Body.slopeLimit=49; Body.stepOffset=.29f; Body.skinWidth=.027f; Body.minMoveDistance=0;
            Eye=GetComponentInChildren<Camera>();
            if(!Eye) Eye=new GameObject("Eyes").AddComponent<Camera>();
            Eye.tag="MainCamera";
            Eye.transform.SetParent(transform,false);
            Eye.transform.localPosition=Vector3.up*EyeHeight;
            if(!Eye.GetComponent<AudioListener>()) Eye.gameObject.AddComponent<AudioListener>();
            Eye.nearClipPlane=.035f; Eye.farClipPlane=160; Eye.fieldOfView=65;
            Eye.backgroundColor=Forms.Ink(0x91cde5); Eye.clearFlags=CameraClearFlags.SolidColor;
            Cursor.lockState=CursorLockMode.Locked;
        }
        void OnDisable() => Cursor.lockState=CursorLockMode.None;
        void Update()
        {
            var kb=Keyboard.current;
            var mouse=Mouse.current;
            if(kb==null||mouse==null) return;
            if(kb.escapeKey.wasPressedThisFrame) Cursor.lockState=CursorLockMode.None;
            if(!Active && mouse.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState=CursorLockMode.Locked; grabbedFrame=Time.frameCount+1; return;
            }
            if(kb.bKey.wasPressedThisFrame) Bob=!Bob;
            Vector2 input=new((kb.dKey.isPressed?1:0)-(kb.aKey.isPressed?1:0),
                              (kb.wKey.isPressed?1:0)-(kb.sKey.isPressed?1:0));
            if(Guided) {velocity=Vector3.zero;return;}
            if(Active) Look(mouse.delta.ReadValue()*.093f);
            Step(Active?input:Vector2.zero,kb.leftShiftKey.isPressed,Active&&kb.spaceKey.wasPressedThisFrame,Min(Time.deltaTime,.05f));
        }
        public void Look(Vector2 delta)
        {
            transform.Rotate(0,delta.x,0);
            pitch=Clamp(pitch-delta.y,-83,85);
            Eye.transform.localRotation=Quaternion.Euler(pitch,0,0);
        }
        public void Step(Vector2 axes,bool run,bool jump,float dt)
        {
            if(dt<=0) return;
            var wish=transform.TransformDirection(Vector3.ClampMagnitude(new(axes.x,0,axes.y),1));
            bool ground=Body.isGrounded;
            velocity=Vector3.MoveTowards(velocity,wish*(run?6.1f:3.65f),dt*(ground?(axes==Vector2.zero?27:21):8));
            grace=ground?.1f:grace-dt;
            buffered=jump?.12f:buffered-dt;
            if(ground && vertical<=0) vertical=-6.4f;
            if(buffered>0 && grace>0) { vertical=6.55f; grace=buffered=0; }
            vertical=Max(vertical-20*dt,-28);
            Vector3 from=transform.position;
            var hits=Body.Move((velocity+Vector3.up*vertical)*dt);
            if((hits&CollisionFlags.Above)!=0) vertical=Min(vertical,0);
            float dy=transform.position.y-from.y;
            if(Body.isGrounded)
            {
                if(!ground && vertical < -5) dip=-.065f;
                if(ground && Abs(dy)>.014f) dip=Clamp(dip-dy,-.24f,.24f);
                vertical=-2;
            }
            float distance=Vector3.ProjectOnPlane(transform.position-from,Vector3.up).magnitude;
            Pace=MoveTowards(Pace,Body.isGrounded?Clamp01(distance/dt/5):0,dt*6);
            Phase+=Body.isGrounded?distance*3.48f:0;
            stride=MoveTowards(stride,Bob?Pace:0,dt*5);
            dip*=Exp(-15*dt);
            Eye.transform.localPosition=new(.018f*Sin(Phase)*stride,EyeHeight+dip+.022f*Sin(Phase*2)*stride,0);
            Eye.fieldOfView=Lerp(Eye.fieldOfView,65+3*Clamp01((Pace-.73f)*4),1-Exp(-6*dt));
        }
    }
}