using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class Journey
    {
        public Transform sleeve,rod,honing,dibble,hoe,wildSample,selectedSample,seedTray;
        float impulse,windup,drive;
        Vector3 contactOffset;
        bool working;

        // A hoe finishes one row per hold. The two lighter cuts are visual
        // feedback only. Only the last cut changes the field and the inventory.
        void Rake(float dt)
        {
            float duration=plan.Duration(Implement.Hoe);
            int beat=FloorToInt(work*3/duration);
            if(beat>=2 || FloorToInt((work+dt)*3/duration)==beat)return;
            impulse=.32f;
            gathering.Soil(beds[Row].transform.position+Player.transform.right*(beat==0?-.25f:.19f),8);
            sound.Play(Sound.Hoe);
        }
        partial void FinaleStart();
        partial void FinaleTick(float dt);
        partial void BeginTools()
        {
            if(Task==TaskId.Dig && Rules.Land>3 && Goal.tool==Implement.Hand)
                Say("이렇게 넓은 땅을 손으로 다 팔 수 있을까?");
            if(Task==TaskId.Branch && !Book.Knows(RecipeKey.Dibble))Say("매번 손으로 파려니 힘드네.",5);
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
            if(Task==TaskId.Sharpen && use && Hold(dt,2.12f))
            {
                gathering.Soil(honing.position+Vector3.up*.3f,7);sound.Play(Sound.Hoe);Advance();
            }
            if(Task==TaskId.Temper && use && Hold(dt,1.65f) && Book.TryCraft(RecipeKey.Dibble))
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
        public void FollowWrist(Transform grip)
        {
            var wrist=grip.TransformPoint(.071f,.114f,-.017f);
            var arm=Player.Eye.transform.TransformPoint(.35f,-.34f,.019f)-wrist;
            if(!sleeve.gameObject.activeSelf)sleeve.gameObject.SetActive(true);
            sleeve.SetPositionAndRotation(wrist,Quaternion.LookRotation(arm));
            float size=grip.lossyScale.x<.5f?.84f:1;
            sleeve.localScale=new(size,size,arm.magnitude);
        }
        partial void ToolPose(float dt)
        {
            FinaleTick(dt);
            bool making=Task==TaskId.Sharpen || Task==TaskId.Temper;
            bool stick=Equipped==Implement.Stick || making;
            bool show=!Reaching && (stick || Equipped==Implement.Hoe);
            if(hoe)hoe.gameObject.SetActive(!stick && show && !axe.Grip.Held && !Ending);
            dibble.gameObject.SetActive(stick && show && !axe.Grip.Held && !Ending);
            bool useArm=(show || Equipped==Implement.Axe) && !Reaching && !Ending && !axe.Grip.Held;
            if(sleeve.gameObject.activeSelf!=useArm)sleeve.gameObject.SetActive(useArm);
            if(!show || Ending){windup=drive=impulse=0;return;}
            var t=stick?dibble:hoe;
            if(!t)return;
            float p=working?Progress:0;
            float lane=0;
            if(!stick && !making)
            {
                float stroke=p*3;
                lane=stroke<1?-.088f:stroke<2?.075f:0;
                p=Repeat(stroke,1);
            }
            // Prepare slowly. Carry the blade through the reticle at the same
            // instant the soil changes, then pull it loose on a lower path.
            float follow=impulse/.32f;
            float sink=SmoothStep(0,1,follow);
            windup=Lerp(windup,SmoothStep(0,1,p/.67f),1-Exp(-20*dt));
            float hit=SmoothStep(0,1,InverseLerp(.67f,.966f,p));
            drive=impulse>0?sink:Lerp(drive,hit,1-Exp(-36*dt));
            float free=1-Max(windup,drive);
            var pos=stick?new Vector3(.182f,-.163f,.401f):new Vector3(.197f,-.272f,.438f);
            var turn=stick?Quaternion.Euler(-19,-27,0):Quaternion.Euler(39,-3,-19);
            if(making)
            {
                pos=new(.10f,-.143f,.308f+.055f*Sin(28*p));
                turn=Quaternion.Euler(Task==TaskId.Temper?11:19-6*Sin(28*p),-21,-5);
            }
            else
            {
                float up=windup*(1-drive);
                pos+=new Vector3(.021f,.126f,-.027f)*up;
                turn=Quaternion.Slerp(turn,stick?Quaternion.Euler(-28,-12,-8):Quaternion.Euler(17,-21,-28),up);
                turn=Quaternion.Slerp(turn,stick?Quaternion.Euler(-1,-9,4):Quaternion.Euler(26,-17,6),drive);
                var edge=stick?new Vector3(0,0,.567f):new Vector3(0,.254f,.355f);
                var aim=Player.Eye.transform.InverseTransformPoint(Target);
                if(impulse<=0)
                    contactOffset=Vector3.ClampMagnitude(new Vector3(aim.x,aim.y,0)*(.73f/Max(aim.z,.3f)),.13f)+Vector3.right*lane;
                var offset=contactOffset;
                var goal=offset+Vector3.forward*(stick?.88f:.906f)-turn*edge;
                pos=Vector3.Lerp(pos,goal,drive);
                float kick=(1-follow)*PI;
                pos+=new Vector3(-.036f,-.051f,-.089f)*Sin(kick);
                turn*=Quaternion.Euler(6*Sin(kick),-8*Sin(kick),4*Sin(kick*2));
                pos+=Player.Sway*(.76f*free)-Vector3.up*(.39f*DrawDrop+.042f*free*Player.Running);
                turn=Quaternion.Slerp(Quaternion.identity,Player.Wrist,free*.72f)*turn;
            }
            t.SetLocalPositionAndRotation(pos,turn);
            FollowWrist(t.Find("Fingers"));
            if(impulse>0)
            {
                var eye=Player.Eye.transform;
                if(!Player.enabled)eye.localPosition=Vector3.up*1.56f;
                eye.localPosition+=Vector3.up*Sin((.32f-impulse)*53)*impulse*(stick?.055f:.098f);
                impulse=Max(0,impulse-dt);
            }
        }
    }
}