using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;

namespace RaiseFarm.Forest
{
    public static partial class ForestWorkshop
    {
        static Forms RidgeLines()
        {
            var hills=new Forms();
            // Successive foothills have independent folds, each getting bluer
            // and less contrasty with distance. The skirts run below the valley.
            for(int band=0;band<5;band++)
            {
                float seed=band*19.7f+13;
                var horizon=Ink(new[]{0xd2c2a9,0xabafa4,0x849b94,0x697e73,0x606f51}[band]);
                int steps=492;
                Vector3 Point(int step,int level)
                {
                    float a=2*PI*step/steps;
                    float x=Cos(a),z=Sin(a);
                    float N(float d)=>PerlinNoise(seed+x*d,20+z*d)-.5f;
                    float y=15.3f-band*2.8f+(16-2*band)*N(6)+(5-.84f*band)*N(19)+1.46f*N(53)+.54f*N(126);
                    y+=band==4?2.3f:0;
                    float t=level*.125f;
                    float r=109-14*band+5*N(8)-t*(11+7*N(11));
                    y-=t*t*24+t*(3+2*N(12));
                    return new Vector3(x*r,y,z*r);
                }
                Color Hue(Vector3 p)
                {
                    float crags=PerlinNoise(p.x*.116f+seed,p.z*.144f+p.y*.14f);
                    float shade=Lerp(.78f,1.04f,crags);
                    return Color.Lerp(horizon,horizon*shade,.29f+.17f*band);
                }
                for(int i=0;i<steps;i++)
                {
                    var a=Point(i,0);
                    var b=Point(i+1,0);
                    for(int k=1;k<=8;k++)
                    {
                        var c=Point(i+1,k);var d=Point(i,k);
                        hills.Turf(a,b,c,d,Hue);a=d;b=c;
                    }
                    if(band<2)continue;
                    for(int j=0;j<6;j++)
                    {
                        var root=Vector3.Lerp(Point(i,0),Point(i+1,0),j/6f);
                        float h=R(.09f,.88f)*(band*.35f);
                        var w=(Point(i+1,0)-Point(i,0)).normalized*R(.08f,.24f);
                        hills.Tri(root-w-Up(.14f),root+w-Up(.14f),root+Up(h),
                            horizon*R(.76f,.96f));
                    }
                }
            }
            return hills;
        }

        static Forms SwayingPlain()
        {
            var f=new Forms();
            // The footpath stays clear. Use full seed heads along the path
            // and progressively fewer vertices on the distant slopes.
            for(int i=0;i<18600;i++)
            {
                float z=7.1f+Pow(Random.value,1.74f)*36;
                float x=R(-1,1)*(z*1.12f+2);
                float verge=Abs(x-.95f*Sin(.27f*z));
                float v=SmoothStep(0,1,(verge-.75f)/.92f);
                if(v<.095f)continue;
                var p=new Vector3(x,PlainHeight(x,z)-.063f,z);
                float patch=PerlinNoise(x*.32f,z*.32f);
                float h=R(.23f,.67f)*(.53f+.86f*patch)*v;
                var gold=Color.Lerp(Ink(0x86813b),Ink(0xd2ad5b),patch);
                gold*=R(.76f,1.13f);
                bool near=z<16 && Abs(x)<9;
                for(int s=0;s<(near?3:2);s++)
                {
                    var dir=Rad(R(0,6.28f));
                    var q=p+dir*R(.02f,.09f);
                    var tip=q+Up(h*R(.72f,1.1f))+dir*R(.036f,.18f);
                    var w=Vector3.Cross(dir,Vector3.up)*(near?.013f:.034f);
                    var c=gold*R(.83f,1.23f);
                    if(!near){f.Tri(q-w,tip,q+w,c);continue;}
                    var bend=Vector3.Lerp(q,tip,.62f)+Up(.069f);
                    f.Turf(q-w,bend-w,bend+w,q+w,b=>c*Lerp(.42f,1,Clamp01((b.y-q.y)*2.9f)));
                    f.Tri(bend-w,tip,bend+w,c);
                    if(s!=0 || h<.23f)continue;
                    var head=tip+Up(.13f)+dir*.054f;
                    f.Tube(tip,head,.009f,.004f,c*1.26f,4,false);
                    for(int k=0;k<6;k++)
                    {
                        var part=Vector3.Lerp(tip,head,.15f*k);
                        f.Tri(part-w*.24f,part+w*.24f,part+Rad(k*2.4f)*.027f+Up(.051f),c*1.34f);
                    }
                }
            }
            return f;
        }

        static Forms DoorScreen()
        {
            var f=new Forms();
            // Split-reed curtain drawn loosely to one side, with a bound header.
            for(int i=0;i<117;i++)
            {
                float u=i/116f;
                var start=new Vector3(-.464f+.93f*u,2.13f,-2.134f+.022f*Sin(u*31));
                var a=start;
                var tint=Tone(i%7==1?0xab8751:0x805835,.26f);
                float drift=R(.21f,.34f);
                float length=R(1.83f,2.12f);
                for(int k=1;k<=13;k++)
                {
                    float t=k/13f;
                    float knot=Exp(-Pow((t-.61f)*4,2));
                    var b=start-Up(length*t);
                    b.x=Lerp(b.x,-.39f+.14f*u,knot*.64f)-drift*t*(1-u)*.2f;
                    b.z-=.058f*Sin(t*4.27f+u*1.34f)+.029f*Sin(i*.87f);
                    f.Tube(a,b,.006f,.005f,tint*Lerp(.55f,.99f,t),4,false);
                    a=b;
                }
            }
            for(int i=0;i<18;i++)
            {
                float y=2.09f+.011f*i;
                f.Tube(new(-.53f,y,-2.163f),new(.53f,y+.012f,-2.163f),.015f,.015f,Tone(0xa38651),6);
            }
            for(int k=0;k<4;k++)
            {
                float y=.87f+k*.014f;
                f.Tube(new(-.57f,y+.08f,-2.19f),new(-.016f,y,-2.188f),.012f,.012f,Tone(0xb6864c),6);
            }
            // An uneven threshold and short exposed pegs carry the straw mat.
            f.Tube(new(-.72f,.071f,-2.245f),new(.77f,.079f,-2.245f),.079f,.071f,Ink(0x805128),10);
            for(int k=0;k<110;k++)
            {
                float x=R(-.6f,.6f);
                f.Tube(new(x,.046f,-2.26f),new(x+.036f,.028f,R(-2.91f,-2.74f)),.009f,.006f,Tone(0xa88657,.32f),4,false);
            }
            for(int sign=-1;sign<=1;sign+=2)
            for(int i=0;i<420;i++)
            {
                float u=R(.02f,1);
                var p=new Vector3(sign*(2.21f*u+.056f),3.22f*(1-u),R(-2.28f,2.25f));
                float len=R(.12f,.63f);
                f.Tube(p,p+new Vector3(.61f*sign*len,-len,R(-.084f,.056f)),.012f,.0014f,Tone(0x967043,.35f),3,false);
            }
            return f;
        }

        public static string ValleyView()
        {
            var j=Current();
            var state=Random.state;
            try
            {
                Random.InitState(1266);
                var hills=Detail("Distant foothills",RidgeLines());
                var plainGrass=Detail("Ripening barley",SwayingPlain());
                var screen=Detail("Threshing mat",DoorScreen());
                var reeds=Mat("Reed fibres");
                int count=0;
                foreach(var root in j.gameObject.scene.GetRootGameObjects())
                foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if(f.name=="Reed shelter")
                    {
                        var door=f.transform.Find("Entry mat");
                        if(!door)
                        {
                            door=new GameObject("Entry mat").transform;
                            door.SetParent(f.transform,false);
                            door.gameObject.AddComponent<MeshFilter>();
                            door.gameObject.AddComponent<MeshRenderer>();
                        }
                        door.GetComponent<MeshFilter>().sharedMesh=screen;
                        door.GetComponent<MeshRenderer>().sharedMaterial=reeds;
                        count++;
                    }
                    else
                    {
                        if(f.name=="Sea of grain")f.sharedMesh=plainGrass;
                        else if(f.name=="Loess ridges")f.sharedMesh=hills;
                        else continue;
                        f.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                        EditorUtility.SetDirty(f);
                        if(PrefabUtility.IsPartOfPrefabInstance(f))PrefabUtility.RecordPrefabInstancePropertyModifications(f);
                        count++;
                    }
                }
                var scene=j.gameObject.scene;
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                return EditorSceneManager.SaveScene(scene)?count+" valley surfaces, "+plainGrass.vertexCount+" grass vertices":"Save failed";
            }
            finally {Random.state=state;}
        }
    }
}
