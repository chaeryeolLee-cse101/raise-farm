using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class Journey
    {
        static readonly int FingerMark=Shader.PropertyToID("_Furrow");
        static readonly int FingerStroke=Shader.PropertyToID("_FingerStroke");
        int disturbed=-1;
        Vector3 lean,leanSpeed;
        internal Vector3 contactPoint;
        internal float contactWeight,dirt;
        Quaternion rakeAngle;
        float rakeCurl;
        internal HandRake handRake;
        internal float scoop;
        float carriedSoil;
        int lastBeat=-1;

        // Work time is owned by the plan. The beats only drive the visible and
        // audible response, never the row's gameplay state.
        internal void DibbleTrace(Vector3 p,Vector3 right,float pressure,float push)
        {
            p-=right*.041f;
            Shader.SetGlobalVector(FingerMark,new Vector4(p.x,p.y,p.z,pressure));
            Shader.SetGlobalVector(FingerStroke,new Vector4(right.x,right.z,push,pressure*push));
        }
        void Earthwork(float dt)
        {
            bool digging=working && Task==TaskId.Dig && Equipped==Implement.Hand &&
                         Row>=0 && Time.time>=lockUntil && !Player.Guided && !axe.Grip.Held;
            if(disturbed>=0 && (disturbed!=Row || Task!=TaskId.Dig || Equipped!=Implement.Hand))
                FinishScratch();

            var eye=Player.Eye.transform;
            Vector3 leanTo=Vector3.zero;
            if(digging && Player.Bob)
                leanTo=Vector3.ClampMagnitude((Target-eye.position)*.39f,.74f);
            lean=Vector3.SmoothDamp(lean,leanTo,ref leanSpeed,digging?.18f:.24f,3.5f,dt);
            if(lean.sqrMagnitude>.000001f)
            {
                var offset=lean;
                if(Physics.SphereCast(eye.position,.11f,lean.normalized,out var hit,lean.magnitude,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.collider!=Player.Body)
                    offset=lean.normalized*Max(0,hit.distance-.03f);
                eye.position+=offset;
            }

            if(!digging)
            {
                contactWeight=MoveTowards(contactWeight,0,dt*3.7f);
                scoop=MoveTowards(scoop,0,dt*4);
                carriedSoil=0;
                gathering.ReleaseSoil(Player.transform.right*.15f);
                if(Reaching || Equipped!=Implement.Hand || axe.Grip.Held)contactWeight=0;
                if(contactWeight>0)contactPoint+=Vector3.up*(dt*.38f);
                if(!watch || !watch.State.Round || !working || Task!=TaskId.Dig || watch.CurrentStroke!=Stroke.Dibble || Progress<=0)
                    Shader.SetGlobalVector(FingerMark,Vector4.zero);
                dirt=MoveTowards(dirt,0,dt*(WaterLeft>0?3:.32f));
                return;
            }

            float duration=Max(.05f,plan.Duration(Implement.Hand));
            int strokes=Clamp(RoundToInt(duration/1.04f),1,8);
            float before=(job==Row?work:0)/duration*strokes;
            float after=Min(strokes-.00001f,before+dt*strokes/duration);
            int beat=FloorToInt(after);
            float at=after-beat;
            float delay=.061f*Sin(beat*2.18f);
            float Shift(float p)=>p+delay*Sin(PI*p);
            at=Shift(at);
            // Advance with fingers spread, plant them, drag towards the player,
            // turn the wrist to spill the soil sideways and open on the way back.
            float Ease(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,at));
            float draw=Ease(.30f,.66f);
            float press=Ease(.12f,.29f)*(1-Ease(.57f,.72f));
            float lane=Sin(beat*2.38f+1.2f);
            var soil=beds[Row].transform.position;
            var right=Player.transform.right;
            var away=Player.transform.forward;
            float ground=.048f+.031f*after/strokes;
            handRake?.Seek(at);
            // Preserve the stroke arc but take narrower bites as the hole deepens.
            float sweep=Ease(.02f,.26f)*(1-Ease(.80f,1));
            float lift=Ease(.55f,.75f)*(1-Ease(.81f,.99f));
            var pad=handRake!=null?handRake.Pad:
                new Vector3(.13f*draw*(1-Ease(.75f,1)),.12f*(1-press),.11f-.24f*draw*(1-Ease(.75f,1)));
            float bite=Sin(beat*1.48f-.85f);
            float reach=1-.17f*after/strokes+.16f*bite*sweep;
            float lateral=pad.x+.077f*lane*press+.027f*lane*lift;
            contactPoint=soil+right*lateral+away*(pad.z*reach+.031f*lane*press)+
                         Vector3.up*(ground+pad.y*(1+.23f*bite*sweep));
            rakeAngle=Player.transform.rotation*Quaternion.Euler(6*bite*press,10*lane*press,8*lane*lift+6*bite*sweep)*
                      (handRake!=null?handRake.Palm:Quaternion.Euler(5,-26,8));
            rakeCurl=.09f+.44f*draw*(1-Ease(.72f,.89f));
            contactWeight=Min(MoveTowards(contactWeight,1,dt*4.8f),SmoothStep(0,1,(strokes-after)/.21f));
            scoop=lift*(.86f+.14f*bite);
            carriedSoil=at<.781f?Ease(.36f,.63f)*contactWeight:0;
            if(beat!=lastBeat || carriedSoil==0)
                gathering.ReleaseSoil(right*(.54f+.17f*lane)-away*.23f+Vector3.up*.31f);
            lastBeat=beat;

            float cut=beat+Ease(.32f,.76f);
            if(cut>.01f)
            {
                disturbed=Row;
                var hole=beds[Row].hollow;
                if(!hole.activeSelf)hole.SetActive(true);
                float size=Sqrt(cut/strokes);
                hole.transform.localScale=new Vector3(size,.55f+.45f*size,size);
            }
            dirt=Max(dirt,press);
            Shader.SetGlobalVector(FingerMark,new Vector4(contactPoint.x,ground,contactPoint.z,press));
            Shader.SetGlobalVector(FingerStroke,new Vector4(right.x,right.z,draw,press*draw));
            bool Passed(float f)=>at>=f && (before<beat || Shift(before-beat)<f);
            if(Passed(.268f))sound.Play(Sound.Scrape);
            if(Passed(.406f) || Passed(.56f))
                gathering.Rake(contactPoint,right*(.34f+.12f*lane)-away*.63f,draw);
        }

        internal void CupSoil(Transform eye,Vector3 hollow)
        {
            if(carriedSoil<.018f || contactWeight<.8f)return;
            // Match the hand in screen space, but release the soil at bed depth.
            float dist=Vector3.Distance(contactPoint,eye.position);
            var center=eye.position+(hollow-eye.position).normalized*dist;
            var point=Vector3.Lerp(contactPoint,center,SmoothStep(.53f,1,carriedSoil));
            point.y=Max(point.y,.058f);
            gathering.CupSoil(point,carriedSoil,lastBeat);
        }

        void FinishScratch()
        {
            if(disturbed<0)return;
            if(!beds[disturbed]){disturbed=-1;return;}
            var hole=beds[disturbed].hollow;
            hole.transform.localScale=Vector3.one;
            hole.SetActive(Rules.rows[disturbed].Phase==Phase.Hollow || Rules.rows[disturbed].Phase==Phase.Seeds);
            disturbed=-1;
        }

        void EndEarthwork()
        {
            gathering?.HideSoil();
            FinishScratch();
            Shader.SetGlobalVector(FingerMark,Vector4.zero);
        }
    }
}
