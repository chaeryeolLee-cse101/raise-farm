using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        public MeshFilter depotSkin {get;private set;}
        public MeshFilter[] plotFrames {get;private set;}
        public AudioSource Theme {get;private set;}
        public Color InkColor=>accents[State.AgeIndex];
        public bool Presenting {get;private set;}
        public bool Summary=>Presenting && slide>=4;
        public float Slide=>Clamp01(slide*.25f);
        public string Unlocks=>data.Five?State.Craft.Summary(data.crops[State.AgeIndex].name,State.Age):data.crops[State.AgeIndex].name+" 씨앗     ·     "+State.Age.implement+"     ·     "+State.Age.weapon+
            "\n\n다음 습격     "+State.Age.threat;
        static readonly Color[] accents={new(.96f,.79f,.48f),new(.62f,.9f,.78f),new(.76f,.84f,.98f),
            new(1,.73f,.52f),new(.95f,.65f,.32f),new(.57f,.86f,1),new(.52f,1,.9f)};
        static readonly Vector4[] midday={
            new(1.16f,.93f,.71f,1.06f),new(.82f,1.04f,1.12f,.93f),new(1.25f,.98f,.73f,1.15f),
            new(.96f,1.18f,1.04f,.95f),new(1.32f,.85f,.62f,1.05f),new(.9f,1.14f,1.3f,1.12f),new(.64f,1.13f,1.11f,.89f)};
        // Simulate cool open sky, a deeper canopy, or lime plaster
        // throwing warm daylight back into the shade under the eaves.
        static readonly Vector4[] skyLight={
            new(.17f,.205f,.24f,.91f),new(1.29f,1.58f,1.67f,1.19f),new(.145f,.2f,.258f,.75f),
            new(1.78f,1.5f,1.12f,1.15f),new(.24f,.185f,.146f,.79f),new(1.48f,1.69f,1.84f,1.07f),
            new(.116f,.261f,.343f,.81f)};
        static readonly float[] azimuth={-34,48,-69,72,-43,53,-76};
        static readonly float[] sunHeight={47,63,39,58,36,67,47};
        static readonly int EpochSun=Shader.PropertyToID("_EpochSun");
        float slide,backScale;
        int motif=-1;
        partial void RefreshSurroundings();
        void DressFarm()
        {
            int age=State.AgeIndex;
            if(!depotSkin){
                depotSkin=changes[0].GetComponent<MeshFilter>();
                plotFrames=new MeshFilter[9];
                var mat=depotSkin.GetComponent<MeshRenderer>().sharedMaterial;
                for(int i=0;i<9;i++){
                    var tile=new GameObject("Plot margin "+(i+1),typeof(MeshFilter),typeof(MeshRenderer));
                    tile.transform.SetParent(J.beds[i].transform,false);
                    tile.transform.rotation=Quaternion.identity;
                    tile.GetComponent<MeshRenderer>().sharedMaterial=mat;
                    plotFrames[i]=tile.GetComponent<MeshFilter>();
                }
            }
            var field=Resources.Load<Mesh>("Epoch/Furrow"+(data.Five?Min(age,3):age));
            foreach(var frame in plotFrames)frame.sharedMesh=field;
            depotSkin.sharedMesh=data.Five?State.Age.homeUpgrade:Resources.Load<Mesh>("Epoch/Granary"+age);
            for(int i=1;i<changes.Length;i++)changes[i].GetComponent<MeshRenderer>().enabled=false;
            sunAngle=Quaternion.Euler(sunHeight[age],azimuth[age],0);
            sun.transform.rotation=sunAngle;
            Shader.SetGlobalVector(EpochSun,midday[age]);
            Shader.SetGlobalVector("_FarmSky",skyLight[age]);
            PlayMotif();
            RefreshSurroundings();
        }
        void PlayMotif()
        {
            int id=State.AgeIndex*2+(State.Dark?1:0);
            if(motif==id && Theme && Theme.clip && Theme.clip.samples>0 && Theme.clip.loadState==AudioDataLoadState.Loaded)return;
            if(!Theme){
                Theme=gameObject.AddComponent<AudioSource>();Theme.loop=true;Theme.playOnAwake=false;
                Theme.spatialBlend=0;
            }
            motif=id;
            if(Theme.clip){Theme.Stop();Destroy(Theme.clip);}
            int age=id/2;
            const int rate=16000;
            bool night=State.Dark;
            int[] degrees={0,7,12,4,9,7,4,2};
            int[] roots={0,2,-3,5,-5,4,7};
            float hz=110*Pow(2,roots[age]/12f)*(night?.75f:1);
            int beat=night?8000:12000;
            var samples=new float[beat*16];
            for(int note=0;note<16;note++){
                float f=hz*Pow(2,degrees[(note+age)%8]/12f)*(note%4==0?1:2);
                for(int k=0;k<beat*2;k++){
                    float t=k/(float)rate;
                    float a=2*PI*f*t;
                    float env=Min(1,t*48)*Exp(-t*(night?6:3.7f))*Min(1,(2*beat-k)/430f);
                    float value=Sin(a+.12f*Sin(2*a))+.27f*Sin(a*(age%2==0?2:3))+.13f*Sin(.501f*a);
                    samples[(note*beat+k)%samples.Length]+=env*value*(note%4==0?.34f:.18f);
                }
            }
            Theme.clip=AudioClip.Create("Farm "+age+(night?" at night":" at noon"),samples.Length,1,rate,false);
            Theme.clip.SetData(samples,0);Theme.volume=Options.music*.42f;Theme.Play();
        }
        public bool RequestAge()
        {
            if(Presenting || !AdvanceEra())return false;
            slide=0;Presenting=true;backScale=Time.timeScale;
            Time.timeScale=0;J.Player.Guided=true;
            return true;
        }
        public void NextSlide()
        {
            if(!Presenting)return;
            if(!Summary){slide=4;return;}
            Presenting=false;J.Player.Guided=false;Time.timeScale=backScale;
        }
        bool Cinema(Keyboard keys)
        {
            if(!Presenting)return false;
            if(keys!=null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame || FarmInput.OK || FarmInput.Back))
                NextSlide();
            else if(slide<4)slide=Min(4,slide+Time.unscaledDeltaTime);
            return true;
        }
    }
    public partial class ForestHud
    {
        Image film,folio,seal,rule;
        Text eraTitle,eraBody,eraNext;
        bool DrawEra(FarmWatch w)
        {
            if(!w.Presenting){if(film)film.gameObject.SetActive(false);return false;}
            if(!film){
                film=Element<Image>("Turning season",root,Vector2.zero,new(5000,5000));
                folio=Plate("Yearbook",film.transform,Vector2.zero,new(1150,470),new Color(.035f,.054f,.05f,.91f));
                seal=Plate("Sunrise",folio.transform,new(0,212),new(34,34),Amber);
                rule=Plate("Horizon",folio.transform,new(0,38),new(750,3),Amber);
                eraTitle=Caption(folio.transform,new(0,112),new(1080,113),Milk,59);
                eraBody=Caption(folio.transform,new(0,-42),new(1070,150),Milk,27);
                eraNext=Caption(folio.transform,new(0,-167),new(960,48),Amber,22);
            }
            film.gameObject.SetActive(true);film.transform.SetAsLastSibling();
            float t=w.Slide;
            film.color=Color.Lerp(new(.84f,.72f,.48f,.96f),new(.015f,.035f,.035f,.55f),SmoothStep(0,1,t*3));
            seal.color=rule.color=eraTitle.color=w.InkColor;
            seal.rectTransform.localRotation=Quaternion.Euler(0,0,45+180*t);
            folio.rectTransform.anchoredPosition=new(0,-70*(1-SmoothStep(0,1,t*2.7f)));
            rule.rectTransform.sizeDelta=new(850*SmoothStep(0,1,t*1.5f),3);
            eraTitle.text=w.State.Age.name+" 시대";
            eraBody.text=w.Summary?w.Unlocks:w.Tip;
            eraNext.text=FarmInput.UsingPad?(w.Summary?"A   농장으로 돌아가기":"A   건너뛰기"):w.Summary?"Enter   농장으로 돌아가기":"Space   건너뛰기";
            return true;
        }
    }
}
