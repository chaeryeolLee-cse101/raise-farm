using UnityEngine;
using UnityEngine.UI;
using static RaiseFarm.Forms;

namespace RaiseFarm.Forest
{
    // A small two-tone carving in the recipe book. No additional textures or draw materials.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BenchIcon : MaskableGraphic
    {
        public BenchIcon(){useLegacyMeshGeneration=false;}
        public override Texture mainTexture=>Texture2D.whiteTexture;
        ActionKind kind;
        public void Draw(ActionKind k){kind=k;SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var wood=Ink(0xbd8050);var edge=Ink(0xffdf9f);var grey=Ink(0xaebdba);
            var warm=Ink(0xe1a55c);var dark=Ink(0x663f28);
            void Tri(Vector2 a,Vector2 b,Vector2 c,Color tint){
                int n=vh.currentVertCount;
                vh.AddVert(a,tint,Vector2.zero);vh.AddVert(b,tint,Vector2.zero);vh.AddVert(c,tint,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);
            }
            void Line(Vector2 a,Vector2 b,float r,Color tint){
                Vector2 n=Vector2.Perpendicular(b-a).normalized*r;
                Tri(a+n,b+n,b-n,tint);Tri(a+n,b-n,a-n,tint);
            }
            if(kind==ActionKind.Shield){
                for(int i=0;i<36;i++){
                    float u=i*Mathf.PI/18,v=(i+1)*Mathf.PI/18;
                    var a=new Vector2(Mathf.Cos(u),Mathf.Sin(u));var b=new Vector2(Mathf.Cos(v),Mathf.Sin(v));
                    Tri(Vector2.zero,a*64,b*64,warm);
                    Tri(Vector2.zero,a*59,b*59,i%6<3?wood:dark);
                    Tri(Vector2.zero,a*19,b*19,i<18?edge:warm);
                }
                return;
            }
            if(kind==ActionKind.Bow){
                Vector2 p=new(-74,-48);
                Line(p,new(74,48),1,edge);
                for(int i=1;i<=26;i++){
                    float t=i/26f;var q=new Vector2(148*t-74,96*t-48)+new Vector2(-27,43)*Mathf.Sin(Mathf.PI*t);
                    Line(p,q,i>10 && i<17?5:3,i>10 && i<17?warm:wood);p=q;
                }
                Line(new(-48,66),new(43,-41),2,wood);
                Tri(new(-54,74),new(-49,54),new(-34,66),grey);
                return;
            }
            Line(new(-69,-70),new(40,39),5,wood);
            Line(new(-66,-66),new(40,40),1,warm);
            for(int i=0;i<5;i++){
                var d=Vector2.one*i*4;
                Line(new Vector2(17,25)+d,new Vector2(27,15)+d,1.6f,edge);
            }
            if(kind==ActionKind.Torch){
                Line(new(32,32),new(56,56),12,wood);
                for(int i=0;i<3;i++)Line(new(28+6*i,45+6*i),new(47+6*i,27+6*i),2,warm);
                Tri(new(43,58),new(49,86),new(68,44),Ink(0xf19041));
                Tri(new(52,62),new(54,79),new(63,55),edge);
            }else if(kind==ActionKind.Axe){
                Tri(new(5,66),new(59,33),new(70,-4),grey);
                Tri(new(5,66),new(70,-4),new(45,-21),Ink(0x738480));
                Line(new(46,-19),new(70,-4),3,edge);
                for(int i=0;i<3;i++)Line(new(20+i*6,56-i*4),new(42+i*6,20-i*4),1.8f,warm);
            }else{
                Tri(new(33,36),new(29,56),new(80,75),kind==ActionKind.BronzePike?warm:grey);
                Tri(new(33,36),new(54,26),new(80,75),edge);
            }
        }
    }
}
