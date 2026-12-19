#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        static bool Outstretched(Raider r)
        {
            if(r.Beast || r.Flying)return false;
            var left=r.body.Find("Guard");var right=r.body.Find("Strike");
            return Mathf.Abs(Vector3.Dot(left.up,r.body.right))>.9f && Mathf.Abs(Vector3.Dot(right.up,r.body.right))>.9f;
        }
        public static void Paces(FarmWatch w)
        {
            var csv=new System.Text.StringBuilder("model,target_m_s,root_m_s,sole_m_s,delta_percent,contacts,air_m,slip_m_s,blend_s\n");
            const float dt=1f/90;
            Directory.CreateDirectory("Evidence/looks");
            foreach(var prefab in w.data.invaders)foreach(float speed in new[]{.91f,1.42f,2.19f}){
                var r=UnityEngine.Object.Instantiate(prefab).GetComponent<Raider>();
                if(r.Flying){UnityEngine.Object.Destroy(r.gameObject);continue;}
                var sole=r.forelegs[0].GetComponent<MeshFilter>().sharedMesh.vertices;
                float bottom=0;
                foreach(var p in sole)bottom=Mathf.Min(bottom,p.y);
                Vector3 anchor=new(0,bottom,.024f);
                r.Wake(80,1.3f,0,new Vector3(2,0,3));
                float plantedSpeed=0,rootSpeed=0,slip=0,highest=0,blend=0;
                int samples=0;
                var last=new Vector3[r.legs.Length];
                var contact=new bool[last.Length];
                for(int frame=0;frame<360;frame++){
                    var previous=r.transform.position;
                    r.transform.position+=Vector3.forward*(speed*dt);
                    r.Animate(dt,true);
                    if(r.WalkWeight<.9999f)blend=(frame+1)*dt;
                    Check(!Outstretched(r),"T "+r.kind);
                    for(int i=0;i<last.Length;i++){
                        var pos=r.forelegs[i].TransformPoint(anchor);
                        bool planted=r.Stance(i);
                        if(frame>=36 && planted && contact[i]){
                            float moved=(r.transform.position-previous).z;
                            rootSpeed+=moved/dt;plantedSpeed+=(moved-(pos-last[i]).z)/dt;
                            slip+=Mathf.Abs(pos.z-last[i].z)/dt;
                            samples++;
                        }
                        last[i]=pos;contact[i]=planted;
                        highest=Mathf.Max(highest,pos.y);
                    }
                }
                float delta=Mathf.Abs(plantedSpeed/rootSpeed-1);
                csv.AppendLine(FormattableString.Invariant($"{r.kind},{speed:F3},{rootSpeed/samples:F4},{plantedSpeed/samples:F4},{100*delta:F3},{samples},{highest:F4},{slip/samples:F4},{blend:F4}"));
                File.WriteAllText("Evidence/looks/steps.csv",csv.ToString());
                Check(samples>100 && delta<=.15f && slip/rootSpeed<=.15f && highest>.04f && blend>=.1f && blend<=.25f,"pace "+r.kind+" "+speed+" "+delta+" "+slip/rootSpeed+" "+highest+" "+blend);
                UnityEngine.Object.Destroy(r.gameObject);
            }
        }
        public static void React(FarmWatch w)
        {
            var csv=new System.Text.StringBuilder("model,max_deg_s,rest_to_attack_deg,hit_deg,fall_deg,blend_s,checked_poses,T_poses\n");
            const float dt=.01f;
            Directory.CreateDirectory("Evidence/looks");
            foreach(var prefab in w.data.invaders){
                var r=UnityEngine.Object.Instantiate(prefab).GetComponent<Raider>();
                r.Wake(100,1.2f,0,new Vector3(-1,0,-2));
                var rest=r.body.localRotation;
                float max=0,attack=0,hit=0,drop=0,blend=0;
                int t=0,inspected=0;
                for(int i=0;i<250;i++){
                    if(i==30)r.wind=.62f;
                    if(i==91)r.wind=0;
                    if(i==120)w.Impact(r,7,true);
                    if(i==175)w.Impact(r,2000,true);
                    if(i<30)r.transform.position+=Vector3.forward*.012f;
                    var q=r.transform.rotation;
                    r.Turn(i<80?Vector3.back:Vector3.right,dt);
                    max=Mathf.Max(max,Quaternion.Angle(q,r.transform.rotation)/dt);
                    if(r.wind>0)r.wind-=dt;
                    r.Animate(dt,i<30);
                    if(i>=30 && r.WalkWeight>.0001f)blend=(i-29)*dt;
                    if(i>=30 && i<91)attack=Mathf.Max(attack,Quaternion.Angle(rest,r.body.localRotation));
                    if(i>=120 && i<175)hit=Mathf.Max(hit,Quaternion.Angle(rest,r.body.localRotation));
                    if(r.Dead)drop=Mathf.Max(drop,Quaternion.Angle(rest,r.body.localRotation));
                    if(Outstretched(r))t++;inspected++;
                }
                csv.AppendLine(FormattableString.Invariant($"{r.kind},{max:F2},{attack:F2},{hit:F2},{drop:F2},{blend:F3},{inspected},{t}"));
                File.WriteAllText("Evidence/looks/actions.csv",csv.ToString());
                Check(max>0 && max<=321 && t==0 && r.Dead && attack>=6 && hit>=8 && drop>=65 && blend>=.1f && blend<=.25f,
                   "actions "+r.kind+" "+max+" "+attack+" "+hit+" "+drop+" "+blend);
                UnityEngine.Object.Destroy(r.gameObject);
            }
        }
    }
}
#endif
