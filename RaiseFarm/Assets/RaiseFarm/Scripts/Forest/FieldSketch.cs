using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    // Ink drawings share the same geometry in the small cards and the open page.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FieldSketch : MaskableGraphic
    {
        RecipeKey key;
        public void Draw(RecipeKey value,Color tint)
        {
            key=value;color=tint;SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            float scale=rectTransform.rect.width/100f;
            void Line(float x,float y,float x2,float y2,float weight=3)
            {
                var a=new Vector2(x,y);
                var b=new Vector2(x2,y2);
                var d=Vector2.Perpendicular((b-a).normalized)*weight*.5f;
                int n=v.currentVertCount;
                v.AddVert((a+d)*scale,color,Vector2.zero);
                v.AddVert((b+d)*scale,color,Vector2.zero);
                v.AddVert((b-d)*scale,color,Vector2.zero);
                v.AddVert((a-d)*scale,color,Vector2.zero);
                v.AddTriangle(n,n+1,n+2);v.AddTriangle(n,n+2,n+3);
            }
            void Loop(float x,float y,float a,float b,float weight=3)
            {
                for(int i=0;i<32;i++)
                {
                    float t=i*PI/16,u=(i+1)*PI/16;
                    Line(x+a*Cos(t),y+b*Sin(t),x+a*Cos(u),y+b*Sin(u),weight);
                }
            }
            void Path(params float[] xy)
            {
                for(int i=2;i<xy.Length;i+=2)Line(xy[i-2],xy[i-1],xy[i],xy[i+1]);
            }
            switch(key)
            {
                case RecipeKey.Dibble:
                    Path(-32,-23,16,35,23,30,-23,-29,-39,-40,-32,-23);
                    for(int i=0;i<4;i++)Line(4+i*3,17+i*4,12+i*3,12+i*4);
                    break;
                case RecipeKey.Axe:
                case RecipeKey.Hoe:
                    Path(-32,-36,11,33,17,29,-25,-39,-32,-36);
                    if(key==RecipeKey.Axe)Path(-10,34,1,39,38,26,21,-1,10,11,-10,25,-10,34);
                    else Path(-3,35,36,22,32,14,27,-5,6,2,15,22,-5,28,-3,35);
                    for(int i=0;i<3;i++)Line(-1+i*4,30,9+i*4,13,2);
                    break;
                case RecipeKey.Cord:
                    for(int i=0;i<4;i++)Loop(0,4,32-i*6,29-i*5);
                    Path(-13,2,12,-4,36,-31,26,-30);
                    Line(-30,25,-11,12,6);
                    break;
                case RecipeKey.Basket:
                    Loop(0,12,36,9);
                    Path(-36,12,-24,-29,24,-29,36,12);
                    Path(-30,11,-23,30,0,38,23,30,30,11);
                    for(int i=-2;i<=2;i++)Line(i*12,4,i*9,-29,2);
                    for(int i=0;i<3;i++)Line(-32+2*i,-4-9*i,32-2*i,-4-9*i,2);
                    break;
                case RecipeKey.Vessel:
                case RecipeKey.Pottery:
                    int w=key==RecipeKey.Vessel?10:22;
                    Loop(0,32,w,5);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Path(w*s,32,(w-3)*s,19,27*s,1,28*s,-13,22*s,-26,13*s,-34,0,-34);
                        Line(22*s,6,0,1);Line(27*s,-7,0,-13);
                    }
                    break;
                case RecipeKey.Mat:
                case RecipeKey.Cloth:
                    Path(-30,-26,-30,30,30,30,30,-26,-30,-26);
                    for(int i=-3;i<=3;i++)
                    {
                        Line(i*8,-33,i*8,30,1.8f);
                        Line(-30,i*7,30,i*7,2);
                    }
                    if(key==RecipeKey.Cloth)Path(-28,21,-19,13,-10,21,0,13,10,21,19,13,28,21);
                    break;
                case RecipeKey.Yarn:
                    for(int i=0;i<6;i++)Loop(-10,-10+i*6,16,11,2);
                    Line(-11,-31,-11,37,5);
                    Path(6,15,29,-22,36,-22);
                    break;
                case RecipeKey.Roof:
                    Path(-39,-12,-6,25,14,25,39,-12,0,-18,-39,-12);
                    for(int i=0;i<6;i++)Line(-6+i*4,25,-31+i*13,-13,2);
                    Path(-29,-14,-29,-34,29,-34,29,-14);
                    break;
            }
        }
    }
}