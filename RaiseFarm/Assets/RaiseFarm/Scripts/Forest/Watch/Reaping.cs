using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        static readonly int Sheaf=Shader.PropertyToID("_Sheaf");
        static readonly int SheafMotion=Shader.PropertyToID("_SheafMotion");
        readonly Renderer[] sheaves=new Renderer[9];
        MaterialPropertyBlock stems;
        int heldRow=-1;
        float lastSlice;
        internal bool GatheringStems=>heldRow>=0;
        internal Vector3 SheafGrip {get;private set;}
        internal float OpenPalm {get;private set;}

        void Bend(int row,Vector3 grip,float close,float height,float release,Vector3 lean)
        {
            if(!sheaves[row])sheaves[row]=plants[row].GetComponent<MeshRenderer>();
            var r=sheaves[row];
            stems??=new MaterialPropertyBlock();
            r.GetPropertyBlock(stems);
            stems.SetVector(Sheaf,new Vector4(grip.x,grip.y,grip.z,close));
            stems.SetVector(SheafMotion,new Vector4(lean.x,lean.z,height,release));
            r.SetPropertyBlock(stems);
        }
        internal void ReleaseStems()
        {
            if(heldRow<0)return;
            for(int i=0;i<sheaves.Length;i++){
                if(!sheaves[i])continue;
                Bend(i,default,0,0,0,default);
                sheaves[i]=null;
            }
            heldRow=-1;lastSlice=0;
        }

        // Draw the heads together above the cut, check the blade against the
        // stalks, then raise the sheaf in the left hand while the edge clears it.
        void Reap(float t)
        {
            int row=J.Row;
            if(heldRow!=row){ReleaseStems();heldRow=row;}
            bool hook=CurrentStroke==Stroke.Sweep;
            float reach=Ease(t,.01f,.32f);
            float grip=Ease(t,.09f,.372f);
            float through=.51f*Ease(t,.286f,.488f)+.49f*Ease(t,.522f,.696f);
            float loose=Ease(t,.486f,.645f);
            float lift=Ease(t,.586f,.838f);
            float tuck=Ease(t,.813f,1);
            var plant=plants[row];
            var anchor=plant.transform.position;
            float height=plant.sharedMesh.bounds.max.y*plant.transform.lossyScale.y;
            float handHeight=Clamp(.58f*height,.31f,.62f);
            var toward=Vector3.ProjectOnPlane(anchor-Eye.position,Vector3.up);
            var along=toward.sqrMagnitude>.01f?toward.normalized:transform.forward;
            var across=Vector3.Cross(Vector3.up,along);

            var bunch=anchor+Vector3.up*(handHeight-.065f)-along*Min(.246f,toward.magnitude*.33f)-across*.06f;
            var center=Eye.position+Vector3.ClampMagnitude(bunch-Eye.position,.992f);
            var raised=center+(-.173f*across+.112f*Vector3.up-.234f*along)*lift;
            var carry=Vector3.Lerp(raised,Eye.TransformPoint(-.34f,-.71f,.32f),tuck);
            SheafGrip=Vector3.Lerp(Eye.TransformPoint(-.395f,-.432f,.314f),carry,reach);
            OpenPalm=1-Ease(t,.158f,.358f);
            Bend(row,carry,grip,handHeight,loose,-across*(.14f+.29f*lift)-along*.12f);
            if(hook){
                int span=State.Craft.Width(TaskId.Reap);
                for(int i=0;i<J.Rules.Land;i++){
                    if(i==row || !InStroke(row,i,span) || State.farm.rows[i].Phase!=Phase.Ripe)continue;
                    var p=plants[i].transform.position;
                    float delay=Vector3.Dot(p-anchor,across)>0?-.082f:.081f;
                    float bend=Ease(t,.36f+delay,.79f+delay);
                    float h=Max(.26f,plants[i].sharedMesh.bounds.max.y*plants[i].transform.lossyScale.y*.51f);
                    Bend(i,p-across*.21f+Vector3.up*(h*.2f),bend,h,0,-across*.79f);
                }
            }

            // Blade coordinates are relative to the actual flint edge or the hook's belly.
            var edge=hook?new Vector3(-.174f,.387f,.013f):new Vector3(-.033f,.269f,0);
            float travel=hook?.69f:.46f;
            var cut=center-Vector3.up*.169f+across*((.5f-through)*travel);
            cut+=along*((hook?.049f:.023f)*Cos(through*PI))+.027f*Vector3.up*Sin(through*PI);
            var axis=Vector3.Lerp(-across,along,hook?.61f:.27f);
            var turn=Quaternion.AngleAxis((through-.5f)*(hook?41:26),Vector3.up)*Quaternion.LookRotation(Vector3.down,axis);
            turn=Quaternion.AngleAxis(hook?31:13,across)*turn;
            var palm=cut-turn*edge;
            var waiting=Eye.TransformPoint(.317f,-.405f,.414f);
            var start=Eye.rotation*Quaternion.Euler(39,-24,32);
            var gripPoint=Vector3.Lerp(waiting,palm,reach)+Eye.up*(.117f*Sin(PI*reach));
            turn=Quaternion.Slerp(start,turn,reach);
            float back=Ease(t,.675f,.987f);
            gripPoint=Vector3.Lerp(gripPoint,Eye.TransformPoint(.209f,-.46f,.393f),back);
            turn=Quaternion.Slerp(turn,Eye.rotation*Quaternion.Euler(54,-31,46),back);
            J.hoe.SetPositionAndRotation(gripPoint-turn*cultivator.localPosition,turn);
            if(lastSlice<.48f && t>=.48f){
                PlaySignal(FarmCue.Slice);
                J.Chaff(cut,across,along);
            }
            lastSlice=t;
        }
    }
}
