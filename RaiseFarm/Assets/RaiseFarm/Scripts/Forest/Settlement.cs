using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class Journey
    {
        public Transform horizon,smoke;
        public GameObject[] curtains,homes;
        public Settler[] family;
        public Transform[] puffs;
        float arrival;
        Vector3 startEye;
        Quaternion startLook;
        bool revealed;
        public string Comparison=>"첫날   3칸 · "+Rules.FirstDay+"알       큰 수확   "+Rules.Land+"칸 · "+Rules.Harvested+"알";
        partial void FinaleStart()
        {
            if(Task==TaskId.Collect && Unlocked==2)
            {
                for(int i=3;i<6;i++)supplies[i].gameObject.SetActive(true);
                Say("세 칸씩 팔 수 있다면… 납작한 돌을 자루에 묶어 보자.",5);
            }
            if(Task==TaskId.Reveal)Say("나무 사이로 빛이 새어 나와. 저 너머엔 뭐가 있을까?",6);
            if(Task!=TaskId.Arrival)return;
            arrival=Time.time;
            Player.Guided=true;
            startEye=Player.Eye.transform.position;
            startLook=Player.Eye.transform.rotation;
            Say("연기를 보고 누군가 오고 있어.",4);
            foreach(var actor in family)actor.gameObject.SetActive(true);
        }
        void Sunrise()
        {
            revealed=true;
            horizon.gameObject.SetActive(true);
            foreach(var item in curtains)item.SetActive(false);
            Shader.SetGlobalFloat(Sky,1.62f);
            Player.Eye.backgroundColor=new Color(.79f,.847f,.83f);
            sound.Play(Sound.Pull);
        }
        partial void FinaleTick(float dt)
        {
            if(Task==TaskId.Reveal && axe.Angle>54 && !revealed)Sunrise();
            if(!Ending || !revealed)return;
            float t=Time.time-arrival;
            foreach(var actor in family) actor.Travel(t);
            for(int k=0;k<homes.Length;k++)
            {
                float u=Clamp01((t-7.4f-k*1.17f)/.91f);
                if(u<=0)continue;
                if(!homes[k].activeSelf)
                {
                    homes[k].SetActive(true);
                    Wood=Mathf.Max(0,Wood-9);
                    stack.localScale=new(1,Mathf.Max(.12f,Wood/12f),1);
                    stack.gameObject.SetActive(Wood>0);
                    sound.Play(Sound.Hoe);
                }
                homes[k].transform.localScale=Vector3.one*(SmoothStep(.01f,.84f,u));
            }
            if(t>14.4f && Task==TaskId.Arrival){Advance();}
        }
        void LateUpdate()
        {
            for(int i=0;i<puffs.Length;i++)
            {
                float a=(Time.time*.26f+i*.127f)%1;
                puffs[i].localPosition=new Vector3(.57f*a+.066f*Sin(a*9+i),.63f+3.76f*a,a*.54f);
                puffs[i].localScale=Vector3.one*(.19f+.51f*a)*Sin(PI*a);
            }
            if(!Ending || !revealed)return;
            float t=Time.time-arrival;
            var eye=Player.Eye.transform;
            float track=SmoothStep(0,1,(t-.15f)/2.73f);
            float turn=SmoothStep(0,1,(t-2.9f)/4.55f);
            float rise=SmoothStep(0,1,(t-7.3f)/6.72f);
            var close=Vector3.Lerp(new Vector3(-.59f,2.35f,3.1f),new Vector3(-1.9f,1.91f,-1.75f),turn);
            var place=Vector3.Lerp(close,new Vector3(-.19f,6.55f,-8.18f),rise);
            var focus=Vector3.Lerp(new Vector3(.8f,2.49f,12),new Vector3(2.14f,1.26f,2.85f),turn);
            focus=Vector3.Lerp(focus,new Vector3(-.19f,2.64f,4.83f),rise);
            eye.SetPositionAndRotation(Vector3.Lerp(startEye,place,track),Quaternion.Slerp(startLook,Quaternion.LookRotation(focus-place),track));
            Player.Eye.fieldOfView=Lerp(69,66,rise);
        }
    }
}