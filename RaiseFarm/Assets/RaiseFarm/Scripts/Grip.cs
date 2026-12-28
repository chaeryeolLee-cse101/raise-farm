using UnityEngine;
using UnityEngine.InputSystem;

namespace RaiseFarm
{
    [RequireComponent(typeof(Walker))]
    public sealed class Grip : MonoBehaviour
    {
        public Produce Held {get;private set;}
        public Produce Target {get;private set;}
        Walker walker;
        Transform eye;
        bool lifting;
        public int LastUse {get;private set;}=-1;

        Garden garden;
        void Awake()
        {
            walker=GetComponent<Walker>();
            garden=GetComponent<Garden>();
        }
        void Start()
        {
            eye=walker.Eye.transform;
        }
        void Update()
        {
            Target=null;
            var triggers=walker.LimitTravel==null?QueryTriggerInteraction.UseGlobal:QueryTriggerInteraction.Ignore;
            if(!Held && Physics.Raycast(eye.position,eye.forward,out var hit,3,Physics.DefaultRaycastLayers,triggers))
                Target=hit.collider.GetComponent<Produce>();
            if(walker.Guided || !walker.Active || Forest.FarmPilot.Keys==null || Forest.FarmPilot.Pointer==null) return;
            if(Forest.FarmInput.Pressed(Key.E) && (!garden || !garden.Busy))
            {
                if(Held) Release(false);
                else if(Target) Take(Target);
            }
            else if(Held && Forest.FarmInput.Throw) Release(true);
        }
        public void Take(Produce item)
        {
            if(Held || !item) return;
            GetComponent<Foley>().Play(Sound.Lift);
            Held=item; LastUse=Time.frameCount;
            Physics.IgnoreCollision(item.Shape,walker.Body,true);
            item.gameObject.layer=walker.gameObject.layer;
            item.Body.useGravity=false;
            item.Body.WakeUp();
            lifting=true;
        }
        public void Release(bool toss)
        {
            var item=Held;
            if(!item) return;
            LastUse=Time.frameCount;
            if(toss) GetComponent<Foley>().Play(Sound.Toss);
            item.Body.useGravity=true;
            item.gameObject.layer=0;
            item.Body.linearVelocity=toss?(eye.forward+Vector3.up*.16f)*(10f/Mathf.Sqrt(1+item.Body.mass*.33f)):Vector3.zero;
            item.Body.angularVelocity=toss?eye.right*(4f/Mathf.Sqrt(item.Body.mass)):Vector3.zero;
            Held=null;
            StartCoroutine(RestoreContact(item));
        }
        public void PreventOverlap(Produce item)
        {
            Physics.IgnoreCollision(item.Shape,walker.Body,true);
            StartCoroutine(RestoreContact(item));
        }
        System.Collections.IEnumerator RestoreContact(Produce item)
        {
            while(item && item!=Held)
            {
                if(!walker.Body.bounds.Intersects(item.Shape.bounds))
                {
                    Physics.IgnoreCollision(item.Shape,walker.Body,false);
                    yield break;
                }
                yield return new WaitForFixedUpdate();
            }
        }
        void FixedUpdate()
        {
            if(!Held) return;
            var body=Held.Body;
            var origin=eye.position;
            bool wood=walker.TrailGait && (Held.Type==Kind.Log || Held.Type==Kind.Branch);
            var dir=(eye.forward-eye.up*(wood?.317f:.19f)).normalized;
            float reach=wood?(Held.Type==Kind.Log?1.04f:.84f):1.48f;
            if(Physics.SphereCast(origin,Held.Radius,dir,out var hit,reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                reach=Mathf.Max(.05f,hit.distance-.03f);
            var goal=origin+dir*reach;
            Vector3 delta=goal-body.position;
            if(delta.sqrMagnitude<.09f) lifting=false;
            if((!lifting && delta.sqrMagnitude>5f) || reach<.46f || Vector3.Distance(origin,body.position)>3.7f)
            {
                Release(false); return;
            }
            // Keep contact solving in PhysX. Never snap the body through a corner.
            float response=19/(1+body.mass*.075f);
            body.linearVelocity=Vector3.ClampMagnitude(delta*response,10);
            if(wood)
            {
                // Guide the long axis across the body without teleporting timber
                // or overriding contact impulses at walls and tree trunks.
                var current=body.rotation*Vector3.up;
                var across=(eye.right+eye.forward*.095f+eye.up*.043f).normalized;
                if(Vector3.Dot(current,across)<0)across=-across;
                var aim=Vector3.Cross(current,across)*8.4f;
                body.angularVelocity=Vector3.MoveTowards(body.angularVelocity,aim,32*Time.fixedDeltaTime);
            }
            else body.angularVelocity*=.65f;
        }
    }
}