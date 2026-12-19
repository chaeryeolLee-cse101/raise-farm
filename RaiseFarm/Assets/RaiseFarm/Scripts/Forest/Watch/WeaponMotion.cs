using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    // Camera-space grip paths. Each stroke has a loaded shoulder, a quick
    // pass through contact and a separate, lower return arc.
    internal static class WeaponMotion
    {
        internal const float Contact=.44f, Release=.465f;

        readonly struct Key
        {
            internal readonly float t;
            internal readonly Vector3 hand,angles;
            internal Key(float time,float x,float y,float z,float pitch,float yaw,float roll)
            {
                t=time;hand=new(x,y,z);angles=new(pitch,yaw,roll);
            }
        }

        static readonly Key[] chop={
            new(0,.198f,-.238f,.453f, 13,-36,-21),
            new(.16f,.275f,-.143f,.352f, -7,-50,-30),
            new(.252f,.304f,-.033f,.364f, -16,-42,-33),
            new(.32f,.274f,-.006f,.417f, -1,-31,-31),
            new(.44f,.145f,-.052f,.566f, 47,-26,-2),
            new(.568f,-.067f,-.149f,.587f, 73,-30,26),
            new(.68f,-.092f,-.208f,.541f, 71,-38,30),
            new(.82f,.066f,-.271f,.446f, 44,-48,17),
            new(1,.198f,-.238f,.453f, 13,-36,-21)
        };
        static readonly Key[] slash={
            new(0,.195f,-.247f,.442f, 32,-21,-22),
            new(.185f,.287f,-.111f,.373f, 21,-11,-41),
            new(.287f,.254f,-.082f,.43f, 36,-8,-31),
            new(.44f,.104f,-.118f,.555f, 62,-9,-1),
            new(.633f,-.131f,-.195f,.528f, 79,-26,30),
            new(.775f,-.041f,-.283f,.47f, 61,-29,19),
            new(1,.195f,-.247f,.442f, 32,-21,-22)
        };
        static readonly Key[] sweep={
            new(0,.221f,-.217f,.454f, 14,-20,-12),
            new(.204f,.317f,-.134f,.38f, 12,15,-39),
            new(.307f,.265f,-.089f,.45f, 22,7,-22),
            new(.44f,.087f,-.117f,.538f, 56,-12,5),
            new(.593f,-.145f,-.126f,.54f, 45,-38,20),
            new(.743f,-.037f,-.207f,.472f, 39,-38,18),
            new(1,.221f,-.217f,.454f, 14,-20,-12)
        };
        static readonly Key[] thrust={
            new(0,.209f,-.187f,.435f, 71,-15,0),
            new(.211f,.258f,-.208f,.318f, 76,-20,0),
            new(.306f,.23f,-.173f,.364f, 79,-14,0),
            new(.44f,.088f,-.079f,.608f, 85,-6,0),
            new(.523f,.061f,-.07f,.675f, 86,-4,0),
            new(.707f,.133f,-.143f,.563f, 82,-12,0),
            new(1,.209f,-.187f,.435f, 71,-15,0)
        };
        static readonly Key[] cast={
            new(0,.209f,-.187f,.435f, 71,-15,0),
            new(.144f,.273f,-.09f,.379f, 63,-16,0),
            new(.276f,.27f,.09f,.302f, 74,-18,0),
            new(.345f,.245f,.111f,.326f, 82,-15,0),
            new(Release,.098f,-.022f,.595f, 87,-5,0),
            new(.568f,.016f,-.055f,.665f, 96,0,0),
            new(.727f,-.006f,-.105f,.617f, 109,11,0),
            new(.873f,.105f,-.215f,.48f, 101,4,0),
            new(1,.196f,-.304f,.379f, 89,-2,0)
        };
        static readonly Key[] bash={
            new(0,.254f,-.274f,.441f, 9,-29,-18),
            new(.25f,.206f,-.19f,.361f, 14,-31,-13),
            new(.45f,.053f,-.087f,.596f, 2,-7,4),
            new(.59f,.065f,-.102f,.612f, 1,-4,6),
            new(1,.254f,-.274f,.441f, 9,-29,-18)
        };

        // A common tangent on either side keeps velocity continuous. Turn
        // each coordinate independently so wrist rotation can trail the elbow.
        static float Tangent(float a,float b)=>a*b<=0?0:2*a*b/(a+b);
        static Vector3 Slope(Vector3 a,Vector3 b)=>new(Tangent(a.x,b.x),Tangent(a.y,b.y),Tangent(a.z,b.z));
        static Vector3 Curve(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float l,float span,float r,float u)
        {
            Vector3 v=(c-b)/span;
            var first=l<=0?Vector3.zero:Slope((b-a)/l,v);
            var last=r<=0?Vector3.zero:Slope(v,(d-c)/r);
            float f=1-u;
            return Vector3.LerpUnclamped(b,c,u*u*(3-2*u))+span*u*f*(f*first-u*last);
        }

        internal static bool Driven(ActionKind kind)=>kind is ActionKind.Axe or ActionKind.Torch or ActionKind.Sword or
            ActionKind.Sabre or ActionKind.LongBlade or ActionKind.Lance or ActionKind.BronzePike or ActionKind.StoneSpear or ActionKind.Shield;
        internal static Pose Sample(ActionKind kind,float progress,bool jab)
        {
            Key[] keys=kind switch{
                ActionKind.Axe=>chop, ActionKind.Torch=>sweep, ActionKind.Shield=>bash,
                ActionKind.StoneSpear when !jab=>cast,
                ActionKind.Lance or ActionKind.BronzePike or ActionKind.StoneSpear=>thrust,
                _=>slash
            };
            int i=0;
            while(i<keys.Length-2 && progress>keys[i+1].t)i++;
            var a=keys[Max(0,i-1)];var b=keys[i];var c=keys[i+1];var d=keys[Min(i+2,keys.Length-1)];
            float u=InverseLerp(b.t,c.t,progress),l=b.t-a.t,s=c.t-b.t,r=d.t-c.t;
            return new Pose(Curve(a.hand,b.hand,c.hand,d.hand,l,s,r,u),
                Quaternion.Euler(Curve(a.angles,b.angles,c.angles,d.angles,l,s,r,u)));
        }
    }
}
