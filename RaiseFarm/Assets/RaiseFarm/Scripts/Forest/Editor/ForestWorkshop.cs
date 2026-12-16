using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;
using Random = UnityEngine.Random;

namespace RaiseFarm.Forest
{
    // Bake the kit once, leaving editable scene objects and reusable prefab instances.
    public static partial class ForestWorkshop
    {
        const string Base="Assets/RaiseFarm/";
        const string Kit=Base+"Data/Woodland/";
        const string Folder=Base+"Prefabs/Woodland/";
        const string Scene=Base+"Scenes/ForestClearing.unity";
        static Material plain, earth, bark, leaf, rock, gear, glow, stream, ray, shaft;
        static Texture2D noise;

        static T Save<T>(T asset,string file) where T:Object
        {
            AssetDatabase.CreateAsset(asset,Kit+file);
            return asset;
        }
        static Material Finish(string name,int kind,float wind=0,string shader="Woodland")
        {
            var mat=new Material(Shader.Find("RaiseFarm/"+shader)){name=name};
            mat.SetTexture("_Grain",noise);
            if(mat.HasProperty("_Kind")) { mat.SetFloat("_Kind",kind); mat.SetFloat("_Wind",wind);mat.enableInstancing=true; }
            return Save(mat,name+".mat");
        }
        static void Textures()
        {
            const int n=512;
            noise=new Texture2D(n,n,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
            var pixels=new Color32[n*n];
            for(int i=0;i<n*n;i++)
            {
                float u=i%n/(float)n,v=(i/n)/(float)n;
                float Tile(int f,float origin)
                {
                    float a=u*f+origin,b=v*f+origin;
                    return Lerp(Lerp(PerlinNoise(a,b),PerlinNoise(a-f,b),u),
                                Lerp(PerlinNoise(a,b-f),PerlinNoise(a-f,b-f),u),v);
                }
                float h=Tile(7,12)*.52f+Tile(19,33)*.25f+Tile(44,52)*.14f+Tile(113,84)*.09f;
                pixels[i]=new Color((h-.49f)*2+.5f,Tile(9,45),Random.value,1);
            }
            noise.SetPixels32(pixels);noise.Apply(true);
            Save(noise,"Grain.asset");
            plain=Finish("Fibre",0); earth=Finish("Humus",1); bark=Finish("Elm",2);
            leaf=Finish("Fronds",3,.028f); rock=Finish("Mottled",4); gear=Finish("Flint",5); glow=Finish("Embers",6);
            stream=Finish("Current",0,0,"Shallows");
            ray=Finish("Dawn",0,0,"ForestLight");ray.SetFloat("_Strength",.105f);
            shaft=Finish("Noon",0,0,"ForestLight");shaft.SetFloat("_Strength",.36f);shaft.SetFloat("_Gap",1);
        }
        static GameObject Node(string name,Transform parent=null,Vector3 p=default)
        {
            var o=new GameObject(name);
            o.transform.SetParent(parent,false);o.transform.localPosition=p;return o;
        }
        static GameObject Shape(string name,Forms m,Material material,Transform parent=null,bool shadow=true)
        {
            var go=m.Build(name,parent,material);
            var mesh=go.GetComponent<MeshFilter>().sharedMesh;
            Save(mesh,name+".asset");
            if(!shadow) go.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            return go;
        }
        static GameObject Pack(GameObject o)
        {
            var path=Folder+o.name+".prefab";
            PrefabUtility.SaveAsPrefabAssetAndConnect(o,path,InteractionMode.AutomatedAction);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        static GameObject Instance(GameObject prefab,Transform parent, Vector3 point)
        {
            var copy=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
            copy.transform.localPosition=point;
            return copy;
        }
        static Vector3 Up(float h)=>Vector3.up*h;
        static Vector3 Rad(float angle)=>new(Cos(angle),0,Sin(angle));
        static float R(float min,float max)=>Random.Range(min,max);
        static Color Tone(int color,float spread=.15f)=>Ink(color)*R(1-spread,1+spread);
        static float Creek(float z)=>4.08f+Sin(z*.68f)*.58f+Sin(z*.35f)*.53f;
        static float Ground(float x,float z)
        {
            float d=Abs(x-Creek(z));
            float slope=SmoothStep(0,1,(Sqrt(x*x+z*z)-5.6f)/6);
            return -.18f*(1-SmoothStep(0,1,(d-.61f)/.61f)) + slope*(PerlinNoise(x*.12f+50,z*.11f+20)*2-.57f);
        }
        static Vector3 Land(float x,float z)=>new(x,Ground(x,z),z);
        static void Floor()
        {
            var floor=new Forms();var river=new Forms();
            for(int j=-72;j<72;j++)
            {
                float z=j*.25f;
                for(int i=-72;i<72;i++)
                {
                    float x=.25f*i;
                    Color Dirt(Vector3 p)=>Color.Lerp(Ink(0x5f503b),Ink(0xa38361),PerlinNoise(p.x*.27f+53,p.z*.27f+91));
                    floor.Turf(Land(x,z),Land(x,z+.25f),Land(x+.25f,z+.25f),Land(x+.25f,z),Dirt);
                }
                Vector3 Bank(float v,int s)=>new(Creek(v)+s*.982f,-.055f,v);
                river.Quad(Bank(z,-1),Bank(z+.25f,-1),Bank(z+.25f,1),Bank(z,1),Color.white);
            }
            var o=Shape("Alluvial soil",floor,earth);
            o.AddComponent<MeshCollider>().sharedMesh=o.GetComponent<MeshFilter>().sharedMesh;
            Pack(o);
            var brook=Shape("Shallow brook",river,stream,null,false);
            var pebbles=new Forms();var millet=new Forms();
            for(int i=0;i<520;i++)
            {
                float z=R(-8,8),d=R(-1.23f,1.23f),x=Creek(z)+d;
                float s=R(.035f,.155f);
                pebbles.Oval(Land(x,z),new(s,s*.61f,s*.84f),Tone(0x817b6a,.37f),7,4,Quaternion.Euler(0,R(0,360),0));
            }
            for(int i=0;i<65;i++)
            {
                float z=R(-4.1f,-1.9f);
                Vector3 a=Land(Creek(z)-R(.97f,1.4f),z),b=a+new Vector3(R(-.22f,.17f),R(.42f,.87f),R(-.12f,.12f));
                millet.Tube(a,b,.008f,.004f,Tone(0xbfb565),4);
                millet.Oval(b,new(.022f,.091f,.021f),Tone(0xccab64),5,4,Quaternion.FromToRotation(Vector3.up,b-a));
                for(int k=1;k<4;k++)
                {
                    Vector3 root=Vector3.Lerp(a,b,k*.19f);
                    millet.Tri(root,root+new Vector3(.03f,.03f,0),root+Rad(k*3+i)*.2f+Up(.12f),Tone(0x8b9646));
                }
            }
            Shape("Wet shingle",pebbles,rock,brook.transform,false);
            Shape("Wild millet",millet,leaf,brook.transform,false);
            Pack(brook);
        }
        static void Frond(Forms m, Vector3 a,float angle,float span)
        {
            var dir=Rad(angle);var wing=Rad(angle+PI/2);
            Vector3 Spine(float t)=>a+span*(dir*t+Up(.43f*Sin(t*2.75f)+.19f*t));
            for(int i=0;i<12;i++)
            {
                float t=i/12f;var p=Spine(t);
                var c=Tone(i<6?0x678438:0x95ab52);
                m.Quad(p-wing*.006f,p+wing*.006f,Spine(t+.09f)+wing*.005f,Spine(t+.09f)-wing*.005f,c);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Vector3 tip=p+span*(wing*sign*(.152f-.11f*t)+dir*.093f+Up(.03f));
                    var center=(tip+p)*.5f+Up(.018f);
                    m.Quad(p,center-dir*.021f,tip,center+dir*.021f,c);
                }
            }
        }
        static void Understory()
        {
            var stones=new Forms(); var mulch=new Forms(); var ferns=new Forms(); var herbs=new Forms();
            for(int i=0;i<5100;i++)
            {
                float x=R(-10,10),z=R(-10,10);
                if(Abs(x-Creek(z))<1)continue;
                var a=Land(x,z)+Up(.006f);
                float r=Vector2.Distance(new(x,z),Vector2.zero);
                float size=R(.04f,.15f);
                var dir=Rad(i*2.4f)*size;
                var side=Vector3.Cross(dir,Vector3.up)*.29f;
                mulch.Quad(a,a+dir*.46f+side+Up(.008f),a+dir,a+dir*.6f-side,Tone(i%3==0?0x755130:0xab7e42,.46f));
                if(i%5==0) mulch.Tube(a,a+dir*2,.009f,.005f,Tone(0x685541),4);
                if(r<1.54f || (Abs(x)<1.19f && z<0) || Vector3.Distance(a,new(-3.39f,0,-1.23f))<1f) continue;
                if(i%27==0 && r>2.6f)
                {
                    float s=R(.09f,.49f);
                    stones.Oval(a,new(s,s*.68f,s*1.3f),Tone(0x727267,.28f),10,6,Quaternion.Euler(R(-18,18),i,0));
                }
                if(i%33==0)
                    for(int j=0;j<8;j++) Frond(ferns,a,j*2.399f,R(.21f,.72f));
                if(PerlinNoise(x*.75f+30,z*.75f+30)<.41f)continue;
                for(int j=0;j<13;j++)
                {
                    var v=Rad(j*2.4f+i);var p=a+v*R(.02f,.15f)-Up(.018f);
                    var b=p+Up(R(.075f,.31f))+v*.14f;
                    Vector3 mid=(p+b)*.5f+Up(.04f),w=Vector3.Cross(v,Vector3.up)*R(.009f,.029f);
                    herbs.Quad(p,mid+w,b,mid-w,Tone(0x839444,.34f));
                }
            }
            Shape("Scree",stones,rock); Shape("Fallen leaves",mulch,plain,null,false);
            Shape("Bracken",ferns,leaf,null,false);Shape("Wood sedge",herbs,leaf,null,false);
        }
        static GameObject Stand(int variety)
        {
            bool close=variety<2;
            float r=variety==1?.63f:.39f, h=R(8.8f,12.7f);
            var wood=new Forms(); var green=new Forms();
            Trunk(wood,r,h,close?21:9);
            for(int i=0;i<(close?14:7);i++)
            {
                var v=Rad(i*2.399f+variety);
                float height=h*R(.34f,.91f);
                var p=Up(height);
                var b=p+v*R(1.3f,3.4f)+Up(R(.65f,2.13f));
                var mid=Vector3.Lerp(p,b,.46f)+Up(R(-.32f,.18f));
                wood.Tube(p,mid,r*.38f,.083f,Tone(0x665343),7);
                wood.Tube(mid,b,.09f,.016f,Tone(0x635342),6);
                var fork=mid+Rad(i*2.399f+variety+.77f)*1.27f+Up(.83f);
                wood.Tube(mid,fork,.068f,.013f,Tone(0x5a5041),5);
                SprayLeaves(green,b,close?92:34,1.47f);
                if(close)SprayLeaves(green,fork,45,1);
            }
            var go=Shape("Old elm "+variety,wood,bark);
            Shape("Crown "+variety,green,leaf,go.transform,false);
            if(close)
            {
                var body=go.AddComponent<CapsuleCollider>();body.height=h;body.center=Up(h*.5f);body.radius=r;
                go.AddComponent<ForestTree>().diameter=r*2+.09f;
            }
            return go;
        }
        static void Trunk(Forms wood,float width,float height,int count)
        {
            Vector3 Point(int i,int j)
            {
                i%=count;
                float y=j==0?-.22f:j==1?.43f:(j-1)*height/7;
                return Rad(i*PI*2/count)*width*((j==0?1.34f:1)-.81f*y/height+.072f*Sin(i*35+j))+
                    Up(y)+new Vector3(.061f*y*Sin(.4f*y),0,.021f*y);
            }
            for(int i=0;i<count;i++)
            {
                for(int j=0;j<8;j++)
                    wood.Quad(Point(i,j),Point(i,j+1),Point(i+1,j+1),Point(i+1,j),Tone(0x826c54,.17f));
                if(i%3==0)
                    wood.Tube(Up(width*1.7f),Rad(i*2*PI/count)*width*2.65f-Up(.041f),width*.47f,width*.11f,Tone(0x70573e),7);
            }
        }
        static void SprayLeaves(Forms leaves,Vector3 p,int count,float span)
        {
            for(int i=0;i<count;i++)
            {
                Vector3 v=Random.insideUnitSphere;
                var center=p+Vector3.Scale(v,new(span,span*.57f,span));
                var d=Rad(i*2.399f)*R(.22f,.53f)+Up(R(-.18f,.19f));
                var w=Vector3.Cross(d,Vector3.up)*.59f+Up(R(-.16f,.16f));
                leaves.Quad(center-d,center+w,center+d,center-w,Tone(v.y>0?0x83983f:0x4b682c,.35f));
            }
        }
        static void Forest()
        {
            var cluster=Node("Forest edge");
            GameObject[] trees=new GameObject[4];
            for(int i=0;i<4;i++)
            {
                var go=Stand(i);
                go.transform.SetParent(cluster.transform);
                go.transform.position=Land(0,12+i);
                trees[i]=Pack(go);
            }
            for(int band=0;band<4;band++)
            {
                int total=band==0?21:band==1?32:48;
                for(int i=0;i<total;i++)
                {
                    var radial=Rad(2*PI*(i+.4f*band)/total+R(-.056f,.056f));
                    var p=radial*(6.73f+band*3.06f+R(-.82f,.72f));
                    if(Abs(p.x-Creek(p.z))<.98f || Vector3.Distance(p,new(-6,0,1))<2.42f)continue;
                    int species=band<2?i%2:2+i%2;
                    var t=Instance(trees[species],cluster.transform,Land(p.x,p.z)).transform;
                    t.rotation=Quaternion.Euler(R(-4,4),R(0,360),R(-4,4));
                    t.localScale=Vector3.one*R(.79f,1.25f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                }
            }
            var barrier=new GameObject("Thicket boundary");
            for(int i=0;i<24;i++)
            {
                var o=Node("Edge",barrier.transform,Rad(i*PI/12)*10.5f);
                o.transform.rotation=Quaternion.LookRotation(Rad(i*PI/12));
                o.AddComponent<BoxCollider>().size=new(2.92f,8,1);
            }
        }
        static void Shelter()
        {
            var poles=new Forms(); var reed=new Forms(); var line=new Forms();
            Vector3 Edge(float x,float z,float t)=>new(x*t,2.92f*(1-t),z);
            for(int sign=-1;sign<=1;sign+=2)
            {
                for(int j=-2;j<=2;j++)
                    poles.Tube(Edge(1.94f*sign,j,-.082f),Edge(1.94f*sign,j,1.02f),.071f,.109f,Ink(0x754929),9);
                for(int i=0;i<108;i++)
                {
                    float x=2.08f*sign, z=(i-54)*.04f;
                    reed.Tube(Edge(x,z,.03f),Edge(x,z,1),.076f,.099f,Tone(0x997044),5);
                    for(int j=0;j<5;j++)
                    {
                        var a=Edge(x,z,j*.19f)+Up(.16f);
                        var b=Edge(x+sign*R(.085f,.245f),z+R(-.052f,.052f),j*.19f+R(.206f,.302f))+Up(.13f);
                        reed.Tube(a,b,.046f,.024f,Tone(0xaa874e,.29f),5);
                    }
                }
                for(int j=0;j<5;j++)
                {
                    var a=Edge(2.27f*sign,-2.22f,j*.19f+.094f)+Up(.204f);
                    line.Tube(a,a+Vector3.forward*4.44f,.032f,.036f,Ink(0x6d512e),7);
                }
                for(int i=0;i<27;i++)
                {
                    float x=sign*(.52f+.053f*i);
                    reed.Tube(new(x,0,-2),new(x,(2.06f-Abs(x))*1.47f,-2),.046f,.042f,Tone(0x865c39),6);
                }
                line.Tube(new(sign*.51f,0,-2.07f),new(sign*.51f,2.26f,-2.07f),.081f,.075f,Ink(0x775640));
                poles.Tube(new(sign*1.96f,0,-2.21f),new(-sign*.31f,3.47f,-2.21f),.11f,.08f,Ink(0x825d36));
                poles.Tri(new(0,3,-1.92f),new(2*sign,0,-1.92f),new(0,0,-1.92f),Ink(0x170f08));
            }
            poles.Tube(new(0,3,-2.43f),new(0,3,2.42f),.154f,.119f,Ink(0x705132));
            var hut=Shape("Reed shelter",poles,plain);
            Shape("Bound straw",reed,plain,hut.transform);
            Shape("Roof battens",line,bark,hut.transform);
            hut.transform.SetPositionAndRotation(new(-6.25f,0,1.65f),Quaternion.Euler(0,-39,0));
            Farm.Solid(hut,Up(1.31f),new(4.14f,2.78f,4.22f));
            Pack(hut);
            var stones=new Forms(); var logs=new Forms();
            for(int i=0;i<13;i++)
            {
                Vector3 p=Rad(i*2*PI/13)*.505f;
                stones.Oval(p+Up(.055f),new(.158f,R(.104f,.175f),.17f),Tone(0x817061,.39f),9,5);
                logs.Tube(p*.77f,Up(.35f)-p*.22f,.057f,.039f,Tone(0x492817),6);
            }
            var hearth=Shape("Hearth",stones,rock); hearth.transform.position=new(-3.39f,0,-1.23f);
            Shape("Kindling",logs,plain,hearth.transform);
            var flames=new Forms();
            for(int i=0;i<18;i++)
            {
                var a=Rad(i*2.39f)*R(.04f,.27f);
                flames.Tube(a+Up(.034f),a*.47f+Up(R(.24f,.71f)),.09f,.003f,Ink(i%3==0?0xffbf5c:0xff6021),6);
            }
            Shape("Flame",flames,glow,hearth.transform,false);
            var light=Node("Firelight",hearth.transform,Up(.52f)).AddComponent<Light>();
            light.type=LightType.Point;light.shadows=LightShadows.None;light.color=Ink(0xff8e37);light.range=3;
            Pack(hearth);
        }
    }
}