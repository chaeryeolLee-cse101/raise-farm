using UnityEngine;
using System.Collections.Generic;

namespace RaiseFarm.Forest
{
    public sealed partial class Journey
    {
        public ForestTree[] grove;
        public Transform[] supplies,beams;
        public List<Produce> Timber {get;}=new();
        public int Wood {get;private set;}
        public Transform stack;
        partial void BeginTools();
        partial void ToolTarget(ref Vector3 point,ref string label);
        partial void ToolAction(bool use,bool press,float dt);
        partial void ToolPose(float dt);
        partial void OnMilestone()
        {
            if(Task==TaskId.Collect && !Book.Knows(Wanted))
                Say(Unlocked==0?"여기 나무만 없으면 더 심을 수 있을 텐데.":"한 번에 더 넓게 팔 수 없을까?",5);
            if(Chopping)NextTree();
            BeginTools();
        }
        void NextTree()
        {
            var t=grove[Task==TaskId.Reveal?6:Done];
            var pos=t.transform.position;
            axe.Prepare(t,Task==TaskId.Reveal?pos:beds[Rules.Land].transform.position);
            foreach(var b in beams)b.position=pos;
        }
        void StackWood()
        {
            foreach(var item in Timber)
            {
                if(!item || axe.Grip.Held==item)continue;
                if(item.Type==Kind.Log)Wood++;
                Destroy(item.gameObject);
            }
            Timber.Clear();
            stack.gameObject.SetActive(true);
            stack.localScale=new(1,Mathf.Clamp(Wood/12f,.35f,1),1);
        }
        partial void ExtraTarget(ref Vector3 point,ref string label)
        {
            if(LookingForParts)
            {
                var next=MissingPart();
                if(next!=null)point=next.Center;
            }
            else if(Task==TaskId.Craft)
            {
                point=fire.position;label=Unlocked==0?"E  돌도끼 묶기":"E  돌괭이 묶기";
            }
            else if(Chopping)
            {
                point=axe.tree.Hinge;
                label=axe.TooLarge?"이 큰 나무는 더 좋은 도끼가 필요해.":!axe.InReach?"줄기에 조금 더 가까이 가세요":
                    !axe.Aimed?"표시된 줄기를 바라보세요":"왼쪽 길게  돌도끼로 베기    "+axe.State.Cuts+" / "+axe.tool.cuts;
            }
            else ToolTarget(ref point,ref label);
        }
        partial void ExtraAction(bool use,bool press,float dt)
        {
            if(Task==TaskId.Craft && press && Book.TryCraft(Wanted))
            {
                Unlocked=Unlocked==0?1:3; sound.Play(Sound.Pull);
                Say(Unlocked==1?"돌도끼가 생겼다. 표시된 나무부터 베자.":"이제 한 번에 세 칸을 갈 수 있겠어.");
                Advance();
            }
            else ToolAction(use,press,dt);
        }
        static readonly int Sky=Shader.PropertyToID("_ClearedLand");
        void OnDestroy(){if(bell)Destroy(bell);Shader.SetGlobalFloat(Sky,0);Shader.SetGlobalFloat(OpenPlots,0);Shader.SetGlobalVector("_GuideAt",Vector4.zero);}
        partial void AnimateExtra(float dt)
        {
            if(!Chopping && Timber.Count>0 && !axe.Grip.Held && !Ending && Time.time-axe.LandTime>9)StackWood();
            if(Chopping && axe.State.Open && !Player.Guided && Time.time-axe.LandTime>1.2f)
            {
                if(Task==TaskId.Fell)
                {
                    beds[Rules.Land++].transform.parent.gameObject.SetActive(true);
                    Shader.SetGlobalFloat(Sky,(Rules.Land-3)/6f);
                    Say("햇빛이 든다. 내 땅이 "+Rules.Land+"칸이 됐어.");
                }
                if(Task==TaskId.Reveal || Done+1<Goal.amount)StackWood();
                Advance();
                if(Task==TaskId.Fell)NextTree();
            }
            ToolPose(dt);
        }
    }
}