#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        public static void Duel(FarmWatch w,int group,int seed)
        {
            w.NewFarm();Ready(w,new[]{0,1,3,6}[group]);
            var s=w.State;
            w.RaidSeed=seed;s.farm.Stored=12;
            s.Tick(108);w.InputAndTime(0,null,false);
        }
        public static IEnumerator Reactions(FarmWatch w)
        {
            var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Idle",7);
            var s=w.State;s.Tick(108);w.InputAndTime(.01f,null,false);
            Check(s.Dark && s.Remaining==38,"night clock");
            var e=w.Spawn();
            Time.captureDeltaTime=.02f;
            var from=w.transform.position;
            Check(w.Dodge(Vector3.right) && !w.Dodge(Vector3.forward),"dodge recovery");
            w.ReceiveBlow(e,12);
            Check(s.Health==100 && w.Evaded==1,"brief invulnerability");
            for(int k=0;k<40 && w.Invincible;k++)yield return null;
            Check(!w.Invincible,"dodge did not end");
            Check(!w.Dodge(Vector3.left),"cooldown");
            e.transform.position=w.transform.position+w.transform.forward*1.3f;
            w.CombatPose(.02f,false,true);
            w.ReceiveBlow(e,15);
            Check(w.Parries==1 && e.stagger>.6f && s.Health==100,"timed parry");
            w.CombatPose(.02f,false,false);
            w.ReceiveBlow(e,12);
            Check(s.Health==88 && w.HitFlash>0 && w.Kick>0 && w.Freeze>0 && w.AudioFeedback,"player response");
            var pre=w.transform.position;
            yield return null;yield return null;
            Check(Vector3.Distance(pre,w.transform.position)>.001f && Vector3.Distance(from,pre)>.001f,"shove");
            var p=e.transform.position;
            w.Impact(e,2,false);
            Check(e.hp>0 && e.hit>0 && e.stagger>0 && w.Freeze>0 && w.Kick>0 && w.AudioFeedback,"enemy response");
            Check(Vector3.Distance(p,e.transform.position)>.001f,"no enemy knockback");
            w.Options.shake=false;w.ReceiveBlow(e,9);
            Check(w.Kick==0 && w.HitFlash>0,"disable shake");
            bot.Disconnect();
        }
        public static void Traps(FarmWatch w)
        {
            var s=w.State;s.farm.Stored=20;
            Check(w.BuildAt(0,false) && w.BuildAt(0,true) && !w.BuildAt(0,true),"build");
            Check(s.Food==20-w.data.fenceCost-w.data.trapCost,"food");
            Check(w.walls[0].activeSelf && w.stakes[0].activeSelf,"visible");
            Check(w.walls[0].GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Palisade") &&
                w.stakes[0].GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Snare"),"Blender meshes");
            s.Tick(108);w.InputAndTime(.01f,null,false);
            Check(!w.BuildAt(1,false),"night construction");
            var r=w.Spawn();
            w.Snare(r,0);Check(s.trap[0]==0 && r.Fraction<1,"trap");
            int strength=s.wall[0];w.HitHome(0,9);
            Check(s.wall[0]<strength && s.Integrity==100,"intercept");
        }
        public static void RaidProof(FarmWatch w)
        {
            var s=w.State;
            s.Tick(108);w.InputAndTime(.01f,null,false);
            var r=w.Spawn();
            Check(r.Beast && r.flank!=0,"flanking route");
            var paths=new WatchPath();paths.Map(w.depot,w.J.Player.Body);
            var distant=paths.Point(paths.Spawn(902,3));
            Check(Vector3.Distance(distant,paths.Point(paths.Closest(distant)))<.01f,"outer cells must also be searchable");
            Check(!paths.Passable(new Vector3(3.9f,0,-7.7f),new Vector3(2.4f,0,-6.28f)),"elm collision");
            Raider Enemy(RaiderKind kind){
                var actor=UnityEngine.Object.Instantiate(w.data.invaders[(int)kind]).GetComponent<Raider>();
                actor.Wake(100,1,0,w.transform.position+w.transform.forward*2);return actor;
            }
            r=Enemy(RaiderKind.Scout);
            int pantry=s.Food;
            w.Plunder(r);
            Check(r.carry>0 && r.retreat && s.Food<pantry,"theft");
            w.Impact(r,999,false);Check(s.Food==pantry,"loot return");
            r=Enemy(RaiderKind.Knight);
            r.transform.position=w.transform.position+w.transform.forward*2;
            r.transform.forward=-w.transform.forward;
            int health=r.hp;w.Impact(r,22,false);
            Check(health==r.hp && r.Shielded,"front shield");
            w.Impact(r,21,true);Check(r.hp<health && !r.Shielded,"guard break");
            r=Enemy(RaiderKind.Walker);
            Check(r.Ranged && r.Machine && r.Weak.y>r.Aim.y,"weak point");
            var lines=File.ReadAllLines("Evidence/combat.csv");
            Check(lines.Length==161,"160 raids required");
            for(int group=0;group<4;group++){
                double[] hp={0,0},times={0,0};int[] kills={0,0};
                for(int trial=0;trial<20;trial++)for(int policy=0;policy<2;policy++){
                    var v=lines[1+group*40+trial*2+policy].Split(',');
                    Check(int.Parse(v[0])==group && int.Parse(v[1])==901+trial && v[2]==(policy==0?"Guard":"Full"),"pair");
                    hp[policy]+=int.Parse(v[3]);times[policy]+=double.Parse(v[4],System.Globalization.CultureInfo.InvariantCulture);
                    kills[policy]+=int.Parse(v[5]);
                    Check(int.Parse(v[6])==0 && float.Parse(v[7],System.Globalization.CultureInfo.InvariantCulture)<=38f,"night/errors");
                }
                Check(kills[1]>0 && ((hp[1]>0 && hp[1]>=hp[0]*1.3) || (times[0]>0 && times[1]<=times[0]*.7)),"group "+group+" performance");
            }
        }
    }
}
#endif
