using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    internal enum Chirp {
        Dig, Seed, Cover, Water, Harvest, Chop, Build, Era, Warning, Night,
        Attack, Block, Parry, Hit, Defeat, Dodge, Dawn, Reward
    }

    public sealed partial class FarmWatch
    {
        readonly AudioSource[] voices=new AudioSource[System.Enum.GetValues(typeof(Chirp)).Length];
        readonly AudioClip[] tones=new AudioClip[System.Enum.GetValues(typeof(Chirp)).Length];
        int warnedDay;
        double lastAudioTime=-1,changedAt;
        bool resetTried,deviceChanged;
        void OnEnable()=>AudioSettings.OnAudioConfigurationChanged+=NewOutput;
        void OnDisable()=>AudioSettings.OnAudioConfigurationChanged-=NewOutput;
        void NewOutput(bool changed)=>deviceChanged=true;
        void LoadCombatSounds()
        {
            if(whoosh)Destroy(whoosh);
            if(hit)Destroy(hit);
            if(danger)Destroy(danger);
            if(volley)Destroy(volley);
            whoosh=Noise("Spear",.31f,102,.53f,-.24f);
            hit=Noise("Impact",.19f,176,.41f,-.67f);
            danger=Noise("Distant horn",1.6f,101,.026f,.07f);
            volley=Noise("Crack",.29f,82,.7f,-.64f);
        }
        void Update()
        {
            if(!Theme || !speaker)return;
            double tick=AudioSettings.dspTime,now=Time.realtimeSinceStartupAsDouble;
            if(tick!=lastAudioTime || AudioListener.pause || (!Application.isFocused && !FarmPilot.Active)){
                changedAt=now;lastAudioTime=tick;
            }else if(!resetTried && now-changedAt>.75){
                // A machine with no output endpoint can leave the mixer clock frozen.
                // Retry once, retaining the current buffer, sample rate and layout.
                resetTried=true;
                deviceChanged=AudioSettings.Reset(AudioSettings.GetConfiguration());
            }
            if(!deviceChanged && Theme.clip && Theme.clip.samples>0 && hit && hit.samples>0)return;
            deviceChanged=false;
            LoadCombatSounds();
            motif=-1;PlayMotif();
            for(int i=0;i<voices.Length;i++){
                if(!voices[i] || (voices[i].clip && voices[i].clip.samples>0))continue;
                if(tones[i])Destroy(tones[i]);
                voices[i].clip=tones[i]=CreateTone((Chirp)i);
            }
        }

        internal AudioSource Voice(Chirp key)=>voices[(int)key];
        void FieldSound(TaskId action)
        {
            switch(action){
                case TaskId.Dig:Emit(Chirp.Dig);break;
                case TaskId.Sow:Emit(Chirp.Seed);break;
                case TaskId.Cover:Emit(Chirp.Cover);break;
                case TaskId.Water:Emit(Chirp.Water);break;
                case TaskId.Reap:Emit(Chirp.Harvest);break;
            }
        }
        void WarnAtDusk()
        {
            if(!Warning || warnedDay==State.Day)return;
            warnedDay=State.Day;
            Emit(Chirp.Warning);
        }
        internal void Emit(Chirp key,AudioClip existing=null)
        {
            int index=(int)key;
            var a=voices[index];
            if(!a){
                a=voices[index]=gameObject.AddComponent<AudioSource>();
                a.playOnAwake=false;
                a.spatialBlend=0;
            }
            if(!existing || existing.samples==0){
                existing=tones[index];
                if(!existing || existing.samples==0){
                    if(existing)Destroy(existing);
                    existing=tones[index]=CreateTone(key);
                }
            }
            a.clip=existing;a.volume=Options.fx;
            a.pitch=key==Chirp.Chop?.96f+.033f*(J.axe.State.Cuts%3):1;
            a.Play();
        }
        static AudioClip CreateTone(Chirp key)
        {
            switch(key){
                case Chirp.Dig:return Foley.Synthesize(Sound.Hoe);
                case Chirp.Seed:return Foley.Synthesize(Sound.Seeds);
                case Chirp.Cover:return Foley.Synthesize(Sound.Scrape);
                case Chirp.Water:return Foley.Synthesize(Sound.Stream);
                case Chirp.Harvest:return Foley.Synthesize(Sound.Pull);
                case Chirp.Chop:return Noise("Axe bite",.43f,165,.51f,-.36f);
                case Chirp.Build:return Noise("Joinery",.4f,116,.34f,-.27f);
                case Chirp.Night:return Noise("Nightfall",1.23f,95,.041f,-.14f);
                case Chirp.Attack:return Noise("Swipe",.24f,82,.62f,-.38f);
                case Chirp.Block:return Noise("Shield",.34f,246,.47f,-.12f);
                case Chirp.Hit:return Noise("Thud",.26f,105,.52f,-.56f);
                case Chirp.Defeat:return Noise("Collapse",.61f,84,.39f,-.66f);
                case Chirp.Dodge:return Noise("Dash",.31f,101,.51f,-.21f);
            }
            float[] notes=key switch {
                Chirp.Dawn=>new float[]{392,493.9f,587.3f,784},
                Chirp.Warning=>new float[]{246.9f,185,123.47f},
                Chirp.Era=>new float[]{261.6f,392,523.3f,659.3f,784},
                Chirp.Parry=>new float[]{831,1245},
                _=>new float[]{659,784,988}
            };
            const int rate=24000;
            int skip=key==Chirp.Parry?920:key==Chirp.Warning?5900:3160;
            var data=new float[skip*notes.Length+11300];
            for(int n=0;n<notes.Length;n++)
                for(int k=0;k<11300;k++){
                    float time=k/(float)rate;
                    float env=Min(1,k/165f)*Exp(-time*9)*Min(1,(11300-k)/230f);
                    float phase=time*notes[n]*2*PI;
                    data[k+n*skip]+=env*(.31f*Sin(phase)+.078f*Sin(phase*2.014f)+.084f*Sin(phase*.5f));
                }
            var clip=AudioClip.Create(key.ToString(),data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }
        void DisposeCues()
        {
            foreach(var clip in tones)if(clip)Destroy(clip);
        }
    }
}
