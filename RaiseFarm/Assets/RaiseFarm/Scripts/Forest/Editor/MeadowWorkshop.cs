using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;
using static RaiseFarm.Forest.TaskId;

namespace RaiseFarm.Forest
{
    public static partial class ForestWorkshop
    {
        static Material MeadowMaterial(string title,int mode)
        {
            var m=new Material(Shader.Find("RaiseFarm/Meadow"));
            m.SetTexture("_Grain",Mat("Fibre").GetTexture("_Grain"));m.SetFloat("_Layer",mode);
            return Save(m,title+".mat");
        }
        static float PlainHeight(float x,float z)
        {
            return Lerp(Ground(x,z)-.05f,Settler.FieldY(x,z),SmoothStep(0,1,(z-6)/1.1f));
        }
        static void Plain(Transform t)
        {
            var skyline=new Forms();var hills=new Forms();
            for(int i=0;i<128;i++)
            {
                Vector3 Far(int k,float h)=>Rad(k*PI/64)*119+Up(h);
                skyline.Quad(Far(i,-29),Far(i+1,-29),Far(i+1,91),Far(i,91),Color.white);
                for(int band=0;band<4;band++)
                {
                    float r=97-14*band;
                    Vector3 At(int k)
                    {
                        float a=k*PI/64;
                        float h=7.5f-band*1.91f+(11-band*2.02f)*PerlinNoise(24+Sin(a)*6,band*21+6*Cos(a));
                        return Rad(a)*r+Up(h);
                    }
                    var c=Ink(new[]{0xe3b888,0xc3a17e,0x9a9173,0x7a8059}[band]);
                    hills.Quad(At(i)-Up(21),At(i+1)-Up(21),At(i+1),At(i),c);
                }
            }
            Shape("High sky",skyline,MeadowMaterial("Amber sky",3),t,false);
            Shape("Loess ridges",hills,MeadowMaterial("Aerial perspective",2),t,false);
            var field=new Forms();var seedheads=new Forms();
            for(int z=6;z<83;z++)for(int x=-76;x<76;x++)
            {
                Vector3 At(float a,float b)=>new(a,PlainHeight(a,b),b);
                Color c=Color.Lerp(Ink(0x9ba141),Ink(0xe0af49),PerlinNoise(14+x*.06f,z*.05f));
                field.Quad(At(x,z),At(x,z+1),At(x+1,z+1),At(x+1,z),c);
            }
            for(int i=0;i<16000;i++)
            {
                float z=7+38*Pow(Random.value,2),x=R(-1,1)*(z*.89f+3);
                var origin=new Vector3(x,PlainHeight(x,z)-.12f,z);
                float h=R(.38f,.8f);
                var c=Tone(i%3==0?0xeab84d:0xb3aa3f,.23f);var low=c*.49f;low.a=0;
                var d=new Vector3(R(-.14f,.14f),h,.083f);
                seedheads.Tri(origin-Vector3.right*.075f,origin+Vector3.right*.075f,origin+d,c);
            }
            Shape("Undulating plain",field,MeadowMaterial("Grasslands",0),t,false);
            Shape("Sea of grain",seedheads,MeadowMaterial("Wild barley",1),t,false);
        }
        public static string LowerMeadow()
        {
            var j=Current();
            Random.InitState(480);
            foreach(string label in new[]{"Undulating plain","Sea of grain"})
            {
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Kit+label+".asset");
                var v=mesh.vertices;
                for(int i=0;i<v.Length;i++)
                {
                    var p=v[i];p.y=PlainHeight(p.x,p.z);
                    if(label=="Sea of grain")
                    {
                        bool tip=i%3==2;
                        p.y+=tip?R(.15f,.44f):-.12f;
                        if(Abs(p.x-Sin(p.z*.27f)*.95f)<1.34f && p.z<29)p.y-=.35f;
                    }
                    v[i]=p;
                }
                mesh.vertices=v;mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            }
            var smoke=MeadowMaterial("Hearth smoke",0);
            smoke.shader=Shader.Find("RaiseFarm/Woodsmoke");
            smoke.SetTexture("_Grain",Mat("Fibre").GetTexture("_Grain"));
            foreach(var p in j.puffs)
            {
                var r=p.GetComponent<MeshRenderer>();
                r.sharedMaterial=smoke;PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            return Keep(j);
        }
        static Settler Figure(int n,Transform parent)
        {
            var go=Node("Gatherer "+n,parent);
            var actor=go.AddComponent<Settler>();
            var skin=Ink(0xa26448);var hair=Ink(0x30231b);
            var shirt=Ink(new[]{0xb85832,0x497b75,0xdfad52,0x785a43}[n]);
            var torso=new Forms();
            torso.Tube(Up(-.27f),Up(.35f),.243f,.167f,shirt,13);
            torso.Tube(Up(.36f),Up(.48f),.196f,.177f,shirt,13);
            torso.Tube(Up(.04f),Up(.092f),.218f,.209f,hair,13);
            torso.Oval(Up(.457f),new(.222f,.095f,.136f),shirt);
            torso.Tube(Up(.47f),Up(.6f),.077f,.081f,skin);
            torso.Oval(Up(.683f),new(.124f,.162f,.128f),skin,11,7);
            torso.Oval(Up(.745f)-Vector3.forward*.033f,new(.142f,.141f,.151f),hair,11);
            torso.Oval(Up(.83f)-Vector3.forward*.117f,new(.092f,.099f,.084f),hair);
            torso.Oval(new(0,.667f,.12f),new(.025f,.028f,.029f),skin);
            foreach(int s in new[]{-1,1})torso.Oval(new(.048f*s,.692f,.117f),new(.014f,.008f,.009f),hair);
            actor.chest=Shape("Woven tunic "+n,torso,plain,go.transform).transform;
            actor.chest.localPosition=Up(.828f);
            Transform Limb(bool arm,int sign)
            {
                var limb=new Forms();
                float y=arm?.32f:.42f;
                limb.Tube(default,Up(-y),arm?.079f:.102f,arm?.064f:.073f,arm?shirt:hair,8);
                limb.Tube(Up(-y),Up(-y*1.88f),arm?.065f:.081f,.048f,skin,8);
                limb.Oval(Up(-y*1.89f)+Vector3.forward*(arm?0:.05f),new(.064f,.064f,arm?.049f:.131f),arm?skin:hair);
                var tr=Shape((arm?"Sleeve ":"Stride ")+n+" "+sign,limb,plain,arm?actor.chest:go.transform).transform;
                tr.localPosition=new(sign*(arm?.211f:.106f),arm?.448f:.84f,0);return tr;
            }
            actor.armA=Limb(true,1);actor.armB=Limb(true,-1);
            actor.legA=Limb(false,1);actor.legB=Limb(false,-1);
            actor.from=new(-1.73f+n*1.12f,1.14f,14.3f+n*.77f);
            actor.to=new(1.86f+n*.269f,0,-2.44f+n*1.52f);
            actor.delay=n*.52f;
            Pack(go);go.transform.localScale=Vector3.one*new[]{.99f,.93f,.73f,1.04f}[n];
            go.transform.position=actor.from;go.SetActive(false);
            return actor;
        }
        public static string Settlement()
        {
            var j=Current();if(j.horizon)return "Already built";
            Random.InitState(150);
            Supplies(j,3);
            j.supplies[5].position=new(.62f,.078f,.22f);
            var tool=new Forms();
            tool.Tube(Up(-.23f),Up(.49f),.024f,.019f,Ink(0xa56f40),10);
            tool.Tube(Up(.385f)-Vector3.forward*.065f,Up(.385f)+Vector3.forward*.24f,.05f,.039f,Ink(0x6e4631),9);
            Binding(tool,Up(.33f),Vector3.up,.048f,9);
            var a=new Vector3(.055f,.426f,.11f);var b=new Vector3(-.055f,.426f,.11f);
            var c=new Vector3(-.127f,.255f,.354f);var d=new Vector3(.127f,.255f,.354f);
            var ridge=new Vector3(0,.404f,.259f);
            tool.Tri(a,b,ridge,Ink(0x767c77));tool.Tri(b,c,ridge,Ink(0x9ba399));
            tool.Tri(c,d,ridge,Ink(0x86938f));tool.Tri(d,a,ridge,Ink(0x657475));
            tool.Quad(a,b,c,d,Ink(0x45504c));tool.Tube(c,d,.009f,.009f,Ink(0xb5bca7),5);
            Binding(tool,Up(.396f)+Vector3.forward*.106f,Vector3.forward,.058f,5);
            j.hoe=HandTool("Lashed stone hoe",tool,j).transform;
            var threshold=Instance(Model("First elm"),null,new(0,0,5.52f)).GetComponent<ForestTree>();
            j.grove[6]=threshold;
            j.horizon=Node("Beyond the forest").transform;
            Plain(j.horizon);
            j.horizon.gameObject.SetActive(false);
            var edge=GameObject.Find("Forest edge").transform;
            var curtains=new System.Collections.Generic.List<GameObject>();
            foreach(Transform node in edge)
            {
                var p=node.position;
                if((p.z>3.5f && Abs(p.x)<4.42f+p.z*.75f) || (p.z< -3.8f && Abs(p.x)<5.43f))
                    curtains.Add(node.gameObject);
            }
            j.curtains=curtains.ToArray();
            j.homes=new GameObject[2];
            j.family=new Settler[4];
            var village=Node("Families at the ford").transform;
            for(int i=0;i<4;i++)j.family[i]=Figure(i,village);
            for(int i=0;i<2;i++)
            {
                Vector3 p=i==0?Land(-4.48f,5.37f):Land(6.02f,3.5f);
                var house=Instance(Model("Reed shelter"),village,p);
                house.transform.rotation=Quaternion.Euler(0,i==0?-26:61,0);
                PrefabUtility.RecordPrefabInstancePropertyModifications(house.transform);
                house.SetActive(false);j.homes[i]=house;
            }
            for(int i=0;i<4;i++)
            {
                var crop=Instance(Model("Wild foxtail"),j.horizon,j.family[i].to+Vector3.right*.45f);
                crop.transform.localScale=Vector3.one*.73f;
            }
            j.smoke=Node("Curling smoke",village,new(-3.39f,0,-1.23f)).transform;
            j.puffs=new Transform[8];
            var puff=new Forms();puff.Oval(default,new(.83f,1,.76f),Ink(0xbcb5a6),7,5);
            for(int i=0;i<8;i++)
            {
                var o=i==0?Shape("Wood smoke",puff,plain,j.smoke,false):Instance(Model("Wood smoke"),j.smoke,default);
                if(i==0)Pack(o);j.puffs[i]=o.transform;
                o.transform.localPosition=Up(.68f+i*.31f);o.transform.localScale=Vector3.one*.074f;
            }
            Append(j,new(Collect,"돌괭이 재료 모으기",3),new(Craft,"납작한 돌로 괭이 만들기"),new(Dig,"돌괭이로 세 칸씩 갈기",9,Implement.Hoe),new(Complete,""));
            Cycle(j,9);
            Append(j,new(Reveal,"빛이 새는 마지막 나무 베기",1,Implement.Axe),new(Arrival,"연기를 따라온 사람들"),new(Complete,"저 너머의 땅"));
            return Keep(j);
        }
    }
}