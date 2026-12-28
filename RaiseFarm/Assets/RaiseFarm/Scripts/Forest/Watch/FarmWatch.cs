using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    // A scene opts in by adding this component. Journey keeps ownership of the
    // hands, tools and field, including the original planting/harvest animation.
    public sealed partial class FarmWatch : MonoBehaviour
    {
        public WatchPlan data;
        public Transform depot, weapon, cultivator;
        public Transform[] changes;
        public GameObject[] walls, stakes, lanterns, machines;
        public MeshFilter[] plants;
        public MeshFilter blade, farmTool;
        public GameObject[] sunlight;
        public WatchRules State {get;private set;}
        public Journey J {get;private set;}
        public Goal Step=new(TaskId.Dig,"농사");
        public int Mode {get;private set;}
        public int Side {get;private set;}
        public bool Armed=>Mode==2;
        public bool FieldToolDrawn {get;private set;}
        public bool Shooting=>Armed && weapon.gameObject.activeSelf;
        public bool Axing=>Mode==1 && (State.Round || J.Rules.Land<9);
        public bool Alert=>!State.Dark && State.Remaining<data.duskSeconds;
        public bool Help {get;private set;}
        public bool Automatic=>State.AgeIndex>=data.automationAge;
        public bool Irrigated=>data.Five?State.Craft.irrigation:State.AgeIndex>=data.irrigationAge;
        public Transform Eye=>J.Player.Eye.transform;
        public string Info,Message;
        public float MessageUntil,Flash,HitFlash;
        public int DayYield,LastHealth,LastHome;
        public float Daylight {get;private set;}
        public string NameOf(int i)=>data.crops[State.cultivar[i]].name;
        public string Forecast=>State.Round?State.Tonight.Header:State.LastRaid?"마지막 대습격":State.Endless?"끝없는 밤 "+State.EndlessNight:data.forecasts[(int)State.Event];
        public bool Calm=>State.Event==RaidKind.Rest;
        public string SideName=>sides[Side];
        static readonly string[] sides={"북쪽","동쪽","남쪽","서쪽"};
        public static readonly Vector3[] Directions={Vector3.forward,Vector3.right,Vector3.back,Vector3.left};
        public static int Bearing(Vector3 v)=>Abs(v.x)>Abs(v.z)?(v.x>0?1:3):(v.z>0?0:2);
        float growAt,meals;
        float dusk;
        int savedMode;
        Light sun;
        Quaternion sunAngle;
        Color sunColor;
        float intensity;
        static readonly int Clock=Shader.PropertyToID("_HearthHour");
        static readonly int Hearth=Shader.PropertyToID("_HearthCenter");
        public void Notice(string text,float duration=2.9f){Message=text;MessageUntil=Time.time+duration;}

        public bool Away {get;private set;}
        float previousScale;
        internal bool PauseWhenAway()
        {
            // The journal already owns the pause while open.
            bool away=!FarmPilot.Active && !J.BookOpen && (!Application.isFocused || Cursor.lockState!=CursorLockMode.Locked);
            if(away && !Away)
            {
                previousScale=Time.timeScale;
                Time.timeScale=0;
                Away=true;
            }
            else if(!away && Away)ResumeTime();
            return Away;
        }
        void ResumeTime()
        {
            if(Away)Time.timeScale=previousScale;
            Away=false;
        }

        Shoreline shore;
        void FixedUpdate()
        {
            if(shore==null)return;
            foreach(var log in J.Timber)if(log && log.Type==Kind.Log)shore.FloatTimber(log);
        }

        internal void Begin(Journey journey)
        {
            J=journey;
            // Walker's Awake sets a solid clear even when the authored scene has a sky.
            if(raidEntrances?.Length==4 && RenderSettings.skybox)J.Player.Eye.clearFlags=CameraClearFlags.Skybox;
            State=new WatchRules(data,J.Rules);
            if(State.Round && raidEntrances?.Length==4){
                shore=new Shoreline(raidEntrances[0].parent.parent,J.Player.transform);
                J.Player.LimitTravel=shore.Limit;
            }
            sun=RenderSettings.sun;
            sunAngle=sun.transform.rotation;sunColor=sun.color;intensity=sun.intensity;
            Shader.SetGlobalVector(Hearth,depot.position);
            J.beds[0].gameObject.SetActive(true);
            for(int i=0;i<2;i++){
                var f=J.Rules.rows[i];f.Dig();f.Sow(1);f.Cover();
                if(i==0)f.Pour(Time.timeAsDouble-data.crops[0].seconds-1);
            }
            J.grainPile.gameObject.SetActive(true);
            J.Player.Face(raidEntrances?.Length==4?new Vector3(1,-.045f,.28f):
                J.beds[0].transform.position+Vector3.up*.52f-Eye.position);
            SetEra();
            InitDefence();
            if(State.Round)InitSignals();
            if(data.Five)ResetArsenal();
            Notice("첫 수확을 해 보자.  익은 조에 왼쪽을 길게 누르세요.",5);
        }

        void SetEra()
        {
            blade.sharedMesh=data.Five?HandArm.shape:State.Age.weaponMesh;
            farmTool.sharedMesh=State.Age.toolMesh;
            for(int i=0;i<changes.Length;i++)
                changes[i].gameObject.SetActive(i<=State.AgeIndex);
            for(int i=0;i<machines.Length;i++)machines[i].SetActive(State.AgeIndex>=data.machineAge+i);
            for(int i=0;i<9;i++)RefreshCrop(i);
            DressFarm();
            if(data.Five)EquipFarm();
        }
        internal void RefreshCrop(int i)
        {
            var field=J.Rules.rows[i];
            var crop=data.crops[State.cultivar[i]];
            plants[i].sharedMesh=crop.plant;
            double t=field.Growth(Time.timeAsDouble,State.GrowthSeconds(State.cultivar[i]));
            J.beds[i].Refresh(field,t);
            if(data.Five && paddies!=null && i<paddies.Length)paddies[i].gameObject.SetActive(data.inventions[State.cultivar[i]].paddy && field.Phase>=Phase.Wet);
        }
        public void Pick(int i)
        {
            var item=data.crops[State.cultivar[i]];
            int goods=State.NextYield(i),points=State.PointsFor(i);
            if(!State.Harvest(i))return;
            DayYield+=goods;
            Flash=1;
            if(State.Round)Notice(item.name+"    +"+goods+"알     ·     보유 "+State.Goods.Amount(State.cultivar[i])+"알",1.68f);
            else Notice(item.name+"  +"+goods+"알     발전  +"+points+"점"+(State.CanAdvance?"     G  시대 발전":State.AwaitingScout?"   밤에 낯선 무기 확인":""),2.6f);
            RefreshCrop(i);
        }
        void Growth()
        {
            if(Time.time<growAt)return;
            growAt=Time.time+.25f;
            for(int i=0;i<J.Rules.Land;i++)
            {
                var f=J.Rules.rows[i];
                if(f.Phase==Phase.Wet)RefreshCrop(i);

            }
        }
        public void Modes(int mode)
        {
            if(State.Dark && mode!=2 && !(State.Round && mode==1))return;
            if(J.axe.Busy || J.Reaching || J.axe.Grip.Held || J.Player.Guided)return;
            if(!State.Round && mode==1 && J.Rules.Land>=9){Notice("아홉 칸이 모두 열렸어요.");return;}
            if(Mode==2 && mode!=2){ReleaseChain();trail.enabled=false;strike=-1;Blocking=false;Mark=null;}
            if(mode!=0)FieldToolDrawn=false;
            Mode=mode;
        }
        internal void InputAndTime(float dt,Keyboard keys,bool active)
        {
            Motion(dt,keys,active);
            Options.bob=J.Player.Bob;
            Flash=MoveTowards(Flash,0,dt*3.1f);HitFlash=MoveTowards(HitFlash,0,dt*3.2f);
            Side=Bearing(transform.position-depot.position);
            if(data.Five)SeasonInput(active,dt);
            if(active && FarmInput.Pressed(Key.H))Help=!Help;
            if(active && !J.Reaching && !J.axe.Busy && !J.Player.Guided)
            {
                if(FarmInput.Pressed(Key.F) && Time.time>=meals)
                {
                    if(State.Heal()){meals=Time.time+2;Notice("식사  ·  체력 회복",1.6f);}
                    else Notice(State.Health==data.playerLife?"체력이 가득 찼어요.":"먹을 낟알이 모자라요.");
                }
                if(State.Dark && State.Round && FarmInput.Pressed(Key.Digit2))Modes(1);
                if(!State.Dark)
                {
                    if(FarmInput.Pressed(Key.Z))Place(false);
                    if(FarmInput.Pressed(Key.X))Place(true);
                    if(FarmInput.Pressed(Key.Digit1) && !J.axe.Grip.Held){
                        Modes(0);
                        if(data.Five && Mode==0){
                            FieldToolDrawn=!FieldToolDrawn;
                            J.WaterInHands=false;
                            Notice(FieldToolDrawn?State.Age.implement+" 들기":"맨손",1);
                        }
                    }
                    if(FarmInput.Pressed(Key.Digit2))Modes(1);
                    if(!data.Five && FarmInput.Pressed(Key.Digit3))Modes(2);
                    if(FarmInput.Pressed(Key.Q))
                    {
                        State.ChangeSeed();var c=data.crops[State.Seeds];
                        Notice(c.name+" 씨앗    "+State.GrowthSeconds(State.Seeds).ToString("0.#")+"초    "+c.goods+"알"+(State.Round?"":"    "+c.points+"점"));
                    }
                    if(FarmInput.Pressed(Key.G))
                    {
                        if(RequestAge())
                        {
                            Notice(State.Age.name+" 시대    "+State.Age.implement+" · "+State.Age.weapon+" · "+data.crops[State.Seeds].name,5);return;
                        }
                        else if(State.Round)Notice((State.AgeIndex==0?"9일째 우두머리를 막으면 발전해요.":"18일째 우두머리까지 저장고를 지키세요."));
                        else Notice(State.AwaitingScout?"오늘 밤 낯선 무기를 확인한 뒤 아침에 G를 누르세요.":State.Final?"최종 시대입니다. 농사는 계속됩니다.":"수확으로 발전 점수를 더 모으세요.");
                    }
                    if(!data.Five && FarmInput.Pressed(Key.R))
                    {
                        if(State.Improve()){J.Chime();Notice("무기 강화  +"+State.Forge+"    공격력 "+State.Damage);}
                        else Notice(State.Cost>0?"강화에 낟알 "+State.Cost+"알이 필요해요.":"무기를 끝까지 강화했어요.");
                    }
                    if(FarmInput.Pressed(Key.N))State.CallDusk();
                }
            }
            ShowDefences();
            State.Tick(dt);WarnAtDusk();
            if(!State.Dark && State.Due && !J.axe.Busy && !J.Reaching && !J.Player.Guided)
            {
                if(J.axe.Grip.Held)J.axe.Grip.Release(false);
                State.BeginNight();Lesson=5;PlayMotif();
                if(State.Round)duskRecord=CaptureFarm();
                SaveNow();
                if(!data.Five){savedMode=Mode;Mode=2;}
                BeginRaid();
                if(State.Round)Notice("밤이 왔어요    "+TonightLabel+"    저장고를 지키세요.",3);
                else Notice(Calm?"고요한 밤  ·  오늘은 바람 소리뿐이다.":Forecast+"    "+State.Age.threat+"    저장고를 지키세요.",3.3f);
            }
            Growth();
            if(State.Dark && Freeze<=0)Raid(dt);
            if(State.Round && State.Dark){
                CheckDepot();
                if(State.Breached || Cleared && State.ClearedNight)CloseRound();
            }
            else if(State.Dark && (State.Due || State.Breached || (!Calm && Cleared)))
            {
                bool lost=State.Breached;
                bool rest=Calm;
                int down=State.Kills;
                LastHealth=State.Health;LastHome=State.Integrity;
                State.Dawn();EndRaid();PlayMotif();
                if(!data.Five)Mode=savedMode==1 && J.Rules.Land<9?1:0;
                Notice(lost?"새벽  ·  저장고에서 "+State.Loss+"알을 잃었다. 땅과 발전 점수는 그대로다.":
                    (rest?"평온한 아침":"방어 성공    "+down+"기 저지")+"    어제 수확 "+DayYield+"알",4);
                DayYield=0;Emit(Chirp.Dawn);Repair();
                CloseNight(lost);
            }
            Lighting(dt);FarmSky(dt);
        }
        void Lighting(float dt)
        {
            float evening=State.Dark?1:Clamp01(1-State.Remaining/data.duskSeconds);
            float dark=State.Dark?1:SmoothStep(0,.63f,evening);
            dusk=MoveTowards(dusk,dark,dt*.41f);
            float amber=Sin(PI*dusk);
            float mist=State.Event==RaidKind.Mist?dusk:0;
            Daylight=1-dusk;
            sun.transform.rotation=Quaternion.Euler(0,9*evening,0)*sunAngle;
            sun.color=Color.Lerp(sunColor,new Color(.54f,.68f,1),dusk);
            sun.intensity=intensity*(1-.62f*dusk);
            Shader.SetGlobalVector(Clock,new Vector4(dusk,amber,mist,Time.time));
            foreach(var o in sunlight)if(o && o.activeSelf!=(dusk<.49f))o.SetActive(dusk<.49f);
            foreach(var o in lanterns)if(o.activeSelf!=(dusk>.29f))o.SetActive(dusk>.29f);
        }
        void OnDestroy()
        {
            FarmInput.Detach(this);
            AudioListener.volume=beforeVolume;
            ResumeTime();if(Paused || AtTitle || Gifts || Presenting || EndScreen || AtBench || atBoundary)Time.timeScale=1;
            if(Theme && Theme.clip)Destroy(Theme.clip);
            Shader.SetGlobalVector(EpochSun,Vector4.zero);
            Shader.SetGlobalVector(Clock,Vector4.zero);Shader.SetGlobalVector(Hearth,Vector4.zero);
            if(flecks)Destroy(flecks);
            ReleaseSignals();DisposeCues();DisposeDefence();
        }
    }
}
