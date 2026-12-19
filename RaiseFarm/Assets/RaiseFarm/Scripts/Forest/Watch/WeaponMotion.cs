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
            internal Key(float time,Key source){t=time;hand=source.hand;angles=source.angles;}
            internal Key(float time,float x,float y,float z,float pitch,float yaw,float roll)
            {
                t=time;hand=new(x,y,z);angles=new(pitch,yaw,roll);
            }
        }


        // The elbow leads the cutting edge out of the right corner. Let the
        // blade fall past the wrist before the hand recovers below the cut.
        static readonly Key axeRest=new(0,.235f,-.229f,.47f, 16,-32,-22);
        static readonly Key[] chop={
            axeRest,
            new(.115f,.292f,-.198f,.395f, 7,-28,-32),
            new(.225f,.374f,-.113f,.335f, 6,-16,-37),
            new(.299f,.409f,-.082f,.353f, 20,-18,-30),
            new(.370f,.389f,-.131f,.408f, 39,-29,-16),
            new(Contact,.300f,-.177f,.509f, 58,-41,2),
            new(.54f,.135f,-.173f,.608f, 75,-50,22),
            new(.63f,.014f,-.139f,.625f, 76,-52,31),
            new(.688f,-.005f,-.147f,.587f, 73,-51,30),
            new(.797f,.066f,-.236f,.488f, 55,-43,14),
            new(.911f,.204f,-.261f,.445f, 29,-35,-13),
            new(1,axeRest)
        };
        // The shortest blade period is 340 ms. Keep the reach in the
        // forearm and spread the wrist turn across the approach and exit.
        static readonly Key bladeRest=new(0,.215f,-.244f,.478f, 32,-21,-22);
        static readonly Key[] slash={
            bladeRest,
            new(.128f,.301f,-.176f,.392f, 26,-16,-29),
            new(.211f,.345f,-.128f,.362f, 30,-12,-29),
            new(.327f,.313f,-.082f,.433f, 46,-15,-21),
            new(Contact,.202f,-.116f,.567f, 65,-22,-10),
            new(.544f,.032f,-.154f,.611f, 76,-29,1),
            new(.642f,-.061f,-.172f,.561f, 75,-34,9),
            new(.762f,-.009f,-.242f,.465f, 60,-30,-3),
            new(.903f,.159f,-.264f,.437f, 39,-23,-18),
            new(1,bladeRest)
        };
        static readonly Key torchRest=new(0,.226f,-.223f,.455f, 14,-20,-12);
        static readonly Key[] sweep={
            torchRest,
            new(.163f,.329f,-.188f,.377f, 10,-7,-27),
            new(.261f,.349f,-.123f,.366f, 22,-2,-24),
            new(.351f,.305f,-.089f,.431f, 41,-10,-14),
            new(Contact,.194f,-.116f,.552f, 60,-20,0),
            new(.546f,.008f,-.162f,.606f, 69,-33,16),
            new(.652f,-.131f,-.204f,.541f, 59,-44,24),
            new(.757f,-.074f,-.262f,.456f, 47,-38,16),
            new(.9f,.161f,-.273f,.437f, 23,-27,-5),
            new(1,torchRest)
        };
        // The axe uses a shorter, heavier backhand. The blade and torch
        // start farther across the body and unwind through a wider arc.
        static readonly Key[] returnChop={
            new(0,-.076f,-.235f,.452f, 50,-47,32),
            new(.161f,-.121f,-.216f,.395f, 40,-54,42),
            new(.27f,-.110f,-.161f,.423f, 46,-45,39),
            new(.365f,-.041f,-.126f,.520f, 62,-26,22),
            new(Contact,.085f,-.122f,.602f, 72,-8,1),
            new(.558f,.278f,-.142f,.565f, 70,12,-22),
            new(.679f,.366f,-.204f,.441f, 48,8,-38),
            new(.843f,.279f,-.248f,.407f, 22,-23,-33),
            new(1,axeRest)
        };
        static readonly Key[] returning={
            new(0,-.095f,-.214f,.449f, 58,-31,10),
            new(.159f,-.133f,-.167f,.409f, 51,-36,13),
            new(.265f,-.096f,-.14f,.461f, 56,-28,9),
            new(Contact,.045f,-.107f,.59f, 72,-8,0),
            new(.553f,.221f,-.103f,.568f, 69,4,-8),
            new(.681f,.326f,-.144f,.462f, 53,7,-17),
            new(.843f,.282f,-.234f,.427f, 36,-10,-24),
            new(1,bladeRest)
        };
        // The tip rests below the reticle. Both attacks share the same
        // starting socket so changing target distance cannot change the grip.
        static readonly Key spearRest=new(0,.252f,-.337f,.238f, 82.4f,-9,0);
        static readonly Key[] thrust={
            spearRest,
            new(.151f,.304f,-.274f,.181f, 80,-14,-2),
            new(.261f,.331f,-.218f,.165f, 76,-16,-4),
            new(.35f,.292f,-.152f,.262f, 81,-13,-2),
            new(.44f,.213f,-.122f,.400f, 84,-10,0),
            new(.542f,.158f,-.089f,.492f, 86,-8,1),
            new(.671f,.162f,-.142f,.440f, 86,-8,0),
            new(.851f,.215f,-.309f,.273f, 84,-9,0),
            new(1,spearRest)
        };
        static readonly Key[] cast={
            spearRest,
            new(.088f,.284f,-.288f,.229f, 82,-8,1),
            new(.161f,.349f,-.117f,.188f, 83,-3,2),
            new(.238f,.383f,.055f,.138f, 87,4.5f,1),
            new(.286f,.389f,.069f,.145f, 87,4.5f,0),
            new(.321f,.381f,.075f,.167f, 87.5f,4,0),
            new(.361f,.295f,.068f,.358f, 89,-2,0),
            new(Release,.163f,.006f,.6f, 91,-8,0),
            new(.485f,.145f,-.027f,.673f, 98,-5,1),
            new(.605f,.126f,-.014f,.618f, 105,0,2),
            new(.725f,.123f,-.003f,.559f, 110,5,0),
            new(.841f,.142f,-.061f,.482f, 115,7,-2),
            new(1,.212f,-.345f,.363f, 96,4,0)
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

        internal static float CutRoll(float phase)=>9-16*Sin(PI*phase);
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
            if(reverse)keys=kind==ActionKind.Axe?returnChop:returning;
            int i=0;
            while(i<keys.Length-2 && progress>keys[i+1].t)i++;
            var a=keys[Max(0,i-1)];var b=keys[i];var c=keys[i+1];var d=keys[Min(i+2,keys.Length-1)];
            if(reverse){
                if(c.t==1)c=new(1,rest);
                if(d.t==1)d=new(1,rest);
            }
            float u=InverseLerp(b.t,c.t,progress),l=b.t-a.t,s=c.t-b.t,r=d.t-c.t;
            return new Pose(Curve(a.hand,b.hand,c.hand,d.hand,l,s,r,u),
                Quaternion.Euler(Curve(a.angles,b.angles,c.angles,d.angles,l,s,r,u)));
        }
    }
}
