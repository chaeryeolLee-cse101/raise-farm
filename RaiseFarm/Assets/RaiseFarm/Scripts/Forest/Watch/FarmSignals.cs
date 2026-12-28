using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    internal enum FarmCue { Approach, Chief, StoreBell, Record, Bronze, Dibble, Hoe }

    // Independent sources let a danger bell finish while the next group is announced.
    // All transients are synthesized locally and cached, like the existing farm sounds.
    public sealed partial class FarmWatch
    {
        readonly AudioSource[] signals=new AudioSource[System.Enum.GetValues(typeof(FarmCue)).Length];
        internal AudioSource SignalSource(FarmCue cue)=>signals[(int)cue];
        void InitSignals()
        {
            if(!State.Round)return;
            for(int i=0;i<signals.Length;i++){
                var a=signals[i];
                if(!a){
                    a=signals[i]=gameObject.AddComponent<AudioSource>();
                    a.playOnAwake=false;a.loop=false;a.spatialBlend=0;
                }
                if(!a.clip || a.clip.samples<=0){
                    if(a.clip)Destroy(a.clip);
                    a.clip=MakeSignal((FarmCue)i);
                }
            }
        }
        void PlaySignal(FarmCue cue,float pan=0,float after=0)
        {
            var source=SignalSource(cue);
            if(!source || !source.clip || source.clip.samples==0){InitSignals();source=SignalSource(cue);}
            if(!source)return;
            source.panStereo=Clamp(pan,-.85f,.85f);
            source.volume=Options.fx;
            if(after>0)source.PlayDelayed(after);else source.Play();
        }
        void SignalLane(NightPlan night,int band)
        {
            var vec=Vector3.zero;int seen=0;
            foreach(var m in night.roster){
                if(m.group!=band || (seen & 1<<m.side)!=0)continue;
                seen|=1<<m.side;vec+=Directions[m.side];
            }
            PlaySignal(FarmCue.Approach,.77f*Vector3.Dot(vec.normalized,transform.right));
        }
        void CelebrateDawn()
        {
            Emit(Chirp.Dawn);
            if(NewRecord)PlaySignal(FarmCue.Record,0,.57f);
        }
        void ReleaseSignals(){
            foreach(var source in signals)if(source && source.clip)Destroy(source.clip);
        }

        static AudioClip MakeSignal(FarmCue cue)
        {
            const int rate=32000;
            int n=(int)(rate*(cue switch {
                FarmCue.StoreBell=>1.63f,FarmCue.Record=>.97f,FarmCue.Chief=>1.16f,
                FarmCue.Bronze=>.48f,FarmCue.Hoe=>.33f,FarmCue.Dibble=>.17f,_=>.54f}));
            var clip=AudioClip.Create(cue.ToString(),n,1,rate,false);
            var samples=new float[n];
            var rand=new System.Random(70255+(int)cue);
            // Damped resonances and filtered noise describe the striking surface.
            void Tap(float at,float hz,float decay,float amp,float rough,float metal,float slide=0){
                int start=RoundToInt(rate*at);
                float phase=0,low=0,prev=0;
                for(int i=start;i<n;i++){
                    float t=(i-start)/(float)rate,grain=(float)rand.NextDouble()*2-1;
                    low+=.17f*(grain-low);
                    float rasp=low-.75f*prev;prev=low;
                    float env=Min(1,t*(decay>7?930:41))*Exp(-t*decay)*Min(1,(n-i)/200f);
                    phase+=2*PI*hz/rate*(1+slide*t+.064f*Exp(-48*t));
                    float mode=Sin(phase)+.39f*Sin(phase*(2+metal*.67f))+.26f*Sin(phase*(3+metal*1.18f));
                    samples[i]+=amp*env*(.65f*mode+rough*(2*low+rasp*6)*Exp(-19*t));
                }
            }
            switch(cue){
                case FarmCue.Approach:
                    Tap(0,211,14,.43f,.72f,.21f,-.5f);
                    Tap(.142f,183,10,.39f,.61f,.24f,-.54f);break;
                case FarmCue.Chief:
                    Tap(0,79,2.1f,.44f,.21f,.01f,-.16f);
                    Tap(.19f,118,2.4f,.24f,.16f,.03f,-.12f);break;
                case FarmCue.StoreBell:
                    for(int hit=0;hit<3;hit++){
                        Tap(hit*.37f,596,3.72f,.32f,.07f,.91f);
                        Tap(hit*.37f,294,4.95f,.24f,.08f,.8f);
                    }
                    break;
                case FarmCue.Record:
                    Tap(0,831,5,.245f,.03f,.82f);Tap(.166f,1320,4.7f,.22f,.04f,.65f);break;
                case FarmCue.Bronze:
                    Tap(.003f,744,11,.35f,.3f,.93f,-.08f);
                    Tap(.007f,1493,17,.235f,.45f,.81f);
                    Tap(.014f,147,18,.3f,.47f,.41f,-.6f);break;
                case FarmCue.Dibble:
                    Tap(.001f,132,26,.3f,1.38f,.13f,-.74f);break;
                case FarmCue.Hoe:
                    Tap(.002f,126,15,.42f,1.3f,.15f,-.92f);
                    Tap(.008f,563,22,.22f,.51f,.64f);break;
            }
            for(int i=0;i<n;i++)samples[i]=Clamp(samples[i],-.76f,.76f);
            clip.SetData(samples,0);return clip;
        }
    }
}
