using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class Journey
    {
        public Transform sleeve,rod,honing,dibble,hoe,wildSample,selectedSample,seedTray;
        float impulse;
        partial void FinaleStart();
        partial void FinaleTick(float dt);
        partial void BeginTools()
        {
            if(Task==TaskId.Dig && Rules.Land>3 && Goal.tool==Implement.Hand)
                Say("이렇게 넓은 땅을 손으로 다 팔 수 있을까?");
            if(Task==TaskId.Branch)Say("더 편한 방법이 없을까? 곧은 가지로 땅을 찔러 보자.",5);
            if(Task==TaskId.Temper)Say("뾰족해진 끝을 불에 그을려 굳히자.");
            if(Task==TaskId.Select)
            {
                seedTray.gameObject.SetActive(true);
                Say("굵은 씨는 이삭이 더 커지고 낟알이 덜 흩어져.",6);
            }
            if(Task==TaskId.Sow && Rules.Grade>0)Say("굵은 씨로 심자. 이삭 한 개에 "+(plan.harvest+Rules.Grade*2)+"알씩 거둘 수 있어.");
            if(Task==TaskId.Reap && Rules.Grade>0)Say("이삭이 더 커졌어. 야생 조와 비교해 보자.");
            FinaleStart();
        }
        partial void ToolTarget(ref Vector3 point,ref string label)
        {
            if(Task==TaskId.Branch){point=rod.position;label="E  장작 옆 곧은 가지 줍기";}
            if(Task==TaskId.Sharpen){point=honing.position+Vector3.up*.2f;label="왼쪽 길게  바위에 끝 갈기";}
            if(Task==TaskId.Temper){point=fire.position;label="왼쪽 길게  불에 끝 굳히기";}
            if(Task==TaskId.Select)
            {
                point=seedTray.position+Vector3.up*.11f;
                label="E  황금빛 굵은 씨 고르기   ·   수확량 +2알   흩어짐 −1알";
            }
        }
        partial void ToolAction(bool use,bool press,float dt)
        {
            if(Task==TaskId.Branch && press)
            {
                rod.gameObject.SetActive(false);sound.Play(Sound.Lift);Advance();
            }
            if(Task==TaskId.Sharpen && use && Hold(dt,2.12f))
            {
                gathering.Soil(honing.position+Vector3.up*.3f,7);sound.Play(Sound.Hoe);Advance();
            }
            if(Task==TaskId.Temper && use && Hold(dt,1.65f))
            {
                Unlocked=2;Say("뒤지개가 완성됐다. 한 번에 푹 찔러 보자.");
                sound.Play(Sound.Pull);Advance();
            }
            if(Task==TaskId.Select && press && Rules.Choose())
            {
                selectedSample.localScale=Vector3.one*(.57f+.18f*Rules.Grade);
                sound.Play(Sound.Seeds);
                Say("굵은 씨를 "+Rules.Grade+"번째로 골랐다. 야생 조보다 더 커졌네.");
                Advance();
            }
        }
        partial void ToolPose(float dt)
        {
            FinaleTick(dt);
            bool making=Task==TaskId.Sharpen || Task==TaskId.Temper;
            bool stick=Equipped==Implement.Stick || making;
            bool show=stick || Equipped==Implement.Hoe;
            if(hoe)hoe.gameObject.SetActive(!stick && show && !axe.Grip.Held && !Ending);
            dibble.gameObject.SetActive(stick && !axe.Grip.Held && !Ending);
            sleeve.gameObject.SetActive(show && !Ending && !axe.Grip.Held);
            if(!show || Ending)return;
            var t=stick?dibble:hoe;
            if(!t)return;
            float p=Progress;
            float lift=SmoothStep(0,1,Min(1,p*2));
            float thrust=SmoothStep(0,1,InverseLerp(.66f,.98f,p));
            float idle=.009f*Sin(Player.Phase)*Player.Pace;
            Vector3 pos=new(.158f+idle,-.154f+idle,.303f);
            float pitch=21+lift*18-43*thrust;
            if(making)
            {
                pos.x-=.058f;pos.z+=.055f*Sin(28*p);
                pitch=Task==TaskId.Temper?-11:-19+6*Sin(28*p);
            }
            else
            {
                pos+=new Vector3(-.125f*thrust,.155f*lift-.117f*thrust,.138f*thrust);
                if(!stick)
                {
                    pitch=-48+28*lift-38*thrust;
                    pos+=new Vector3(.047f,-.137f*lift,.064f);
                }
            }
            t.SetLocalPositionAndRotation(pos,Quaternion.Euler(-pitch,stick?-21:-19,stick?-5:6-20*lift));
            var wrist=t.Find("Fingers").TransformPoint(.058f,.128f,-.006f);
            var arm=Player.Eye.transform.TransformPoint(.37f,-.39f,.028f)-wrist;
            sleeve.SetPositionAndRotation(wrist,Quaternion.LookRotation(arm));
            sleeve.localScale=new(1,1,arm.magnitude);
            if(impulse>0)
            {
                var eye=Player.Eye.transform;
                if(!Player.enabled)eye.localPosition=Vector3.up*1.56f;
                eye.localPosition+=Vector3.up*Sin((.32f-impulse)*53)*impulse*(stick?.076f:.21f);
                impulse=Max(0,impulse-dt);
            }
        }
    }
}