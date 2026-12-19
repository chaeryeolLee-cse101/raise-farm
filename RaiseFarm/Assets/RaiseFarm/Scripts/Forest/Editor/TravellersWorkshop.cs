using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;

namespace RaiseFarm.Forest
{
    public static partial class ForestWorkshop
    {
        // Profiles are in metres around the hip, shoulder or knee pivots.
        static void Ringwork(Forms f,Color cloth,(float y,float width,float depth)[] sections,float folds=.04f)
        {
            const int n=23;
            Vector3 At(int i,int k)
            {
                var (y,x,z)=sections[k];
                float a=i*2*PI/n;
                float d=1+folds*(Sin(7*a+.6f*y)+.46f*Sin(13*a+1.9f*y));
                return new Vector3(Sin(a)*x*d,y,Cos(a)*z*d);
            }
            for(int i=0;i<n;i++)
            {
                for(int k=0;k<sections.Length-1;k++)
                    f.Quad(At(i,k),At(i+1,k),At(i+1,k+1),At(i,k+1),cloth*R(.94f,1.05f));
                f.Tri(Up(sections[0].y),At(i+1,0),At(i,0),cloth*.61f);
                int last=sections.Length-1;
                f.Tri(Up(sections[last].y),At(i,last),At(i+1,last),cloth*.86f);
            }
        }
        static Forms Traveller(int i,Color dyed,Color skin)
        {
            var f=new Forms();
            var trim=Ink(0xb3905c);
            var leather=Ink(0x553521);
            var hair=Ink(i==1?0x362518:0x241d1b);
            float hem=i%2==0?-.184f:-.27f;
            Ringwork(f,dyed,new[]{(hem,.22f,.159f),(-.08f,.195f,.147f),(.052f,.168f,.125f),
                (.095f,.157f,.124f),(.166f,.174f,.13f),(.315f,.182f,.143f),(.408f,.222f,.123f),
                (.47f,.185f,.095f),(.513f,.084f,.072f)},.061f);
            Ringwork(f,trim,new[]{(hem-.008f,.22f,.16f),(hem+.017f,.222f,.161f)});
            Ringwork(f,leather,new[]{(.048f,.18f,.139f),(.118f,.175f,.136f)});
            f.Tube(Up(.45f),Up(.618f),.074f,.061f,skin,15);
            for(int sign=-1;sign<=1;sign+=2)
            {
                var a=new Vector3(sign*.076f,.495f,.038f);
                var b=new Vector3(-sign*.047f,.329f,.148f);
                f.Tube(a,b,.017f,.012f,trim,8);
                f.Tube(b,b-Up(.127f),.008f,.003f,trim,5);
                for(int t=0;t<4;t++)
                {
                    float x=sign*(.17f+t*.005f);
                    f.Tube(new(x,.453f,.086f),new(x,.089f,.064f),.006f,.005f,leather);
                }
            }
            if(i!=2)
            {
                f.Oval(new(-.16f,.008f,.104f),new(.076f,.098f,.047f),leather,13,8);
                // Carrying frame with a tightly rolled sleeping mat and lashings.
                f.Oval(new(0,.288f,-.172f),new(.161f,.209f,.11f),Ink(0x785432),16,8);
                f.Tube(new(-.234f,.49f,-.161f),new(.234f,.49f,-.161f),.082f,.08f,Ink(0x9b865c),17);
                for(int s=-1;s<=1;s+=2)
                    f.Tube(new(.133f*s,.49f,-.161f),new(.154f*s,.49f,-.161f),.085f,.086f,leather,12);
            }
            // Curved jaw, brow and cheeks with dark hair tied behind the crown.
            f.Oval(new(0,.675f,0),new(.117f,.142f,.118f),skin,22,15);
            f.Oval(new(0,.618f,.029f),new(.097f,.092f,.092f),skin,22,13);
            f.Oval(new(0,.666f,.112f),new(.016f,.041f,.019f),skin,11,8);
            f.Oval(new(0,.641f,.127f),new(.021f,.015f,.014f),skin,11,7);
            f.Oval(new(0,.602f,.12f),new(.026f,.0058f,.005f),skin*.55f,10,6);
            for(int side=-1;side<=1;side+=2)
            {
                f.Oval(new(.046f*side,.678f,.109f),new(.015f,.0065f,.005f),hair,13,6);
                f.Tube(new(.024f*side,.7f,.116f),new(.072f*side,.696f,.091f),.006f,.003f,hair,6);
                f.Oval(new(.112f*side,.653f,0),new(.016f,.033f,.019f),skin,10,7);
            }
            f.Oval(new(0,.743f,-.028f),new(.134f,.109f,.151f),hair,19,10);
            f.Oval(new(0,.666f,-.073f),new(.119f,.101f,.078f),hair,16,10);
            for(int k=0;k<58;k++)
            {
                float a=k*.10833f;float v=Cos(a);
                var p=new Vector3(.104f*Sin(a),.773f,.12f*v-.021f);
                var q=new Vector3(.109f*Sin(a),.672f+v*.055f,.123f*v-.012f);
                f.Tube(p,q,.019f,.008f,hair*R(.85f,1.23f),5);
                if(v<.06f)f.Tube(q,q-Up(R(.061f,.136f)),.013f,.002f,hair,5);
            }
            if(i!=2)
            {
                f.Oval(new(0,.83f,-.089f),new(.075f,.068f,.081f),hair,15,8);
                f.Tube(new(0,.791f,-.089f),new(0,.804f,-.089f),.078f,.073f,leather,13);
            }
            return f;
        }
        public static string ClotheGatherers()
        {
            var j=Current();
            var state=Random.state;
            try
            {
                Random.InitState(975);
                var cloth=LayerMat("Hemp and leather",Mat("Reed fibres"),14);
                int index=0;
                foreach(var a in j.family)
                {
                    int n=index++;
                    var dye=Ink(new[]{0x915531,0x485f55,0xaf8753,0x755043}[n]);
                    var skin=Ink(new[]{0xa76747,0xb87b53,0xbc855d,0x986040}[n]);
                    var leather=Ink(0x543722);
                    void Dress(Transform bone,string title,Forms form)
                    {
                        var mesh=bone.GetComponent<MeshFilter>();
                        mesh.sharedMesh=Detail(title+" "+n,form);
                        AssignField(bone.GetComponent<MeshRenderer>(),cloth);
                        EditorUtility.SetDirty(mesh);
                        if(PrefabUtility.IsPartOfPrefabInstance(mesh))PrefabUtility.RecordPrefabInstancePropertyModifications(mesh);
                    }
                    Dress(a.chest,"Tunic",Traveller(n,dye,skin));
                    Transform Split(Transform limb,bool arm,int side)
                    {
                        var upper=new Forms();
                        var far=new Forms();
                        if(arm)
                        {
                            upper.Oval(Up(-.028f),new(.086f,.092f,.09f),dye,15,8);
                            Ringwork(upper,dye,new[]{(-.295f,.062f,.069f),(-.21f,.079f,.079f),(-.09f,.081f,.082f),(.017f,.065f,.074f)});
                            Ringwork(upper,leather,new[]{(-.299f,.065f,.071f),(-.265f,.076f,.077f)});
                            far.Oval(Vector3.zero,new(.058f,.06f,.063f),skin,12,7);
                            Ringwork(far,skin,new[]{(-.25f,.032f,.036f),(-.175f,.037f,.044f),(-.07f,.055f,.061f),(0f,.058f,.061f)},.01f);
                            Ringwork(far,leather,new[]{(-.252f,.035f,.039f),(-.184f,.043f,.048f)});
                            far.Oval(Up(-.286f),new(.031f,.057f,.048f),skin,12,8);
                            for(int k=0;k<4;k++)
                            {
                                var p=new Vector3(0,-.308f,.03f-k*.019f);
                                far.Tube(p,p+new Vector3(-.019f*side,-.058f,.006f),.012f,.008f,skin,6);
                            }
                            far.Tube(new(-.014f*side,-.274f,.026f),new(-.044f*side,-.33f,.041f),.015f,.012f,skin,7);
                        }
                        else
                        {
                            Ringwork(upper,leather,new[]{(-.416f,.064f,.075f),(-.354f,.077f,.077f),(-.15f,.1f,.098f),(0f,.103f,.107f)});
                            far.Oval(Vector3.zero,new(.062f,.067f,.067f),leather,13,7);
                            Ringwork(far,Ink(0x705238),new[]{(-.36f,.048f,.058f),(-.26f,.048f,.057f),(-.125f,.063f,.073f),(0f,.059f,.066f)});
                            for(int k=1;k<=5;k++)
                            {
                                float y=-.31f+k*.036f;
                                far.Tube(Up(y),Up(y+.016f),.061f+.0029f*k,.062f+.0029f*k,leather,10);
                            }
                            far.Oval(new(0,-.365f,.046f),new(.064f,.052f,.136f),Ink(0x443025),15,8);
                        }
                        string name=arm?"Elbow":"Knee";
                        var joint=limb.Find(name);
                        if(!joint)
                        {
                            joint=new GameObject(name).transform;
                            joint.SetParent(limb,false);
                            joint.gameObject.AddComponent<MeshFilter>();
                            joint.gameObject.AddComponent<MeshRenderer>();
                        }
                        joint.localPosition=Up(arm?-.296f:-.415f);
                        Dress(limb,limb.name+" fitted",upper);
                        Dress(joint,limb.name+" bend",far);
                        return joint;
                    }
                    a.kneeA=Split(a.legA,false,1);
                    a.kneeB=Split(a.legB,false,-1);
                    a.elbowA=Split(a.armA,true,1);
                    a.elbowB=Split(a.armB,true,-1);
                    EditorUtility.SetDirty(a);
                    if(PrefabUtility.IsPartOfPrefabInstance(a))PrefabUtility.RecordPrefabInstancePropertyModifications(a);
                }
                var scene=j.gameObject.scene;
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                return EditorSceneManager.SaveScene(scene)?"Fitted "+j.family.Length+" travellers":"Save failed";
            }
            finally{Random.state=state;}
        }
    }
}
