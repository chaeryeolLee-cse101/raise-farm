using UnityEngine;
using static UnityEngine.Mathf;
namespace RaiseFarm.Forest
{
    public class Settler:MonoBehaviour
    {
        public Transform chest,armA,armB,legA,legB;
        public Vector3 from,to;
        public float delay;
        public static float FieldY(float x,float z)
        {
            float a=SmoothStep(0,1,(z-14)/28);
            float road=Exp(-.18f*Pow(x-Sin(z*.27f)*.95f,2));
            return .17f+.22f*Sin(.21f*x+.094f*z)+a*(1.5f*Sin(.11f*x+.127f*z)+2.08f*Sin(.206f*z-.079f*x)+1.6f)+.14f*(1-road);
        }
        public Transform elbowA,elbowB,kneeA,kneeB;
        float lastTime,floor;
        bool placed;

        public void Travel(float elapsed)
        {
            float t=Max(0,elapsed-delay);
            float seconds=6.51f;
            float walk=Clamp01(t/seconds);
            // Decelerate over the last metre without losing the arrival mark.
            const float tail=.14f;
            float end=Clamp01((1-walk)/tail);
            float k=walk<1-tail?walk/(1-tail*.5f):1-.5f*tail*end*end/(1-tail*.5f);
            float harvesting=SmoothStep(0,1,(walk-.91f)/.09f);
            float pace=Clamp01(t*4)*end;
            var route=to-from;
            var position=from+route*k;
            float scale=transform.localScale.y;
            float phase=route.magnitude*k*PI/(.825f*scale);
            float reach=Sin(t*3.1f+delay);
            float lean=(.79f+.176f*reach)*harvesting;
            float y=0;
            if(position.z>7)y=FieldY(position.x,position.z);
            else if(Physics.Raycast(new Vector3(position.x,1.05f,position.z),Vector3.down,out var info,2,1,QueryTriggerInteraction.Ignore))
                y=info.point.y;
            if(!placed)floor=y;
            floor=MoveTowards(floor,y,Max(0,elapsed-lastTime)*2.7f);
            lastTime=elapsed;placed=true;
            float bounce=.036f*Sin(phase)*Sin(phase)*pace;
            position.y=floor+scale*(bounce-.082f*pace-.126f*lean);
            float yaw=Atan2(route.x,route.z)*Rad2Deg;
            transform.SetPositionAndRotation(position,Quaternion.Euler(0,LerpAngle(yaw,96,harvesting),0));
            float sway=Cos(phase)*pace;
            chest.localRotation=Quaternion.Euler(5*pace+49*lean,-9*sway+8*harvesting*reach,3.8f*Sin(phase)*pace);
            void Leg(Transform thigh,Transform lower,float step,int dir)
            {
                // Solve hip and knee for the moving foot, with a flattened stance
                // and a shorter, lifted return arc.
                float offset=.365f*Asin(Sin(step))*(2/PI)*pace+.135f*dir*harvesting;
                float lift=Pow(Max(0,Cos(step)),1.47f)*.152f*pace;
                float down=.823f+bounce-.082f*pace-.126f*lean-lift;
                float bend=Acos(Clamp(Sqrt(offset*offset+down*down)/.83f,.01f,1))*Rad2Deg;
                thigh.localRotation=Quaternion.Euler(-Atan2(offset,down)*Rad2Deg-bend,0,dir*(2+5*harvesting));
                if(lower)lower.localRotation=Quaternion.Euler(bend*2,0,0);
            }
            Leg(legA,kneeA,phase,1);Leg(legB,kneeB,phase+PI,-1);
            float arms=Sin(phase)*pace;
            armA.localRotation=Quaternion.Euler(34*arms+11*pace-16*lean,0,7);
            armB.localRotation=Quaternion.Euler(-34*arms+11*pace+19*lean,0,-8);
            if(elbowA)elbowA.localRotation=Quaternion.Euler(-13-29*pace-23*harvesting*(1-reach),0,0);
            if(elbowB)elbowB.localRotation=Quaternion.Euler(-11-31*pace-32*harvesting,-9*harvesting,0);
        }
    }
}
