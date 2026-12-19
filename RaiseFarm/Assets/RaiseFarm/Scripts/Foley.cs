using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm
{
    public enum Sound { Foot, Hoe, Seeds, Stream, Pull, Lift, Toss, Scrape }

    public sealed class Foley : MonoBehaviour
    {
        readonly AudioClip[] bank=new AudioClip[(int)Sound.Scrape+1];
        AudioSource source;
        Walker player;
        int beat;
        void Awake()
        {
            player=GetComponent<Walker>();
            source=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            for(int i=0;i<bank.Length;i++) EnsureClip(i);
        }
        void OnDestroy(){foreach(var clip in bank)if(clip)Destroy(clip);}
        void OnEnable() => AudioSettings.OnAudioConfigurationChanged+=RestoreClips;
        void OnDisable() => AudioSettings.OnAudioConfigurationChanged-=RestoreClips;
        void RestoreClips(bool deviceChanged)
        {
            for(int i=0;i<bank.Length;i++) EnsureClip(i);
        }
        AudioClip EnsureClip(int i)
        {
            // Unity can discard generated PCM on a device reset but leave the clip loaded.
            if(bank[i] && bank[i].samples>0) return bank[i];
            if(bank[i]) Destroy(bank[i]);
            return bank[i]=Synthesize((Sound)i);
        }
        internal static AudioClip Synthesize(Sound sound)
        {
            const int rate=24000;
            float length=sound switch { Sound.Stream=>1.02f, Sound.Pull=>.43f, Sound.Scrape=>.41f, Sound.Hoe=>.31f, _=>.18f };
            var samples=new float[(int)(rate*length)];
            var noise=new System.Random(23+(int)sound);
            float low=0,mid=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate;
                float hiss=(float)noise.NextDouble()*2-1;
                low+=.056f*(hiss-low); mid+=.33f*(hiss-mid);
                float Tone(float hz)=>Sin(PI*2*t*hz);
                float signal=sound switch
                {
                    Sound.Foot=>low*1.33f+mid*.22f+Tone(92-t*209)*.092f,
                    Sound.Hoe=>low*1.62f+.28f*Tone(121-204*t)+mid*.35f,
                    Sound.Scrape=>low*.77f+mid*.39f*(.69f+.26f*Tone(28))
                        +hiss*.052f*Max(0,Tone(67+37*t)),
                    Sound.Seeds=>hiss*.18f*Max(0,Tone(24)),
                    Sound.Stream=>mid*.23f+low*.44f+.06f*Tone(580+Sin(41*t)*29)*Max(0,Tone(11)),
                    Sound.Pull=>.28f*Tone(195+t*1260)*Exp(-14*t)+.13f*Tone(659)+.08f*Tone(988)+low*.7f*Exp(-18*t),
                    Sound.Lift=>low+.12f*Tone(152+370*t),
                    _=>mid*.23f+low
                };
                float envelope=sound==Sound.Stream?Min(1,Min(t*10,(length-t)*6)):Exp(-5*t/length);
                if(sound==Sound.Scrape)envelope=SmoothStep(0,1,t/.063f)*(1-SmoothStep(0,1,t/length));
                samples[i]=Clamp(signal*envelope*Min(1,t*340),-1,1);
            }
            var clip=AudioClip.Create(sound.ToString(),samples.Length,1,rate,false);
            clip.SetData(samples,0); return clip;
        }
        public void Play(Sound sound)
        {
            source.pitch=Random.Range(.94f,1.06f);
            source.PlayOneShot(EnsureClip((int)sound),sound==Sound.Foot?.37f:.63f);
        }
        void LateUpdate()
        {
            int next=FloorToInt(player.Phase/PI);
            if(next!=beat && player.Body.isGrounded && player.Pace>.16f) Play(Sound.Foot);
            beat=next;
        }
    }
}