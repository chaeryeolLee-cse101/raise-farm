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
        static Material Mat(string s)=>AssetDatabase.LoadAssetAtPath<Material>(Kit+s+".mat");
        static GameObject Model(string s)=>AssetDatabase.LoadAssetAtPath<GameObject>(Folder+s+".prefab");
        static Journey Current()
        {
            if(EditorSceneManager.GetActiveScene().path!=Scene || Application.isPlaying)throw new System.InvalidOperationException();
            plain=Mat("Fibre");gear=Mat("Flint");leaf=Mat("Fronds");rock=Mat("Mottled");bark=Mat("Elm");
            return GameObject.Find("Forager").GetComponent<Journey>();
        }
        static string Keep(Journey j)
        {
            EditorUtility.SetDirty(j.plan);EditorUtility.SetDirty(j);
            var scene=j.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();
            return EditorSceneManager.SaveScene(scene)?"Saved "+j.plan.steps.Length+" steps":"Save failed";
        }
        static GameObject GrainClump(string title,int n,Transform parent)
        {
            var m=new Forms();
            for(int i=0;i<n;i++)
            {
                var d=Rad(i*2.4f);var a=d*R(.04f,.21f);var b=a+Up(R(.74f,1.12f))+d*R(.03f,.19f);
                m.Tube(a,b,.012f,.006f,Tone(0xabaa54),5);
                var tip=b+.13f*d+Up(.172f);
                for(int k=0;k<7;k++)
                {
                    var l=Vector3.Lerp(a,b,.18f+k*.102f);var dir=Rad(i+3.5f*k);
                    var w=Vector3.Cross(dir,Vector3.up)*.041f;
                    var joint=l+dir*.16f+Up(.12f);
                    Color c=Tone(0x8c9e39);
                    m.Tri(l,joint+w,joint-w,c);m.Tri(joint-w,joint+w,l+dir*.35f+Up(.048f),c);
                    var pt=Vector3.Lerp(b,tip,k/7f)+.012f*dir;
                    m.Oval(pt,new(.034f,.054f,.035f),Tone(0xebbb5a),5,3);
                }
            }
            return Shape(title,m,leaf,parent);
        }
        static GameObject Bed(Transform parent)
        {
            var t=Node("Seed bed",parent).transform;
            var f=t.gameObject.AddComponent<FieldBed>();
            GameObject Layer(string title,int tint,float width,float y,int rim=0)
            {
                var m=new Forms();
                m.Oval(Up(y),new(width,.038f,width*.91f),Ink(tint),18,5);
                for(int i=0;i<rim;i++)
                    m.Oval(Rad(i*2*PI/rim)*width+Up(.068f),new(.088f,R(.044f,.095f),.079f),Tone(0x704a32),7,4);
                var o=Shape(title,m,plain,t,false);o.SetActive(false);return o;
            }
            f.hollow=Layer("Dibble hole",0x301d11,.208f,.038f,14);
            f.seed=Layer("Sown millet",0xffdb77,.047f,.087f);
            f.cover=Layer("Packed soil",0x8c5430,.36f,.056f);
            f.wet=Layer("Moist soil",0x412a1f,.47f,.054f);
            f.millet=GrainClump("Cultivated foxtail",8,t).transform;
            f.millet.gameObject.SetActive(false);
            return Pack(t.gameObject);
        }
        public static string Sowing()
        {
            if(Current())return "Already set";
            var j=GameObject.Find("Forager").AddComponent<Journey>();var a=j.GetComponent<AxeLesson>();
            var plan=ScriptableObject.CreateInstance<ValleyPlan>();
            plan.steps=new Goal[]{
                new(Gather,"개울가에서 조 이삭 훑기",10),new(Store,"움막 옆에 낟알 모으기"),new(Sleep,"모닥불 곁에서 자기"),
                new(Discover,"바구니 옆의 새싹 살펴보기"),new(Dig,"손으로 구멍 파기",3),new(Sow,"씨앗 놓기",3),new(Cover,"흙 덮기",3),
                new(Fetch,"개울에서 물 뜨기"),new(Water,"밭에 물 주기",3),new(Ripen,"기다리거나 모닥불에서 자기"),new(Reap,"첫 이삭 거두기",3),
                new(Complete,"첫 수확을 마쳤어요")
            };
            j.plan=Save(plan,"Valley progression.asset");
            Random.InitState(228);
            j.beds=new FieldBed[9];
            for(int i=0;i<3;i++)
            {
                var soil=GameObject.Find("Earth "+(i+1)).transform;
                soil.position=new((i-1)*1.5f,.01f,-1.64f);
                if(i==0)Bed(soil);else Instance(Model("Seed bed"),soil,default);
                j.beds[i]=soil.GetComponentInChildren<FieldBed>();
            }
            var brook=GameObject.Find("Wild millet").transform;
            j.wild=Node("Harvest bank").transform;
            j.creek=Node("Drinking place",j.wild,new(3.15f,0,-2.38f)).transform;
            j.stalks=new Transform[5];
            for(int i=0;i<5;i++)
            {
                var o=i==0?GrainClump("Wild foxtail",4,j.wild):Instance(Model("Wild foxtail"),j.wild,default);
                if(i==0)Pack(o);
                float z=-3.9f+.4f*i;
                o.transform.position=new(Creek(z)-.99f,Ground(Creek(z)-.99f,z),z);
                o.transform.localScale=Vector3.one*R(.76f,1);
                j.stalks[i]=o.transform;
            }
            var b=new Forms();
            for(int i=0;i<26;i++)
            {
                float h=.018f*i,r=.24f+.083f*Sin(i*.09f);
                for(int k=0;k<32;k++)
                    b.Tube(Rad(k*PI/16)*r+Up(h),Rad((k+1)*PI/16)*r+Up(h),.014f,.014f,Tone(0xae7440),5,false);
            }
            for(int k=0;k<18;k++)b.Tube(Rad(k*PI/9)*.24f,Rad(k*PI/9)*.329f+Up(.45f),.019f,.014f,Tone(0x976338),5);
            b.Oval(Up(.034f),new(.242f,.03f,.242f),Ink(0x553a21));
            j.basket=Shape("Wicker basket",b,plain).transform;
            var grains=new Forms();grains.Oval(Up(.34f),new(.308f,.108f,.31f),Ink(0xd4a354),16);
            for(int i=0;i<70;i++)grains.Oval(Rad(i)*R(.02f,.219f)+Up(R(.426f,.445f)),new(.019f,.012f,.025f),Tone(0xe1bf76),6,3);
            j.grainPile=Shape("Millet store",grains,plain,j.basket).transform;
            j.grainPile.gameObject.SetActive(false);
            Pack(j.basket.gameObject);j.basket.position=new(-3.88f,0,.33f);
            var shoot=new Forms();
            for(int i=0;i<9;i++)shoot.Oval(Up(.142f)+Rad(5*i)*.058f,new(.04f,.168f,.018f),Tone(0xa7d446),7,4,Quaternion.Euler(26,i*135,5));
            j.sprout=Shape("Volunteer seedling",shoot,leaf).transform;
            j.sprout.position=new(-3.22f,0,.25f);j.sprout.gameObject.SetActive(false);
            j.fire=a.fire.transform;
            var flesh=Ink(0xb57045);
            var m=new Forms();m.Tube(new(.075f,-.19f,-.16f),Vector3.zero,.055f,.038f,flesh,12);
            m.Oval(new(0,0,.03f),new(.052f,.028f,.061f),flesh,10);
            for(int i=0;i<4;i++)
            {
                var root=new Vector3(-.032f+.021f*i,0,.054f);var tip=root+new Vector3(-.002f,.031f,.084f-.005f*i);
                m.Tube(root,tip,.013f,.009f,flesh,8);m.Oval(tip,Vector3.one*.009f,flesh);
            }
            m.Tube(new(-.026f,0,.015f),new(-.059f,.045f,.069f),.018f,.012f,flesh);
            m.Tube(new(.011f,-.03f,-.026f),new(.019f,-.05f,-.045f),.043f,.046f,Ink(0x543924),12);
            j.hand=Shape("Gathering hand",m,gear,j.transform.Find("Gaze"),false).transform;
            var w=new Forms();w.Oval(new(0,.027f,.062f),new(.038f,.009f,.053f),Ink(0x7db7bc),14,4);
            j.water=Shape("Handful of water",w,gear,j.hand,false).transform;j.water.gameObject.SetActive(false);
            Pack(j.hand.gameObject);j.hand.localPosition=new(.13f,-.14f,.28f);
            a.axe.gameObject.SetActive(false);
            return Keep(j);
        }
    }
}