#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        static void Check(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        static void Ready(FarmWatch w,int age)
        {
            var s=w.State;
            while(s.AgeIndex<age)
            {
                while(!s.CanAdvance){
                    var f=s.farm.rows[0];f.Clear();f.Dig();f.Sow(1);f.Cover();f.Pour(0);
                    f.Growth(100,w.data.crops[s.cultivar[0]].seconds);
                    Check(s.Harvest(0),"fixture harvest");
                }
                Check(w.AdvanceEra(),"advance");
            }
        }
        public static FarmRecord PrepareArchive(FarmWatch w,int age)
        {
            Ready(w,age);var s=w.State;
            s.farm.Land=9;s.farm.Day+=5+age;s.farm.Stored+=82;
            Check(s.Improve(),"forge");s.Tick(19.5f);
            s.wall[1]=42;s.trap[2]=1;s.Rewards[1]=1;s.Rewards[8]=1;
            w.Options.sensitivity=1.34f;w.Options.shake=false;w.Best=12;
            w.J.Book.Gather(Supply.SharpStone,new System.Collections.Generic.List<RecipeKey>());
            for(int i=0;i<9;i++){
                var f=s.farm.rows[i];f.Clear();
                s.cultivar[i]=age;
                int stage=i%6;
                if(stage>=1)f.Dig();
                if(stage>=2)f.Sow(1);
                if(stage>=3)f.Cover();
                if(stage>=4)f.Pour(Time.timeAsDouble-(stage==4?1.25:15));
                if(stage==5)f.Growth(Time.timeAsDouble,w.data.crops[age].seconds);
                w.RefreshCrop(i);
            }
            Check(w.SaveNow(),"save");
            return w.CaptureFarm();
        }
        public static void CompareArchive(FarmWatch w,FarmRecord a)
        {
            Check(w.HasContinue && w.AtTitle,"continue missing");w.ContinueFarm();
            var b=w.CaptureFarm();
            for(int i=0;i<9;i++){
                Check(Math.Abs(a.beds[i].remaining-b.beds[i].remaining)<.012,"growth "+i);
                b.beds[i].remaining=a.beds[i].remaining;
                Check(w.J.beds[i].gameObject.activeInHierarchy,"inactive bed "+i);
                Check(w.plants[i].sharedMesh==w.data.crops[a.beds[i].kind].plant,"crop mesh "+i);
                if(i<6)Check(!w.J.grove[i].standing.enabled && !w.J.grove[i].bole.gameObject.activeSelf,"uncut tree "+i);
            }
            Check(w.walls[1].activeSelf && w.stakes[2].activeSelf,"defences hidden");
            Check(w.blade.sharedMesh==w.State.Age.weaponMesh,"weapon");
            Check(JsonUtility.ToJson(a)==JsonUtility.ToJson(b),"record changed\n"+JsonUtility.ToJson(a)+"\n"+JsonUtility.ToJson(b));
        }
        public static void Corrupt(FarmWatch w)
        {
            var s=w.State;s.farm.Stored=41;Check(w.SaveNow(),"first");
            s.farm.Stored=54;Check(w.SaveNow(),"second");
            string file=FarmArchive.MainFile;var good=File.ReadAllText(file);
            foreach(string broken in new[]{"",good.Substring(0,good.Length/2),"뜻밖의 내용 %!",good.Replace("54","64")}){
                File.WriteAllText(file,broken);
                var record=FarmArchive.Read(w.data,out var hint);
                Check(record!=null && record.current.food==41 && hint.Contains("백업"),"backup "+hint);
            }
            File.WriteAllText(file+".bak","{");
            Check(FarmArchive.Read(w.data,out var error)==null && error.Contains("손상"),"double corruption");
        }
        public static void Legacy(FarmWatch w)
        {
            var file=FarmArchive.MainFile;
            File.WriteAllText(file,"{\"version\":1,\"age\":1,\"day\":4,\"food\":32,\"points\":74}");
            var previous=FarmArchive.Read(w.data,out _);
            Check(previous.current.age==1 && previous.current.food==32 && previous.current.day==4 && previous.current.points==74,"migration");
            w.State.farm.Stored=67;Check(w.SaveNow(),"current format");
            File.WriteAllText(file+".part","{");
            Check(FarmArchive.Read(w.data,out _).current.food==67,"torn temporary");
            Check(w.SaveNow() && !File.Exists(file+".part"),"atomic replace");
        }
        public static void ArchiveTimes(FarmWatch w)
        {
            int ReadDay()=>FarmArchive.Read(w.data,out _).current.day;
            Check(ReadDay()==1,"new game morning");
            Ready(w,1);Check(FarmArchive.Read(w.data,out _).current.age==1,"era auto-save");
            w.State.farm.Stored=87;w.SendMessage("OnApplicationQuit");
            Check(FarmArchive.Read(w.data,out _).current.food==87,"day quit");
            w.State.Tick(108);w.InputAndTime(.01f,null,false);
            Check(w.State.Dark && FarmArchive.Read(w.data,out _).current.age==0,"back to actual morning on entry");
            w.State.TakeHit(120,true);w.InputAndTime(.01f,null,false);
            Check(ReadDay()==2,"morning auto-save");
            int food=w.State.Food;
            w.State.farm.Stored+=43;w.State.Tick(108);w.InputAndTime(.01f,null,false);
            w.SendMessage("OnApplicationQuit");
            Check(FarmArchive.Read(w.data,out _).current.food==food,"night rollback");
        }
    }
}
#endif
