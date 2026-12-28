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
        public float Sensitivity {get;set;} = 1;
        public bool Bob {get; set;} = true;
        int grabbedFrame;
        public bool Active => Forest.FarmPilot.Active || Cursor.lockState == CursorLockMode.Locked && Time.frameCount>grabbedFrame;
        void OnApplicationFocus(bool hasFocus)
        {
            if(hasFocus) grabbedFrame=Time.frameCount+2;
        }
        public float Pace {get; private set;}
        public float Phase {get; private set;}
        // Opt in from the forest. Other scenes keep their authored movement.
        public bool TrailGait {get;set;}
        public Vector3 Sway {get;private set;}
        public Quaternion Wrist {get;private set;}=Quaternion.identity;
        Vector2 lookLag;
        float push,settle,brake,sideLoad,airLoad;
        Vector3 previousStep;
        public float Running {get;private set;}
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
            var kb=Forest.FarmPilot.Keys;
            var mouse=Forest.FarmPilot.Pointer;
            if(kb==null||mouse==null) return;
            if(Time.timeScale==0 && Guided)return;
            if(kb.escapeKey.wasPressedThisFrame) Cursor.lockState=CursorLockMode.None;
            if(!Active && mouse.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState=CursorLockMode.Locked; grabbedFrame=Time.frameCount+1; return;
            }
            if(Forest.FarmInput.Pressed(Key.B)) Bob=!Bob;
            Vector2 input=new((Forest.FarmInput.Held(Key.D)?1:0)-(Forest.FarmInput.Held(Key.A)?1:0),
                              (Forest.FarmInput.Held(Key.W)?1:0)-(Forest.FarmInput.Held(Key.S)?1:0));
            input=Vector2.ClampMagnitude(input+Forest.FarmInput.Walk,1);
            if(Guided) {velocity=Vector3.zero;lookLag=Vector2.zero;return;}
            if(Active) Look((mouse.delta.ReadValue()*.093f+Forest.FarmInput.Look)*Sensitivity);
            Step(Active?input:Vector2.zero,Forest.FarmInput.Held(Key.LeftShift),Active&&Forest.FarmInput.Pressed(Key.Space),Min(Time.deltaTime,.05f));
        }
        public void Look(Vector2 delta)
        {
            if(TrailGait)lookLag=Vector2.ClampMagnitude(lookLag+delta,14);
            transform.Rotate(0,delta.x,0);
            pitch=Clamp(pitch-delta.y,-83,85);
            Eye.transform.localRotation=Quaternion.Euler(pitch,0,0);
        }
        internal System.Func<Vector3,Vector3> LimitTravel;
        internal CollisionFlags Move(Vector3 step)=>Body.Move(LimitTravel==null?step:LimitTravel(step));
        public void Step(Vector2 axes,bool run,bool jump,float dt)
        {
            if(dt<=0) return;
            var wish=transform.TransformDirection(Vector3.ClampMagnitude(new(axes.x,0,axes.y),1));
            bool ground=Body.isGrounded;
            float accel=axes==Vector2.zero?27:21;
            float before=velocity.magnitude;
            if(TrailGait && ground)
            {
                // Ease into full stride and brake firmly before the final short glide.
                accel=axes==Vector2.zero?Lerp(17,37,before/5.6f):Lerp(23,15,before/6.1f);
                if(Vector3.Dot(velocity,wish)<0)accel=33;
            }
            velocity=Vector3.MoveTowards(velocity,wish*(run?6.1f:3.65f),dt*(ground?accel:8));
            grace=ground?.1f:grace-dt;
            buffered=jump?.12f:buffered-dt;
            if(ground && vertical<=0) vertical=-6.4f;
            if(buffered>0 && grace>0) { vertical=6.55f; grace=buffered=0; }
            vertical=Max(vertical-20*dt,-28);
            Vector3 from=transform.position;
            var hits=Move((velocity+Vector3.up*vertical)*dt);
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
            if(TrailGait)
            {
                float speed=distance/dt;
                var actual=Vector3.ProjectOnPlane(transform.position-from,Vector3.up)/dt;
                // Measured foot travel prevents a stride while pushing against a trunk.
                var local=transform.InverseTransformDirection(actual);
                var changeLocal=transform.InverseTransformDirection(actual-previousStep)/dt;
                previousStep=actual;
                float change=changeLocal.z;
                sideLoad=Lerp(sideLoad,Clamp(changeLocal.x/23,-1,1),1-Exp(-13*dt));
                airLoad=Lerp(airLoad,Body.isGrounded?0:Clamp(vertical/6.55f,-1,1),1-Exp(-10*dt));
                Running=Lerp(Running,SmoothStep(0,1,InverseLerp(3.8f,6,speed)),1-Exp(-8*dt));
                push=Lerp(push,Clamp(change/27,-1,1),1-Exp(-15*dt));
                if(!ground && Body.isGrounded)settle=1;
                brake=Lerp(brake,push,1-Exp(-9*dt));
                settle*=Exp(-12*dt);
                Phase+=Body.isGrounded?distance*Lerp(2.04f,1.68f,speed/6.1f):0;
                stride=Lerp(stride,Bob?Pace:0,1-Exp(-dt*13));
                dip*=Exp(-13*dt);
                float beat=Sin(Phase),step=Sin(2*Phase-.42f);
                float breath=Sin(Time.time*1.79f)*(1-stride);
                lookLag*=Exp(-14*dt);
                float lean=Clamp(local.x/6.1f,-1,1);
                // The forearm follows the shoulder a little late. One arm cycle per two steps.
                float pump=Sin(Phase-.67f)*stride;
                float rise=(step+.21f*Sin(4*Phase+.52f))*stride;
                Sway=new Vector3(.016f*beat*stride-.014f*lean-.018f*sideLoad-.00155f*lookLag.x,
                    .011f*rise+.0023f*breath-.009f*push-.037f*settle-.0014f*lookLag.y-.029f*airLoad,
                    .030f*pump-.021f*brake-.012f*push);
                Wrist=Quaternion.Euler(4*push+3*rise+.81f*breath+.31f*lookLag.y+4*airLoad,
                    3.7f*pump-.41f*lookLag.x-3*sideLoad,-6*lean+3.1f*Cos(Phase)*stride-.68f*breath-4*brake);
                Eye.transform.localPosition=new(.011f*beat*stride,EyeHeight+dip+.011f*rise+
                    (Bob?.0014f*breath:0),.004f*rise);
                Eye.fieldOfView=Lerp(Eye.fieldOfView,65+3*Running,1-Exp(-9*dt));
                return;
            }
            Phase+=Body.isGrounded?distance*3.48f:0;
            stride=MoveTowards(stride,Bob?Pace:0,dt*5);
            dip*=Exp(-15*dt);
            Eye.transform.localPosition=new(.018f*Sin(Phase)*stride,EyeHeight+dip+.022f*Sin(Phase*2)*stride,0);
            Eye.fieldOfView=Lerp(Eye.fieldOfView,65+3*Clamp01((Pace-.73f)*4),1-Exp(-6*dt));
        }
    }
}