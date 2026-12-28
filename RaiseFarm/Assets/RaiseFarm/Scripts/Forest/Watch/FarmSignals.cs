using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    internal enum FarmCue { Approach, Chief, StoreBell, Record, Bronze, Dibble, Hoe, Slice }

    // Independent sources let a danger bell finish while the next group is announced.
    // All transients are synthesized locally and cached, like the existing farm sounds.
    public sealed partial class FarmWatch
    {
        readonly AudioClip[] pokes=new AudioClip[3];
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
                if(i==(int)FarmCue.Dibble){
                    for(int b=0;b<pokes.Length;b++)
                        if(!pokes[b] || pokes[b].samples==0)pokes[b]=MakeSignal(FarmCue.Dibble,b);
                    if(!a.clip)a.clip=pokes[0];
                }else if(!a.clip || a.clip.samples<=0){
                    if(a.clip)Destroy(a.clip);
                    a.clip=MakeSignal((FarmCue)i);
                }
            }
        }
        void PlaySignal(FarmCue cue,float pan=0,float after=0,int hole=0)
        {
            var source=SignalSource(cue);
            if(!source || !source.clip || source.clip.samples==0){InitSignals();source=SignalSource(cue);}
            if(!source)return;
            if(cue==FarmCue.Dibble)source.clip=pokes[hole];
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
            for(int i=0;i<signals.Length;i++)
                if(i!=(int)FarmCue.Dibble && signals[i] && signals[i].clip)Destroy(signals[i].clip);
            foreach(var clip in pokes)if(clip)Destroy(clip);
        }

        static AudioClip MakeSignal(FarmCue cue,int hole=0)
        {
            const int rate=32000;
            int n=(int)(rate*(cue switch {
                FarmCue.StoreBell=>1.63f,FarmCue.Record=>.97f,FarmCue.Chief=>1.16f,
                FarmCue.Bronze=>.48f,FarmCue.Hoe=>.49f,FarmCue.Dibble=>.256f,FarmCue.Slice=>.26f,_=>.54f}));
            var clip=AudioClip.Create(cue.ToString(),n,1,rate,false);
            var samples=new float[n];
            var rand=new System.Random(70255+(int)cue+hole*911);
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
            // Scatter grains over a short stroke. Each is a small filtered
            // impact with its own arrival time, colour and decay.
            void Grains(float at,float span,int count,float gain,float softness){
                for(int clod=0;clod<count;clod++){
                    float f=(float)rand.NextDouble();
                    float decay=Lerp(52,208,(float)rand.NextDouble());
                    int start=RoundToInt((at+span*f)*rate);
                    float weight=gain*Lerp(.35f,1,(float)rand.NextDouble())*(.46f+.54f*Sin(f*PI));
                    float pole=Lerp(.14f,.6f,(float)rand.NextDouble())*softness;
                    float grain=0,pulp=0;
                    for(int i=start;i<Min(n,start+1800);i++){
                        float t=(i-start)/(float)rate;
                        grain+=pole*((float)rand.NextDouble()*2-1-grain);
                        pulp+=.054f*(grain-pulp);
                        samples[i]+=(grain-.68f*pulp)*weight*Min(1,t*1600)*Exp(-decay*t);
                    }
                }
            }
            switch(cue){
                case FarmCue.Approach:
                    // A short wooden knock and a deeper answer. The first
                    // resonance dies away before the second transient starts.
                    Tap(0,228,25,.42f,.26f,.22f,-.57f);
                    Tap(.002f,683,48,.123f,.19f,.31f,-.18f);
                    Tap(.142f,174,15,.355f,.24f,.26f,-.43f);
                    Tap(.145f,535,36,.13f,.14f,.39f,-.18f);
                    break;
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
                    // The shaft and a short metallic attack arrive together.
                    // The sleeve drags along the blade as the hands pull back.
                    Tap(.001f,135,21,.343f,.30f,.08f,-1.24f);
                    Tap(.002f,817,21,.226f,.25f,.76f,-.38f);
                    Tap(.005f,1538,32,.10f,.30f,.87f);
                    Tap(.011f,223,15,.13f,.35f,.14f,-.87f);
                    Grains(.101f,.199f,172,.171f,.65f);
                    break;
                case FarmCue.Slice:
                    Grains(.002f,.093f,116,.21f,.42f);
                    Grains(.069f,.148f,74,.146f,.77f);
                    break;
                case FarmCue.Dibble:
                    float timber=hole==0?149:hole==1?127:164;
                    Tap(.001f,timber,33,.26f,.42f,.08f,-1.45f);
                    Tap(.004f,timber*2.31f,47,.135f,.57f,.16f,-2.1f);
                    Grains(.001f,.029f,22,.12f,.71f);
                    Grains(.043f,.11f,28,.092f,.95f);
                    Grains(.129f,.083f,8,.061f,1);
                    break;
                case FarmCue.Hoe:
                    Tap(.001f,102,19,.314f,.36f,.12f,-1.18f);
                    Tap(.004f,657,23,.18f,.19f,.78f,-.24f);
                    Tap(.007f,1132,29,.093f,.14f,.68f,-.078f);
                    Grains(.002f,.034f,23,.131f,.67f);
                    // The bronze edge keeps dragging after the initial bite.
                    Grains(.063f,.28f,187,.123f,1.23f);
                    Grains(.185f,.188f,51,.09f,.74f);
                    Grains(.319f,.121f,22,.075f,1);
                    break;
            }
            if(cue is FarmCue.Hoe or FarmCue.Dibble or FarmCue.Approach or FarmCue.Bronze or FarmCue.Slice){
                // Remove DC and scale the entire recording, preserving transients.
                float bias=0,peak=.001f;
                for(int i=0;i<n;i++){
                    bias+=.0075f*(samples[i]-bias);
                    samples[i]=(samples[i]-bias)*Min(1,(n-i)/320f);
                    peak=Max(peak,Abs(samples[i]));
                }
                float target=cue switch {
                    FarmCue.Slice=>.424f,FarmCue.Bronze=>.706f,FarmCue.Approach=>.684f,FarmCue.Hoe=>.717f,
                    _=>hole==1?.538f:hole==2?.65f:.604f};
                float scale=target/peak;
                for(int i=0;i<n;i++)samples[i]*=scale;
            }else for(int i=0;i<n;i++)samples[i]=Clamp(samples[i],-.76f,.76f);
            clip.SetData(samples,0);return clip;
        }
    }
}
