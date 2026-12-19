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
        public bool Shooting=>Armed && weapon.gameObject.activeSelf;
        public bool Axing=>Mode==1 && J.Rules.Land<9;
        public bool Alert=>!State.Dark && State.Remaining<data.duskSeconds;
        public bool Help {get;private set;}
        public bool Automatic=>State.AgeIndex>=data.automationAge;
        public bool Irrigated=>State.AgeIndex>=data.irrigationAge;
        public Transform Eye=>J.Player.Eye.transform;
        public string Info,Message;
        public float MessageUntil,Flash,HitFlash;
        public int DayYield;
        public float Daylight {get;private set;}
        public string NameOf(int i)=>data.crops[State.cultivar[i]].name;
        public string Forecast=>data.forecasts[(int)State.Event];
        public bool Calm=>State.Event==RaidKind.Rest;
        public string SideName=>sides[Side];
        static readonly string[] sides={"북쪽","동쪽","남쪽","서쪽"};
        public static readonly Vector3[] Directions={Vector3.forward,Vector3.right,Vector3.back,Vector3.left};
        public static int Bearing(Vector3 v)=>Abs(v.x)>Abs(v.z)?(v.x>0?1:3):(v.z>0?0:2);
        float growAt,meals,autoAt;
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
            bool away=!J.BookOpen && (!Application.isFocused || Cursor.lockState!=CursorLockMode.Locked);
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

        internal void Begin(Journey journey)
        {
            J=journey;
            State=new WatchRules(data,J.Rules);
            sun=RenderSettings.sun;
            sunAngle=sun.transform.rotation;sunColor=sun.color;intensity=sun.intensity;
            Shader.SetGlobalVector(Hearth,depot.position);
            J.beds[0].gameObject.SetActive(true);
            for(int i=0;i<2;i++){
                var f=J.Rules.rows[i];f.Dig();f.Sow(1);f.Cover();
                if(i==0)f.Pour(Time.timeAsDouble-data.crops[0].seconds-1);
            }
            J.grainPile.gameObject.SetActive(true);
            J.Player.Face(J.beds[0].transform.position+Vector3.up*.52f-Eye.position);
            SetEra();
            InitDefence();
            Notice("첫 수확을 해 보자.  익은 조에 왼쪽을 길게 누르세요.",5);
        }

        void SetEra()
        {
            blade.sharedMesh=State.Age.weaponMesh;
            farmTool.sharedMesh=State.Age.toolMesh;
            for(int i=0;i<changes.Length;i++)
                changes[i].gameObject.SetActive(i<=State.AgeIndex);
            for(int i=0;i<machines.Length;i++)machines[i].SetActive(State.AgeIndex>=data.machineAge+i);
            for(int i=0;i<9;i++)RefreshCrop(i);
        }
        internal void RefreshCrop(int i)
        {
            var field=J.Rules.rows[i];
            var crop=data.crops[State.cultivar[i]];
            plants[i].sharedMesh=crop.plant;
            double t=field.Growth(Time.timeAsDouble,crop.seconds);
            J.beds[i].Refresh(field,t);
        }
        public void Pick(int i)
        {
            var item=data.crops[State.cultivar[i]];
            if(!State.Harvest(i))return;
            DayYield+=item.goods;
            Flash=1;
            Notice(item.name+"  +"+item.goods+"알     발전  +"+item.points+"점"+(State.CanAdvance?"     G  시대 발전":""),2.6f);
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
                if(!State.Dark && Automatic && i==0 && Time.time>=autoAt && i!=J.Row)
                {
                    if(f.Phase==Phase.Ripe){Pick(i);autoAt=Time.time+2;}
                    else if(f.Phase==Phase.Ground){
                        f.Dig();f.Sow(2);f.Cover();f.Pour(Time.timeAsDouble);
                        State.cultivar[i]=State.Seeds; RefreshCrop(i);autoAt=Time.time+2;
                    }
                }
            }
        }
        public void Modes(int mode)
        {
            if(State.Dark && mode!=2)return;
            if(J.axe.Busy || J.Reaching || J.axe.Grip.Held || J.Player.Guided)return;
            if(mode==1 && J.Rules.Land>=9){Notice("아홉 칸이 모두 열렸어요.");return;}
            if(Mode==2 && mode!=2){trail.enabled=false;strike=-1;Blocking=false;Mark=null;}
            Mode=mode;
        }
        internal void InputAndTime(float dt,Keyboard keys,bool active)
        {
            Flash=MoveTowards(Flash,0,dt*3.1f);HitFlash=MoveTowards(HitFlash,0,dt*3.2f);
            Side=Bearing(transform.position-depot.position);
            if(active && keys.hKey.wasPressedThisFrame)Help=!Help;
            if(active && !J.Reaching && !J.axe.Busy && !J.Player.Guided)
            {
                if(keys.fKey.wasPressedThisFrame && Time.time>=meals)
                {
                    if(State.Heal()){meals=Time.time+2;Notice("식사  ·  체력 회복",1.6f);}
                    else Notice(State.Health==data.playerLife?"체력이 가득 찼어요.":"먹을 낟알이 모자라요.");
                }
                if(!State.Dark)
                {
                    if(keys.digit1Key.wasPressedThisFrame)Modes(0);
                    if(keys.digit2Key.wasPressedThisFrame)Modes(1);
                    if(keys.digit3Key.wasPressedThisFrame)Modes(2);
                    if(keys.qKey.wasPressedThisFrame)
                    {
                        State.ChangeSeed();var c=data.crops[State.Seeds];
                        Notice(c.name+" 씨앗    "+c.seconds+"초    "+c.goods+"알    "+c.points+"점");
                    }
                    if(keys.gKey.wasPressedThisFrame)
                    {
                        if(State.Advance())
                        {
                            J.NewEra();SetEra();
                            Notice(State.Age.name+" 시대    "+State.Age.implement+" · "+State.Age.weapon+" · "+data.crops[State.Seeds].name,5);
                        }
                        else Notice(State.Final?"최종 시대입니다. 농사는 계속됩니다.":"수확으로 발전 점수를 더 모으세요.");
                    }
                    if(keys.rKey.wasPressedThisFrame)
                    {
                        if(State.Improve()){J.Chime();Notice("무기 강화  +"+State.Forge+"    공격력 "+State.Damage);}
                        else Notice(State.Cost>0?"강화에 낟알 "+State.Cost+"알이 필요해요.":"무기를 끝까지 강화했어요.");
                    }
                    if(keys.nKey.wasPressedThisFrame)State.CallDusk();
                    if(keys.zKey.wasPressedThisFrame || keys.xKey.wasPressedThisFrame)
                    {
                        bool spikes=keys.xKey.wasPressedThisFrame;
                        if(State.Build(Side,spikes)){J.Chime();Notice("저장고 "+SideName+(spikes?"  덫 설치":"  울타리 보강"));}
                        else Notice("설비가 온전하거나 낟알이 모자라요.");
                    }
                }
            }
            for(int i=0;i<4;i++)
            {
                walls[i].SetActive(State.wall[i]>0);
                stakes[i].SetActive(State.trap[i]>0);
            }
            State.Tick(dt);
            if(!State.Dark && State.Due && !J.axe.Busy && !J.Reaching && !J.Player.Guided)
            {
                if(J.axe.Grip.Held)J.axe.Grip.Release(false);
                State.BeginNight();savedMode=Mode;Mode=2;
                BeginRaid();
                Notice(Calm?"고요한 밤  ·  오늘은 바람 소리뿐이다.":Forecast+"    "+State.Age.threat+"    저장고를 지키세요.",3.3f);
            }
            Growth();
            if(State.Dark)Raid(dt);
            if(State.Dark && (State.Due || State.Breached || (!Calm && Cleared)))
            {
                bool lost=State.Breached;
                bool rest=Calm;
                int down=State.Kills;
                State.Dawn();EndRaid();
                Mode=savedMode==1 && J.Rules.Land<9?1:0;
                Notice(lost?"새벽  ·  저장고에서 "+State.Loss+"알을 잃었다. 땅과 발전 점수는 그대로다.":
                    (rest?"평온한 아침":"방어 성공    "+down+"기 저지")+"    어제 수확 "+DayYield+"알",4);
                DayYield=0;J.Chime();
            }
            Lighting(dt);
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
            ResumeTime();
            Shader.SetGlobalVector(Clock,Vector4.zero);Shader.SetGlobalVector(Hearth,Vector4.zero);
            DisposeDefence();
        }
    }
}
