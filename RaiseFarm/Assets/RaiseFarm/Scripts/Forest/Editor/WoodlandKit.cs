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
        static ForestTree Hero()
        {
            var root=Node("First elm");
            var tree=root.AddComponent<ForestTree>();
            tree.diameter=.68f;
            var stump=new Forms();
            stump.Tube(Up(-.06f),Up(.434f),.404f,.34f,Ink(0x78604b),32);
            for(int j=0;j<15;j++)
                stump.Tube(Up(.306f),Rad(j*2.39f)*R(.54f,1.13f)-Up(.04f),.157f,.031f,Tone(0x6e5942),8);
            Shape("Root flare",stump,bark,root.transform);
            var rings=new Forms();
            for(int k=0;k<13;k++)
                rings.Tube(Up(.434f+.0007f*k),Up(.435f+.0007f*k),.311f-.023f*k,.31f-.023f*k,Tone(0xd69959,.15f),32);
            for(int i=0;i<25;i++)
            {
                var v=Rad(i*2.39f)*R(.12f,.298f);
                rings.Tube(v+Up(.433f),v*.97f+Up(R(.45f,.583f)),R(.017f,.041f),.003f,Tone(0xe0b87d),5);
            }
            Shape("Stump heartwood",rings,plain,root.transform);
            var block=root.AddComponent<CapsuleCollider>();block.height=.81f;block.radius=.38f;block.center=Up(.047f);
            tree.bole=Node("Hinge",root.transform,Up(.65f)).transform;
            var wood=new Forms(); var green=new Forms();var twigs=new Forms();
            wood.Tube(Up(.214f),Up(4.3f),.34f,.206f,Ink(0x86715c),32);
            for(int j=0;j<50;j++)
            {
                var v=Rad(j*2*PI/50);
                wood.Tube(Up(.218f)+v*.331f,Up(4.1f)+v*.207f,R(.012f,.025f),.009f,Tone(0x75624b,.22f),5);
            }
            Shape("Main stem",wood,bark,tree.bole);
            tree.crown=Node("Canopy",tree.bole,Up(3.72f)).transform;
            twigs.Tube(Vector3.zero,Up(3.47f),.235f,.065f,Ink(0x795738),11);
            for(int j=0;j<14;j++)
            {
                var p=Up(j*.191f);
                var v=Rad(j*2.4f);
                var branch=p+v*R(1.18f,2.43f)+Up(R(.85f,1.79f));
                twigs.Tube(p,branch,.146f,.041f,Tone(0x674b36),9);
                twigs.Tube((p+branch)*.5f,branch+Vector3.Cross(v,Vector3.up),.08f,.03f,Tone(0x806344),7);
                SprayLeaves(green,branch,135,1.85f);
            }
            Shape("Elm limbs",twigs,bark,tree.crown);
            Shape("Sun canopy",green,leaf,tree.crown);
            var shell=Node("Standing timber",root.transform);
            var cap=shell.AddComponent<CapsuleCollider>();cap.height=5;cap.radius=.34f;cap.center=Up(2.5f);
            tree.standing=cap;
            tree.notch=Node("Cut direction",root.transform).transform;
            tree.cutFaces=new GameObject[6];
            for(int j=0;j<=5;j++)
            {
                var cut=new Forms();var outside=new Forms();
                Vector3 P(int i,int row)
                {
                    float theta=i*PI/24;
                    Vector3 c=Rad(theta)*.34f;
                    float depth=Max(0,c.z-(.329f-j*.063f));
                    float y=row switch {0=>.43f,1=>.65f-.44f*depth,2=>.65f,3=>.65f+.54f*depth,_=>.87f};
                    if(row==2)c.z-=depth;
                    return c+Up(y);
                }
                for(int i=0;i<48;i++) for(int k=0;k<4;k++)
                {
                    var skin=k==0 || k==3;
                    (skin?outside:cut).Quad(P(i,k),P(i,k+1),P(i+1,k+1),P(i+1,k),skin?Ink(0x806a55):Tone(k==1?0xffce82:0xa26030));
                }
                var section=Shape("Bark "+j,outside,bark,tree.notch);
                Shape("Chip face "+j,cut,plain,section.transform);
                tree.cutFaces[j]=section; section.SetActive(j==0);
            }
            var marker=new Forms();
            for(int j=0;j<3;j++)for(int k=-1;k<=1;k+=2)
                marker.Bar(new(k*.14f,.032f,.96f+j*.29f),new(0,.032f,1.109f+j*.29f),.026f,Ink(0xfbd68b));
            tree.arrow=Shape("Fall chevrons",marker,glow,tree.notch,false).transform;
            tree.arrow.gameObject.SetActive(false);
            var plot=new Forms();
            for(int i=0;i<32;i++)
            {
                var a=Rad(i*PI/16);var b=Rad((i+1)*PI/16);
                plot.Tri(Up(.035f),a*(.79f+.046f*Sin(i*3)),b*(.79f+.046f*Sin((i+1)*3)),Tone(0x916341,.09f));
            }
            tree.fertileGround=Shape("New planting ground",plot,plain,root.transform,false);
            tree.fertileGround.SetActive(false);
            tree.opening=Node("Opened patch",root.transform).transform;
            Pack(root);
            return tree;
        }
        static Forms Flint()
        {
            var m=new Forms();
            Vector3 Handle(float t)=>new(-.036f*Sin(t*4),t,.042f*t);
            float Radius(float t)=>.034f+.005f*Cos(t*11)+.011f*SmoothStep(0,1,(t-.31f)*10);
            for(int k=0;k<24;k++)
            {
                float t=k*.034f-.222f;
                m.Tube(Handle(t),Handle(t+.034f),Radius(t),Radius(t+.034f),Tone(0x895a35,.075f),13);
            }
            // Shaped stone blade, with separate flake scars along a convex edge.
            Vector3 Ring(int k,int i)
            {
                float a=i*PI/7;
                float[] z={-.104f,-.067f,.073f,.186f,.252f,.292f};
                float[] w={.018f,.051f,.057f,.044f,.022f,.003f};
                float[] h={.041f,.077f,.076f,.095f,.111f,.104f};
                return new(-.033f+w[k]*Cos(a),.467f+Sin(a)*h[k]-.018f*k/5f,z[k]-.036f*Sin(a)*Sin(a)*(k/5f));
            }
            for(int j=0;j<5;j++)for(int k=0;k<14;k++)
            {
                var c=Tone(j==4?0xb3afb0:j==3?0x727779:0x454e52,.21f);
                m.Quad(Ring(j,k),Ring(j,k+1),Ring(j+1,k+1),Ring(j+1,k),c);
                if(j==0) m.Tri(Ring(j,k),Ring(j,k+1),new(-.033f,.467f,-.104f),c);
                if(j==4) m.Tri(Ring(5,k),Ring(5,k+1),new(-.033f,.449f,.285f),c);
            }
            for(int k=0;k<8;k++)
            {
                var pos=Handle(.301f+k*.011f);
                m.Tube(pos,pos+Up(.0106f),.051f,.052f,Tone(0xb99460),14);
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 Band(float t)=>new(-.033f+.057f*Cos(t),.462f+.078f*Sin(t),.009f+(k-3.5f)*.0105f+.021f*Sin(t)*side);
                    for(int j=0;j<20;j++) m.Tube(Band(j*PI/10),Band((j+1)*PI/10),.0059f,.0059f,Tone(side==1?0xac8758:0x87613e,.09f),7,false);
                }
            }
            return m;
        }
        static Transform Tool(Transform parent)
        {
            var m=Flint();
            var axe=Shape("Bound stone axe",m,gear,parent,false);
            axe.transform.localScale=Vector3.one*.39f;
            axe.transform.localPosition=new(.182f,-.197f,.283f);
            axe.transform.localRotation=Quaternion.Euler(20,-36,-9);
            Pack(axe);
            return axe.transform;
        }
        static GameObject Timber(bool small,Transform group)
        {
            var m=new Forms();
            float radius=small?.048f:.215f,len=small?.436f:.557f;
            m.Tube(Up(-len),Up(len),radius,radius*.97f,Ink(0x79593c),16,false);
            if(small)m.Tube(Vector3.zero,new(.18f,.26f,0),.034f,.016f,Tone(0x755338));
            var o=Shape(small?"Bough":"Elm log",m,bark,group);
            var core=new Forms();
            core.Tube(Up(-len),Up(len),radius*.982f,radius*.958f,Ink(0xe3ae68),16);
            Shape(small?"Broken twig":"Split ends",core,plain,o.transform);
            var col=o.AddComponent<CapsuleCollider>();col.radius=radius;col.height=2*len;
            var asset=Pack(o);
            o.SetActive(false);
            return asset;
        }
        static void Beam(Material mat,Transform parent,Vector3 point,float width,float length,float azimuth,string name)
        {
            var m=new Forms();
            m.Quad(new(-1,0,0),new(-.43f,1,0),new(1.57f,1,0),new(1,0,0),Color.white);
            var t=Shape(name,m,mat,parent,false).transform;
            t.localScale=new(width,length,1);
            t.localPosition=point;t.rotation=Quaternion.Euler(0,azimuth,0);
        }
        public static string Bake()
        {
            if(EditorSceneManager.GetActiveScene().isDirty || AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene))
                return "Existing scene or unsaved work";
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            Random.InitState(117);
            Textures();Floor();Understory();Shelter();Forest();
            var target=Hero();
            var hutLight=GameObject.Find("Firelight").GetComponent<Light>();
            var sun=Node("Sun through the canopy").AddComponent<Light>();
            sun.type=LightType.Directional;sun.shadows=LightShadows.Hard;
            sun.transform.rotation=Quaternion.Euler(49,-32,0);
            sun.shadowBias=.42f;sun.shadowNormalBias=.32f;RenderSettings.sun=sun;
            var player=Node("Forager",null,new(0,.037f,-5.1f));
            player.layer=2;
            var camera=Node("Gaze",player.transform,Up(1.56f)).AddComponent<Camera>();
            camera.tag="MainCamera";camera.fieldOfView=65; camera.nearClipPlane=.035f;
            camera.transform.localRotation=Quaternion.Euler(9,0,0);
            camera.gameObject.AddComponent<AudioListener>();
            var walker=player.AddComponent<Walker>();
            player.AddComponent<Foley>();player.AddComponent<Grip>();
            var lesson=player.AddComponent<AxeLesson>();
            lesson.tree=target; lesson.fire=hutLight;
            lesson.axe=Tool(camera.transform);
            lesson.tool=Save(ScriptableObject.CreateInstance<StoneTool>(),"Stone axe.asset");
            var stock=Node("Timber samples");
            lesson.log=Timber(false,stock.transform);lesson.branch=Timber(true,stock.transform);
            var sunbeams=Node("Light through leaves").transform;
            for(int j=0;j<5;j++)
                Beam(ray,sunbeams,new(-3+j*.32f,-.24f,-1.4f+j*.16f),R(.32f,1.4f),8.6f,13,"Early light "+j);
            for(int j=0;j<9;j++)
                Beam(shaft,sunbeams,new(-1.4f+j*.32f,-.62f,R(-1.45f,1.22f)),R(.51f,1.67f),9,7,"Sunbreak "+j);
            lesson.effect=glow;lesson.wood=plain;
            player.AddComponent<ForestHud>();
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene,Scene);
            Finishing();
            var sv=SceneView.lastActiveSceneView;
            if(sv) sv.LookAt(new(0,1.4f,0),Quaternion.Euler(16,-9,0),6.8f);
            return scene.path;
        }
    }
}