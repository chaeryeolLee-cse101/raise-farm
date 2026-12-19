using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    // Camera-space grip paths. Each stroke has a loaded shoulder, a quick
    // pass through contact and a separate, lower return arc.
    internal static class WeaponMotion
    {
        internal const float Contact=.44f, Release=.403f;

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
            new(0,.235f,-.229f,.47f, 16,-32,-22),
            new(.145f,.321f,-.154f,.358f, 2,-25,-33),
            new(.244f,.392f,-.076f,.329f, 1,-10,-42),
            new(.327f,.404f,-.079f,.365f, 27,-19,-31),
            new(.44f,.299f,-.153f,.497f, 60,-43,5),
            new(.552f,.094f,-.171f,.578f, 71,-47,15),
            new(.676f,-.049f,-.162f,.572f, 69,-46,16),
            new(.779f,-.003f,-.202f,.527f, 62,-38,12),
            new(.909f,.184f,-.254f,.456f, 42,-35,1),
            new(1,.235f,-.229f,.47f, 16,-32,-22)
        };
        static readonly Key[] slash={
            new(0,.215f,-.244f,.478f, 32,-21,-22),
            new(.18f,.353f,-.107f,.36f, 23,-9,-37),
            new(.268f,.342f,-.068f,.416f, 39,-12,-29),
            new(.44f,.193f,-.122f,.522f, 67,-23,1),
            new(.61f,-.073f,-.175f,.572f, 80,-36,23),
            new(.73f,-.052f,-.23f,.521f, 73,-31,20),
            new(.888f,.138f,-.264f,.461f, 52,-25,-3),
            new(1,.215f,-.244f,.478f, 32,-21,-22)
        };
        static readonly Key[] sweep={
            new(0,.226f,-.223f,.455f, 14,-20,-12),
            new(.19f,.369f,-.157f,.374f, 16,5,-36),
            new(.316f,.335f,-.133f,.424f, 33,0,-23),
            new(.44f,.16f,-.146f,.549f, 59,-20,3),
            new(.615f,-.162f,-.145f,.576f, 61,-43,19),
            new(.753f,-.071f,-.225f,.523f, 46,-38,15),
            new(.9f,.157f,-.278f,.464f, 31,-28,-3),
            new(1,.226f,-.223f,.455f, 14,-20,-12)
        };
        // The wrist loads below the opposite shoulder on a held attack.
        static readonly Key[] returning={
            new(0,-.128f,-.221f,.43f, 47,-39,27),
            new(.22f,-.158f,-.144f,.412f, 52,-39,32),
            new(.33f,-.104f,-.116f,.493f, 63,-25,22),
            new(.44f,.033f,-.108f,.581f, 72,-2,2),
            new(.6f,.252f,-.077f,.526f, 58,18,-11),
            new(.731f,.331f,-.135f,.456f, 36,7,-22),
            new(1,.221f,-.236f,.461f, 23,-26,-22)
        };
        static readonly Key[] thrust={
            new(0,.262f,-.267f,.244f, 78,-11,0),
            new(.217f,.334f,-.213f,.175f, 76,-17,0),
            new(.311f,.315f,-.171f,.227f, 79,-14,0),
            new(.44f,.215f,-.124f,.393f, 84,-10,0),
            new(.538f,.167f,-.087f,.478f, 86,-8,0),
            new(.737f,.192f,-.191f,.403f, 83,-9,0),
            new(1,.262f,-.267f,.244f, 78,-11,0)
        };
        static readonly Key[] cast={
            new(0,.262f,-.267f,.244f, 78,-11,0),
            new(.114f,.31f,-.156f,.213f, 67,-16,0),
            new(.219f,.315f,.062f,.222f, 70,-17,0),
            new(.295f,.318f,.148f,.182f, 82,-14,0),
            new(.348f,.281f,.123f,.303f, 86,-12,0),
            new(Release,.163f,.006f,.6f, 91,-8,0),
            new(.485f,.143f,-.028f,.647f, 97,-4,0),
            new(.617f,.132f,-.007f,.595f, 103,1,0),
            new(.753f,.117f,-.001f,.556f, 110,5,0),
            new(.865f,.124f,-.056f,.501f, 116,6,0),
            new(1,.192f,-.332f,.384f, 96,4,0)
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
        internal static bool CanLink(ActionKind kind)=>kind is ActionKind.Axe or ActionKind.Torch or
            ActionKind.Sword or ActionKind.Sabre or ActionKind.LongBlade;

        internal static Pose Sample(ActionKind kind,float progress,bool jab,bool reverse=false)
        {
            Key[] keys=kind switch{
                ActionKind.Axe=>chop, ActionKind.Torch=>sweep, ActionKind.Shield=>bash,
                ActionKind.StoneSpear when !jab=>cast,
                ActionKind.Lance or ActionKind.BronzePike or ActionKind.StoneSpear=>thrust,
                _=>slash
            };
            var rest=keys[0];
            if(reverse)keys=returning;
            int i=0;
            while(i<keys.Length-2 && progress>keys[i+1].t)i++;
            var a=keys[Max(0,i-1)];var b=keys[i];var c=keys[i+1];var d=keys[Min(i+2,keys.Length-1)];
            if(reverse){
                if(c.t==1)c=new(1,rest.hand.x,rest.hand.y,rest.hand.z,rest.angles.x,rest.angles.y,rest.angles.z);
                if(d.t==1)d=new(1,rest.hand.x,rest.hand.y,rest.hand.z,rest.angles.x,rest.angles.y,rest.angles.z);
            }
            float u=InverseLerp(b.t,c.t,progress),l=b.t-a.t,s=c.t-b.t,r=d.t-c.t;
            return new Pose(Curve(a.hand,b.hand,c.hand,d.hand,l,s,r,u),
                Quaternion.Euler(Curve(a.angles,b.angles,c.angles,d.angles,l,s,r,u)));
        }
    }
}
