#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        // Matched last-stand trials. Same actor, open lane and timing for all three policies.
        // An isolated copy of the inventory lets the old weapon run on today's character.
        public IEnumerator CompareArms(int age)
        {
            var source=data;
            var plan=Instantiate(source);
            data=plan;
            var story=plan.inventions[age];
            var kit=story.kit;
            var previous=plan.inventions[Max(0,age-1)].kit;
            int challenge=new[]{2,1,2,0,0}[age];
            var foe=story.attackers[challenge];
            var file="Evidence/Five/duel"+age+".csv";
            var csv=new System.Text.StringBuilder("age,seed,role,policy,tool,distance,seconds,health,enemyHP,repelled\n");
            int[] hp=new int[3];
            var interval=OnDemandRendering.renderFrameInterval;
            var pilot=gameObject.AddComponent<FarmPilot>();pilot.Connect("Idle",730);
            var prior=State;
            J.enabled=false;J.Player.enabled=false;
            try{
                NewFarm();
                Time.captureDeltaTime=.05f;Time.timeScale=1;OnDemandRendering.renderFrameInterval=50;
                var target=Instantiate(plan.invaders[(int)foe.body]).GetComponent<Raider>();
                target.role=foe;pack.Add(target);
                var template=CaptureFarm();template.age=template.seed=age;template.forge=0;
                // Face along the open centre strip of the test farm.
                J.Player.Body.enabled=false;
                transform.position=new Vector3(-1.8f,0,-1.61f);
                Physics.SyncTransforms();
                for(int seed=901;seed<=920;seed++){
                    var random=new System.Random(seed);
                    float range=(foe.shoots?3.34f:1.16f)+(float)random.NextDouble()*(foe.shoots?1.24f:.35f);
                    float react=.12f+(float)random.NextDouble()*.28f;
                    float intent=.16f+(float)random.NextDouble()*.22f;
                    for(int policy=0;policy<3;policy++){
                        State=new WatchRules(plan,J.Rules);State.Restore(template);State.BeginNight();
                        ResetArsenal();Mode=2;shotAt=damageAt=0;StrikeReset();
                        story.kit=policy==0?kit:previous;
                        int slot=policy==1?new[]{0,2,0,2,1}[age]:policy==0?new[]{2,1,2,1,1}[age]:new[]{0,1,0,2,1}[age];
                        SelectArm(slot);
                        var g=HandArm;
                        target.Wake(foe.life,foe.speed,0,transform.position+Vector3.right*range);
                        Physics.SyncTransforms();
                        if(!ClearRay(Eye.position,target.Aim) || !ClearRay(target.Aim,Eye.position))
                            throw new Exception("Blocked trial lane "+Eye.position+" -> "+target.Aim);
                        target.transform.rotation=Quaternion.Euler(0,180,0);
                        target.delay=intent;
                        float seconds=0;
                        while(seconds<7 && !target.Dead && !target.retreat && State.Health>0){
                            const float tick=.05f;
                            Eye.rotation=Quaternion.LookRotation(target.Aim-Eye.position);
                            // The previous response to a scout archer is a torch. The old
                            // weapon policy still picks the longest range it can use.
                            bool guard=policy==1 && target.wind>0 && target.wind<.13f && age==2;
                            FlySpear(tick,false);
                            Wield(tick,seconds>=react && !guard,guard);
                            if(!target.Dead && !target.retreat && target.stagger<=0){
                                if(target.wind>0){
                                    target.wind-=tick;
                                    if(target.wind<=0)ResolveSwing(target,0,range);
                                }else if(target.delay<=0)Telegraph(target,true);
                            }
                            target.Animate(tick,false);elapsedNight=seconds;
                            seconds+=tick;yield return null;
                        }
                        hp[policy]+=State.Health;
                        csv.AppendLine(FormattableString.Invariant($"{age},{seed},{foe.line},{policy},{g.label},{range:F3},{seconds:F2},{State.Health},{target.hp},{target.retreat}"));
                    }
                }
                File.WriteAllText(file,csv.ToString());
                if(hp[0]<=0 || hp[0]<1.3*hp[1] || hp[0]<1.3*hp[2])throw new Exception("health "+string.Join(",",hp));
            }finally{
                story.kit=kit;State=prior;data=source;
                Time.captureDeltaTime=0;Time.timeScale=1;OnDemandRendering.renderFrameInterval=interval;
                ResetArsenal();pilot.Disconnect();Destroy(plan);
                J.Player.Body.enabled=true;J.enabled=true;J.Player.enabled=true;
            }
        }
        void StrikeReset(){shove=Vector3.zero;Freeze=0;loaded=0;strike=-1;Mark=null;}
    }
}
#endif
