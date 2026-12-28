using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class AxeLesson
    {
        internal static readonly Vector3 Handle=new(-.018f,.133f,.0056f);
        internal static readonly Vector3 Edge=new(-.033f,.449f,.292f);
        const float Contact=.51f;
        bool FreeCut=>journey && journey.watch && journey.watch.State?.Round==true;
        readonly Dictionary<ForestTree,Clearing> cuts=new();
        readonly List<BarkCut> scars=new();
        static readonly int Bites=Shader.PropertyToID("_BarkCuts");
        readonly Vector4[] marks=new Vector4[4];
        MaterialPropertyBlock grain;
        bool bit;
        float depth,contactDepth;
        internal float BarkDistance {get;private set;}

        // Contact queries use the visible bark. These scene meshes are excluded
        // from ordinary casts and physics contacts, so branches can't trap a walker.
        readonly Dictionary<ForestTree,MeshCollider[]> bark=new();
        internal ForestTree SightTrunk(float reach,out RaycastHit surface)
        {
            var w=journey.watch;
            var ray=new Ray(w.Eye.position,w.Eye.forward);
            surface=default;
            ForestTree nearest=null;
            for(int i=journey.Rules.Land-3;i<journey.beds.Length-3;i++){
                var elm=journey.grove[i];
                if(!elm.standing.enabled || !elm.gameObject.activeInHierarchy)continue;
                if(!bark.TryGetValue(elm,out var hulls)){
                    hulls=elm.GetComponentsInChildren<MeshCollider>();
                    bark.Add(elm,hulls);
                }
                foreach(var hull in hulls){
                    if(!hull.Raycast(ray,out var entry,reach))continue;
                    var local=entry.point-elm.transform.position;
                    if(local.y>2.1f || local.y<.16f || local.x*local.x+local.z*local.z>.55f*.55f)continue;
                    reach=entry.distance;surface=entry;nearest=elm;
                }
            }
            if(!nearest || w.CastScenery(ray.origin,surface.point,0,out _,ignoreTree:nearest))return null;
            return nearest;
        }

        Clearing ProgressOf(ForestTree elm)
        {
            if(!cuts.TryGetValue(elm,out var progress))cuts.Add(elm,progress=new Clearing());
            return progress;
        }
        bool DrawBack()
        {
            if(!journey.watch.Axing || Busy || Grip.Held || Player.Guided || journey.Reaching)return false;
            swing=0;hit=bit=false;
            fx.Play(0,.54f);
            return true;
        }
        internal void Chop(float dt,bool use)
        {
            var elm=SightTrunk(tool.reach,out var surface);
            Aimed=elm;
            BarkDistance=elm?surface.distance:0;
            TooLarge=elm && elm.diameter>tool.maxDiameter;
            if(elm){
                tree=elm;
                State=ProgressOf(elm);
            }
            if(use && swing<0)DrawBack();
            if(swing<0)return;
            // Track depth, never yaw or pitch. Releasing the button finishes a single cut.
            float reach=elm?Min(surface.distance,1.15f):.98f;
            depth=MoveTowards(depth,reach,dt*3.6f);
            swing+=dt/tool.swingTime;
            if(!hit && swing>=Contact){
                hit=true;contactDepth=elm?reach:depth;
                if(elm && !TooLarge && !journey.watch.State.Dark && !Grip.Held){
                    bit=true;
                    Direction=surface.normal;
                    lastProgress=Time.time;
                    State.Strike(tool.cuts);
                    fx.Hit(surface.point,Direction,State.Cuts,journey.watch);
                    if(State.Fell){
                        State.Landed();LandTime=Time.time;
                        Aimed=false;
                        journey.ClearPlot(elm);
                        fx.Play(2,.54f);
                    }else Mark(elm,surface.point);
                }
            }
            if(swing>=1)swing=-1;
        }

        // Store cuts in world space, so moving to the opposite side doesn't
        // drag the old wound around the trunk. Overlapping cuts expose more wood.
        void Mark(ForestTree elm,Vector3 point)
        {
            int id=journey.TreeId(elm);
            scars.Add(new BarkCut{tree=id,point=point});
            System.Array.Clear(marks,0,marks.Length);
            int count=0;
            foreach(var cut in scars){
                if(cut.tree!=id)continue;
                int i=0;
                for(;i<count;i++){
                    var d=(Vector3)marks[i]-cut.point;
                    if(Abs(d.y)<.06f && d.sqrMagnitude<.016f)break;
                }
                if(i==count){
                    if(count==marks.Length)i=count-1;
                    else count++;
                }
                var p=marks[i].w>0?Vector3.Lerp(marks[i],cut.point,.3f):cut.point;
                marks[i]=new(p.x,p.y,p.z,marks[i].w+1);
            }
            grain??=new MaterialPropertyBlock();
            foreach(var r in elm.GetComponentsInChildren<MeshRenderer>()){
                if(!r.sharedMaterial || !r.sharedMaterial.HasProperty("_Kind") || r.sharedMaterial.GetFloat("_Kind")!=2)continue;
                r.GetPropertyBlock(grain);
                grain.SetVectorArray(Bites,marks);
                r.SetPropertyBlock(grain);
            }
        }
        internal BarkCut[] SaveCuts()=>scars.FindAll(c=>journey.Standing(c.tree)).ToArray();
        internal void RecallCuts(BarkCut[] saved)
        {
            if(saved==null)return;
            foreach(var cut in saved){
                var elm=journey.Standing(cut.tree);
                if(!elm || ProgressOf(elm).Cuts+1>=tool.cuts)continue;
                ProgressOf(elm).Strike(tool.cuts);
                Mark(elm,cut.point);
            }
        }

        void FreePose()
        {
            bool show=journey.Equipped==Implement.Axe && !Grip.Held && !journey.Reaching && !journey.Ending;
            if(axe.gameObject.activeSelf!=show)axe.gameObject.SetActive(show);
            if(!show)return;
            float t=Max(swing,0);
            float wind=SmoothStep(0,1,t/.274f);
            float drive=SmoothStep(0,1,(t-.274f)/(Contact-.274f));
            float follow=SmoothStep(0,1,(t-Contact)/.172f);
            float returnAt=bit?.606f:.68f;
            float settle=SmoothStep(0,1,(t-returnAt)/(1-returnAt));
            float kick=bit?Sin(Clamp01((t-Contact)/.125f)*PI):0;
            var rest=new Vector3(.268f,-.212f-.033f*Player.Running-.31f*journey.DrawDrop,.511f)+Player.Sway*.83f;
            var idle=Player.Wrist*Quaternion.Euler(8,-32,-15);
            var hand=Vector3.Lerp(rest,new(.327f,.024f,.386f),wind);
            var turn=Quaternion.Slerp(idle,Quaternion.Euler(-17,7,-26),wind);
            // At arm's length, strike straight in. Up close, present the
            // blade from the side so the handle stays in front of the eye.
            float reach=hit?contactDepth:depth;
            float tight=1-SmoothStep(0,1,InverseLerp(.288f,.695f,reach));
            var blow=Quaternion.Euler(30-15*tight,-21-51*tight,6);
            var edge=blow*Vector3.Scale(Edge-Handle,axe.localScale);
            var at=new Vector3(0,0,reach)-edge;
            hand=Vector3.Lerp(hand,at,drive);
            turn=Quaternion.Slerp(turn,blow,drive);
            if(bit){
                hand+=new Vector3(.009f,.009f,-.036f)*kick;
                turn*=Quaternion.Euler(-5*kick,2*kick,0);
            }else{
                hand=Vector3.Lerp(hand,new(-.108f,-.264f,.478f),follow);
                turn=Quaternion.Slerp(turn,Quaternion.Euler(48,-61,29),follow);
            }
            hand=Vector3.Lerp(hand,rest,settle);
            turn=Quaternion.Slerp(turn,idle,settle);
            axe.SetLocalPositionAndRotation(hand-turn*Vector3.Scale(Handle,axe.localScale),turn);
            if(grasp)journey.FollowWrist(grasp);
        }
    }
}
