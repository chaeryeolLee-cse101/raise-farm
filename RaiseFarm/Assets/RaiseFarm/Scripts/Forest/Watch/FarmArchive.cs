using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace RaiseFarm.Forest
{
    [Serializable] public sealed class FarmOptions
    {
        public float master=1,music=.44f,fx=.86f,sensitivity=1;
        public int[] buttons;
        public int width=1920,height=1080;
        public bool fullscreen=true,shake=true,bob=true;
    }

    [Serializable] public sealed class BedRecord
    {
        public Phase phase;
        public int kind,grade;
        public double remaining;
    }

    [Serializable] public sealed class FarmRecord
    {
        public FarmGoods goods;
        public int farmSeed,health,integrity;
        public int[] gathered;
        public int[] treeOrder;
        public BarkCut[] cuts;
        public LogPose[] logs;
        public bool night;
        public int mode;
        public Vector3 standing,looking;
        public bool hasWater,fieldTool;
        public int age,points,total,food,day=1,land=3,wood,harvested,forge,seed,water,survived,dayYield;
        public bool buried;
        public Vector3 cacheSpot;
        public int fertilizerSpent;
        public int[] bolts=new int[4];
        public int[] walls=new int[4],traps=new int[4],rewards=new int[18];
        public BedRecord[] beds=new BedRecord[9];
        public int[] stock=new int[10];
        public int known,made,bookEra;
        public bool[] collected=Array.Empty<bool>();
        public float seconds=108;
        public int medals,defeats;
        public int best,techniques,reaped,choices,lesson,guideBed;
        public bool choosing,ending,storyWon,lastRaid,previewSeen;
        public int streak,endless;
        public FarmOptions options=new();
        public bool Valid(WatchPlan p)
        {
            if(age<0 || age>=p.ages.Length || points<0 || total<0 || food<0 || day<1 ||
                land<3 || land>9 || forge<0 || !p.Five && forge>p.temperCost.Length || seed<0 || seed>=p.crops.Length ||
                !(seconds>=0 && seconds<=p.daySeconds) || options==null || beds?.Length!=9 ||
                walls?.Length!=4 || traps?.Length!=4 || rewards?.Length!=18 || stock?.Length!=10 || collected==null)return false;
            if(p.Five && (goods==null || !goods.Valid(p,age,food)))return false;
            if(p.Five && p.rounds.active && age<p.rounds.eras){
                if(health<=0 || health>p.playerLife || integrity<=0 || integrity>p.baseLife || mode<0 || mode>2 ||
                    gathered?.Length!=p.crops.Length || day>p.rounds.TotalDays || survived<0 || survived>=p.rounds.TotalDays ||
                    best<0 || seed>age || age>0 && day<=age*p.rounds.days || (night && choosing))return false;
                foreach(var crop in gathered)if(crop<0)return false;
                // Older saves used the authored tree order and banked all logs.
                if(treeOrder is {Length:>0}){
                    if(treeOrder.Length!=6)return false;
                    int seen=0;
                    foreach(int id in treeOrder){
                        if(id<0 || id>=6 || (seen & (1<<id))!=0)return false;
                        seen|=1<<id;
                    }
                }
                if(logs!=null){
                    if(logs.Length>wood || logs.Length>3*(land-3))return false;
                    foreach(var log in logs)
                        if(!(log.center.sqrMagnitude<1e6f && Mathf.Abs(Quaternion.Dot(log.turn,log.turn)-1)<.01f))return false;
                }
                if(cuts!=null){
                    if(cuts.Length>6*32)return false;
                    foreach(var cut in cuts)
                        if(cut.tree<0 || cut.tree>=6 || !(cut.point.sqrMagnitude<400))return false;
                }
            }
            foreach(var bed in beds)
                if(bed==null || bed.kind<0 || bed.kind>=p.crops.Length || (int)bed.phase<0 ||
                    bed.phase>Phase.Ripe || !(bed.remaining>=0 && bed.remaining<=p.crops[bed.kind].seconds+.01))return false;
            return true;
        }
    }
    [Serializable] public sealed class FarmSlot
    {
        public FarmRecord current,dawn;
        public long revision;
        public bool retired;
    }
    public static class FarmArchive
    {
        [Serializable] sealed class Envelope
        {
            public int version;
            public string body;
            public string check;
        }
        [Serializable] sealed class FirstEdition
        {
            public int age=0,day=1,food=0,points=0;
        }
#if UNITY_EDITOR
        // A separate per-test directory prevents PlayMode tests overwriting a player's slot.
        public static string Session;
#endif
        public static string MainFile {
            get {
#if UNITY_EDITOR
                if(!string.IsNullOrEmpty(Session))return Path.Combine(Path.GetFullPath(Session),"farm.json");
#else
                if(ReleaseMeter.Running)return Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Audit",ReleaseMeter.Id,"farm.json");
#endif
                return Path.Combine(Application.persistentDataPath,"Saves","farm.json");
            }
        }
        public static string SlotPath(WatchPlan p)=>p.Five?Path.Combine(Path.GetDirectoryName(MainFile),"round-survival.json"):MainFile;
        // Checksum detects torn files, including ones that still parse as JSON.
        static string Sum(string data)
        {
            uint value=2166136261;
            foreach(byte b in Encoding.UTF8.GetBytes(data))value=unchecked((value^b)*16777619);
            return value.ToString("X8");
        }
        static FarmSlot Decode(string path,WatchPlan p)
        {
            try{
                if(!File.Exists(path) || new FileInfo(path).Length>2048000)return null;
                string raw=File.ReadAllText(path).Trim();
                if(!raw.StartsWith("{") || !raw.EndsWith("}"))return null;
                var e=JsonUtility.FromJson<Envelope>(raw);
                FarmSlot slot;
                if(e.version==1 && !p.Five){
                    var old=JsonUtility.FromJson<FirstEdition>(raw);
                    var r=new FarmRecord{age=old.age,day=old.day,food=old.food,points=old.points,
                        total=old.points,water=p.waterCapacity,seed=old.age};
                    for(int i=0;i<9;i++)r.beds[i]=new BedRecord();
                    slot=new FarmSlot{current=r,dawn=r};
                }else{
                    if(e.version!=(p.Five?3:2) || string.IsNullOrEmpty(e.body) || Sum(e.body)!=e.check)return null;
                    slot=JsonUtility.FromJson<FarmSlot>(e.body);
                }
                if(p.Five && slot?.retired==true)
                    return slot.current?.options!=null && slot.current.best>=0 && slot.revision>0?slot:null;
                return slot?.current?.Valid(p)==true && slot.dawn?.Valid(p)==true?slot:null;
            }catch(Exception ex)when(ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is FormatException){
                return null;
            }
        }
        static readonly string[] copies={"",".bak",".part",".bak.part"};
        // The newest complete write wins even if Windows stopped after a flush but before a rename.
        internal static FarmSlot Open(WatchPlan p,out string hint)
        {
            if(!p.Five)return Read(p,out hint);
            hint="";var path=SlotPath(p);
            FarmSlot latest=null;
            bool exists=false;
            foreach(string suffix in copies){
                if(!File.Exists(path+suffix))continue;
                exists=true;
                var candidate=Decode(path+suffix,p);
                if(candidate==null || latest!=null && candidate.revision<=latest.revision)continue;
                latest=candidate;
                hint=suffix==""?"":suffix==".bak"?"파일 손상으로 백업에서 복구했어요.":"중단된 저장에서 복구했어요.";
            }
            if(latest==null && exists)hint="저장본과 백업을 읽을 수 없어요. 새 농장에서 시작합니다.";
            return latest;
        }
        public static FarmSlot Read(WatchPlan p,out string hint)
        {
            if(p.Five){
                var latest=Open(p,out hint);
                return latest?.retired==true?null:latest;
            }
            hint="";
            var path=SlotPath(p);
            var slot=Decode(path,p);
            if(slot!=null)return slot;
            slot=Decode(path+".bak",p);
            if(slot!=null)hint="최근 파일이 손상되어 직전 백업을 불러왔습니다.";
            else if(File.Exists(path)||File.Exists(path+".bak"))hint="저장본과 백업이 손상되었습니다. 새 농장에서 시작합니다.";
            return slot;
        }
#if UNITY_EDITOR
        // Crash tests inject an I/O interruption at a real write boundary in an isolated save.
        internal static Action<string> WriteProbe;
#endif
        internal static string LastError {get;private set;}
        // A freshly flushed Windows file can be opened by an indexer before replacement.
        // Never truncate the live file. Keep the flushed copy available for recovery.
        static void CommitCopy(string path)
        {
            for(int pass=0;;pass++){
                try{
                    if(File.Exists(path))File.Replace(path+".part",path,null);
                    else File.Move(path+".part",path);
                    return;
                }catch(Exception e)when(pass<2 && (e is IOException || e is UnauthorizedAccessException)){
                    System.Threading.Thread.Sleep(pass==0?8:32);
                }
            }
        }
        static void Publish(string path,byte[] bytes,string copy)
        {
            using(var f=new FileStream(path+".part",FileMode.Create,FileAccess.Write,FileShare.None)){
                int half=bytes.Length/2;
                f.Write(bytes,0,half);
#if UNITY_EDITOR
                WriteProbe?.Invoke(copy+"-half");
#endif
                f.Write(bytes,half,bytes.Length-half);f.Flush(true);
            }
#if UNITY_EDITOR
            WriteProbe?.Invoke(copy+"-flushed");
#endif
            CommitCopy(path);
#if UNITY_EDITOR
            WriteProbe?.Invoke(copy+"-published");
#endif
        }
        public static bool Write(FarmSlot slot,WatchPlan p)
        {
            LastError="Invalid farm snapshot";
            if(slot==null || slot.current==null)return false;
            if(slot.retired){
                if(!p.Five || slot.current.options==null)return false;
            }else if(!slot.current.Valid(p) || slot.dawn?.Valid(p)!=true)return false;
            var path=SlotPath(p);
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                if(p.Five){
                    var previous=Open(p,out _);
                    slot.revision=Math.Max(DateTime.UtcNow.Ticks,(previous?.revision??0)+1);
                    var payload=JsonUtility.ToJson(slot);
                    var data=Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Envelope{version=3,body=payload,check=Sum(payload)}));
                    Publish(path,data,"main");
                    Publish(path+".bak",data,"backup");
                    LastError="";return true;
                }
                var body=JsonUtility.ToJson(slot);
                var bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Envelope{version=2,body=body,check=Sum(body)}));
                using(var f=new FileStream(path+".part",FileMode.Create,FileAccess.Write,FileShare.None))
                {
                    f.Write(bytes,0,bytes.Length);
                    f.Flush(true);
                }
                if(File.Exists(path))File.Replace(path+".part",path,Decode(path,p)==null?null:path+".bak");
                else File.Move(path+".part",path);
                return true;
            }catch(Exception ex)when(ex is IOException || ex is UnauthorizedAccessException){
                LastError=ex.Message;
                return false;
            }
        }
    }

    public sealed partial class Field
    {
        internal BedRecord Snapshot(double now,int type,float duration)=>new BedRecord{
            kind=type,phase=Phase,grade=Grade,
            remaining=Phase==Phase.Wet?Math.Clamp(duration-(now-irrigated),0,duration):0};
        internal void Restore(BedRecord saved,double now,float duration)
        {
            Grade=saved.grade;Phase=saved.phase;irrigated=now-duration+saved.remaining;
        }
    }

    public sealed partial class DiscoveryBook
    {
        internal void Remember(FarmRecord r)
        {
            r.bookEra=Era;
            foreach(var item in seen){
                r.known|=1<<(int)item;
                r.stock[(int)item]=Quantity(item);
            }
            foreach(var key in made)r.made|=1<<(int)key;
        }
        internal void Recall(FarmRecord r)
        {
            Era=r.bookEra;
            for(int i=0;i<r.stock.Length;i++){
                if((r.known&(1<<i))!=0)seen.Add((Supply)i);
                stock[(Supply)i]=r.stock[i];
            }
            foreach(var item in entries)if((r.made&(1<<(int)item.key))!=0)made.Add(item.key);
            Review(new System.Collections.Generic.List<RecipeKey>());
        }
    }

    public sealed partial class WatchRules
    {
        public int[] Rewards {get;private set;}=new int[18];
        internal void Restore(FarmRecord r)
        {
            buried=r.buried;cacheSpot=r.cacheSpot;fertilizerSpent=r.fertilizerSpent;
            PreviewSeen=r.previewSeen;StoryWon=r.storyWon;LastRaid=r.lastRaid;EndlessNight=r.endless;Streak=r.streak;
            Reaped=r.reaped;AgeIndex=r.age;Score=r.points;Total=r.total;Forge=r.forge;Seeds=r.seed;
            TotalDefeats=r.defeats;Survived=r.survived;Remaining=r.seconds;
            if(plan.Five)BeginRoundRecord(r);
            farm.Land=r.land;farm.Day=r.day;farm.Harvested=r.harvested;
            if(plan.Five)Goods=new Workshop(plan,r.goods);else farm.Stored=r.food;
            bolts=r.bolts?.Length==4?(int[])r.bolts.Clone():new int[4];
            wall=(int[])r.walls.Clone();trap=(int[])r.traps.Clone();Rewards=(int[])r.rewards.Clone();
            for(int i=0;i<9;i++){
                cultivar[i]=r.beds[i].kind;
                farm.rows[i].Restore(r.beds[i],Time.timeAsDouble,GrowthSeconds(cultivar[i]));
            }
        }
    }
}
