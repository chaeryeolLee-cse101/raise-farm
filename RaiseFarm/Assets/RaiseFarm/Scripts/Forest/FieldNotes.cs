using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RaiseFarm.Forest
{
    public sealed partial class Journey
    {
        public RecipeCatalog catalog;
        public MaterialSite[] sites;
        public DiscoveryBook Book { get; private set; }
        public bool BookOpen { get; private set; }
        public int Page { get; private set; }
        public bool LookingForParts=>Task==TaskId.Collect || Task==TaskId.Branch;
        public bool RevealDirection=>!LookingForParts || axe.HintUntil>Time.time;
        public MaterialSite Focus { get; private set; }
        public RecipeKey Wanted=>Task==TaskId.Branch?RecipeKey.Dibble:Unlocked==0?RecipeKey.Axe:RecipeKey.Hoe;
        public string Objective=>LookingForParts && !Book.Knows(Wanted)?"주변에서 쓸 만한 재료 찾기":Goal.title;
        public string Recipe=> (Task==TaskId.Collect || Task==TaskId.Craft) && Book.Knows(Wanted)
            ? Materials(Book.Entry(Wanted)):"";
        readonly List<RecipeKey> learned=new();
        readonly Queue<(string caption,string line)> updates=new();
        public float NoticeUntil {get;private set;}
        public string NoticeCaption {get;private set;}
        public string NoticeLine {get;private set;}
        float savedTimeScale;
        bool savedGuided;
        AudioClip bell;
        AudioSource chimeSource;

        public string Materials(RecipeEntry item)
        {
            string Count(Supply kind)=>catalog.NameOf(kind)+" "+Book.Quantity(kind)+"/1";
            string line=Count(Book.Primary(item));
            foreach(var part in item.extras)line+="    "+Count(part);
            return line;
        }

        void BeginDiscovery()
        {
            Book=new DiscoveryBook(catalog.entries);
            chimeSource=gameObject.AddComponent<AudioSource>();
            chimeSource.playOnAwake=false;
        }
        void Ring()
        {
            if(!bell || bell.samples==0)
            {
                if(bell)Destroy(bell);
                const int rate=24000;
                float[] samples=new float[rate*3/5];
                for(int i=0;i<samples.Length;i++)
                {
                    float t=i/(float)rate;
                    float Note(float x,float hz)=>x<0?0:Mathf.Sin(2*Mathf.PI*hz*x)*
                        Mathf.Min(1,180*x)*Mathf.Exp(-9*x);
                    samples[i]=.19f*Note(t,659.25f)+.14f*Note(t-.106f,987.77f);
                }
                bell=AudioClip.Create("Field notes",samples.Length,1,rate,false);
                bell.SetData(samples,0);
            }
            chimeSource.PlayOneShot(bell);
        }
        void Publish(string origin)
        {
            if(learned.Count==0)return;
            string list="";
            foreach(var key in learned)
                list+=(list.Length==0?"":" · ")+Book.Entry(key).title;
            Page=System.Array.IndexOf(catalog.entries,Book.Entry(learned[0]));
            updates.Enqueue((origin,list));
            NoticeUntil=Mathf.Min(NoticeUntil,Time.time+.32f);
            NextNotice();
        }
        void NextNotice()
        {
            if(Time.time<NoticeUntil || updates.Count==0)return;
            (NoticeCaption,NoticeLine)=updates.Dequeue();
            NoticeUntil=Time.time+3.5f;
            Ring();
        }
        void CheckSupplies()
        {
            if(!LookingForParts)return;
            Done=Book.Collected(Wanted);
            if(Done>=Goal.amount)Advance(0);
        }
        MaterialSite reaching;
        float reachTime;
        public bool Reaching=>reaching!=null;

        void ReachFor(MaterialSite site)
        {
            reaching=site;
            reachTime=0;
            work=Progress=0;
        }
        void AnimateReach(float dt)
        {
            reachTime+=dt;
            var point=Player.Eye.transform.InverseTransformPoint(reaching.Center);
            if(reachTime>.42f || point.z<.2f || point.magnitude>2.95f ||
                point.normalized.z<.84f || axe.Grip.Held)
            {
                reaching=null;
                return;
            }
            float u=Mathf.SmoothStep(0,1,1-Mathf.Abs(1-reachTime/.21f));
            var turn=Quaternion.Slerp(Quaternion.Euler(15,-25,32),Quaternion.Euler(-18,-30,9),u);
            var at=point*(.56f/point.z)-turn*new Vector3(0,.026f,.126f);
            hand.gameObject.SetActive(true);
            secondHand.gameObject.SetActive(false);
            water.gameObject.SetActive(false);
            hand.SetLocalPositionAndRotation(Vector3.Lerp(new Vector3(.13f,-.14f,.28f),at,u),turn);
            if(reachTime>=.21f && reaching.prop.gameObject.activeSelf)Receive(reaching);
        }
        void Receive(MaterialSite site)
        {
            bool first=Book.Gather(site.kind,learned);
            string part=catalog.NameOf(site.kind);
            site.prop.gameObject.SetActive(false);
            Focus=null;
            Last=Time.time;
            sound.Play(Sound.Lift);
            if(learned.Count>0)Publish("새 재료  ·  "+part);
            else Say((first?"새 재료  ":"")+part+"  +1",1.75f);
            CheckSupplies();
            Locate();
        }
        void Settle()
        {
            Book.EnterEra(1,learned);
            Publish("새 시대  ·  "+catalog.eraNames[Book.Era]);
        }
        MaterialSite MissingPart()
        {
            var eye=Player.Eye.transform;
            float best=float.MaxValue;
            MaterialSite result=null;
            foreach(var site in sites)
            {
                if(!site.prop || !site.prop.gameObject.activeInHierarchy || !Book.Needs(Wanted,site.kind))continue;
                float d=(site.Center-eye.position).sqrMagnitude;
                if(d>=best)continue;
                best=d;
                result=site;
            }
            return result;
        }
        MaterialSite LookForSite()
        {
            if(Ending || Player.Guided || axe.Busy || axe.Grip.Held || axe.Grip.Target || BookOpen)return null;
            var eye=Player.Eye.transform;
            float best=.974f;
            MaterialSite result=null;
            foreach(var site in sites)
            {
                if(!site.prop || !site.prop.gameObject.activeInHierarchy)continue;
                var d=site.Center-eye.position;
                if(d.sqrMagnitude>7.2f)continue;
                float dot=Vector3.Dot(eye.forward,d.normalized);
                if(dot<=best)continue;
                if(Physics.Raycast(eye.position,d.normalized,d.magnitude-.13f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                result=site;
                best=dot;
            }
            return result;
        }
        void ToggleBook()
        {
            if(BookOpen)
            {
                Time.timeScale=savedTimeScale;
                Player.Guided=savedGuided;
                BookOpen=false;
                return;
            }
            if(Reaching || axe.Busy || axe.Grip.Held || (Task!=TaskId.Complete && Player.Guided))return;
            savedTimeScale=Time.timeScale;
            savedGuided=Player.Guided;
            BookOpen=Player.Guided=true;
            Time.timeScale=0;
        }
        bool Browse(Keyboard kb,Mouse mouse)
        {
            if(kb==null || mouse==null)return BookOpen;
            if(BookOpen && kb.escapeKey.wasPressedThisFrame)
            {
                ToggleBook();
                Cursor.lockState=CursorLockMode.Locked;
                return true;
            }
            if(kb.tabKey.wasPressedThisFrame && (BookOpen || Player.Active))
            {
                ToggleBook();
                return true;
            }
            if(!BookOpen)return false;
            int delta=0;
            float wheel=mouse.scroll.ReadValue().y;
            if(kb.leftArrowKey.wasPressedThisFrame || wheel>0)delta=-1;
            if(kb.rightArrowKey.wasPressedThisFrame || wheel<0)delta=1;
            if(kb.upArrowKey.wasPressedThisFrame)delta=-3;
            if(kb.downArrowKey.wasPressedThisFrame)delta=3;
            if(delta!=0)Page=(Page+delta+Book.AvailableCount)%Book.AvailableCount;
            return true;
        }
        void OnDisable()
        {
            if(BookOpen)ToggleBook();
        }
    }
}