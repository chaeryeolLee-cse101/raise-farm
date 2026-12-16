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
        public void Travel(float elapsed)
        {
            float t=Max(0,elapsed-delay);
            float phase=t*9,walk=Clamp01(t/6.51f),stop=SmoothStep(0,1,(walk-.88f)*9);
            float foot=Sin(phase)*(1-stop);
            Vector3 position=Vector3.Lerp(from,to,walk);
            float lean=(.78f+.21f*Sin(3*t))*stop;
            position.y+=.045f*Abs(foot);
            if(position.z>7)position.y=FieldY(position.x,position.z)+.045f*Abs(foot);
            else if(Physics.Raycast(new Vector3(position.x,4.1f,position.z),Vector3.down,out var info,6,1,QueryTriggerInteraction.Ignore))
                position.y=info.point.y+.045f*Abs(foot);
            transform.SetPositionAndRotation(position,Quaternion.Euler(0,Lerp(178,96,stop),0));
            chest.localRotation=Quaternion.Euler(53*lean,0,0);
            legA.localRotation=Quaternion.Euler(28*foot,0,0);
            legB.localRotation=Quaternion.Euler(-28*foot,0,0);
            armA.localRotation=Quaternion.Euler(-31*foot-77*lean,0,5);
            armB.localRotation=Quaternion.Euler(31*foot-31*lean,0,-4);
        }
    }
}