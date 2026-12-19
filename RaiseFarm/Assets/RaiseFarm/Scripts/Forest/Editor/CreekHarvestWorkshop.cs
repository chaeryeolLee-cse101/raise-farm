using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;

namespace RaiseFarm.Forest
{
    public static partial class ForestWorkshop
    {
        // Flat sides on either side of a bowed spine catch the light separately.
        static void Blade(Forms f,Vector3 start,Vector3 dir,float spread,float reach,float width,Color c,float droop)
        {
            var side=Vector3.Cross(dir,Vector3.up);
            float twist=R(-.96f,.96f);
            Vector3 Row(float u)=>start+dir*(spread*Pow(u,1.61f))+Up(reach*u*(1-droop*u*u))
                +side*(.09f*spread*Sin(u*3.71f)*twist);
            Vector3 Flat(float u)
            {
                var t=Row(u+.005f)-Row(u);
                return Quaternion.AngleAxis(63*twist*u,t.normalized)*side*(width*(.49f+.52f*Sin(PI*u)-.47f*u*u));
            }
            Vector3 Ridge(float u)=>Row(u)+(Vector3.up-dir)*(.23f*width*Sin(PI*u));
            for(int k=0;k<7;k++)
            {
                float a=k/7f,b=(k+1)/7f;
                var p=Row(a);var q=Row(b);
                var mid=Ridge(a);var tip=Ridge(b);
                var color=Color.Lerp(c*.49f,c*1.12f,Sqrt(a));
                f.Quad(p-Flat(a),mid,tip,q-Flat(b),color);
                f.Quad(mid,p+Flat(a),q+Flat(b),tip,color*.88f);
            }
        }

        static Forms Foxtails(int count,bool ripe)
        {
            var f=new Forms();
            for(int i=0;i<count;i++)
            {
                var dir=Rad(i*2.4f+R(-.39f,.39f));
                float height=R(.72f,.99f);
                var start=dir*R(.032f,.19f)-Up(.038f);
                var lean=dir*R(.08f,.185f);
                Vector3 At(float u)=>start+lean*u*u+Up(height*u);
                for(int b=0;b<5;b++)
                {
                    float u=b*.2f;
                    f.Tube(At(u),At(u+.2f),.0059f-.0029f*u,.0054f-.0029f*u,Tone(0xb6a956,.13f),5);
                    Blade(f,At(u+.071f),Rad(PI*b+i*2.651f+R(-.54f,.54f)),R(.19f,.36f),R(.19f,.38f),
                        R(.012f,.022f),Tone(b<2?0x757338:0x949d44,.19f),R(.58f,1.36f));
                }
                var head=At(1);
                var tilt=dir*R(.107f,.205f);
                var crown=Tone(ripe?0xe7b45e:0xceaa56,.19f);
                Vector3 Ear(float u)=>head+tilt*u+Up(.14f*Sin(1.94f*u));
                for(int k=0;k<14;k++)
                {
                    float t=k/14f;
                    var p=Ear(t);
                    f.Tube(p,Ear(t+.072f),.010f,.008f,crown*.86f,5);
                    for(int s=0;s<3;s++)
                    {
                        var d=Rad(k*2.4f+s*2.094f);
                        var u=Vector3.Cross(d,Vector3.up);
                        float size=(.55f+.53f*Sin(PI*t))*R(.77f,1.27f);
                        var q=Vector3.Lerp(p,Ear(t+.11f),.63f)+d*.014f*size;
                        var shade=crown*R(.77f,1.19f);
                        f.Oval(q,new Vector3(.009f,.012f,.008f)*size,shade,5,3,
                            Quaternion.FromToRotation(Vector3.up,(q-p).normalized));
                        var bristle=q+(q-p)*.86f+Up(.023f);
                        f.Tri(q-u*.0035f,q+u*.0035f,bristle,shade*1.12f);
                    }
                }
            }
            return f;
        }

        static Forms Rushes()
        {
            var f=new Forms();
            for(int i=0;i<49;i++)
            {
                float z=R(-4.14f,-1.86f);
                float x=Creek(z)-R(1.05f,1.36f);
                var origin=new Vector3(x,Ground(x,z)-.039f,z);
                float height=R(.19f,.56f);
                var hue=Tone(i%4==0?0x998041:0x747f3f,.24f);
                for(int k=0;k<6;k++)
                    Blade(f,origin,Rad(k*2.4f+i*.36f),R(.08f,.225f),height*R(.79f,1.29f),
                        R(.006f,.012f),hue,R(.06f,.67f));
                if(i%4!=1)continue;
                var a=origin+Up(height*1.36f)+Rad(i)*.13f;
                var up=(a-origin).normalized;
                f.Tube(origin,a,.0041f,.0029f,Ink(0xa5a660),5);
                f.Tube(a,a+.123f*up,.004f,.001f,hue*1.16f,4);
                for(int k=0;k<23;k++)
                {
                    var p=a+up*(k*.005f);
                    var tip=p+up*.036f+Rad(k*2.4f)*.021f;
                    f.Tube(p,tip,.0036f,.0001f,Tone(0xbb955a,.19f),4,false);
                }
            }
            return f;
        }

        public static string CreekHarvest()
        {
            var state=Random.state;
            var j=Current();
            int changes=0;
            try
            {
                Random.InitState(16085);
                var rushes=Detail("Marsh blades",Rushes());
                var wild=Detail("Bending millet",Foxtails(5,false));
                var tame=Detail("Heavy millet",Foxtails(9,true));
                var harvest=LayerMat("Silk and chaff",Mat("Fronds"),13);
                harvest.SetFloat("_Wind",.017f);
                harvest.enableInstancing=true;
                EditorUtility.SetDirty(harvest);
                foreach(var root in j.gameObject.scene.GetRootGameObjects())
                foreach(var m in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    Mesh asset=m.name switch {
                        "Wild millet"=>rushes,"Wild foxtail"=>wild,"Cultivated foxtail"=>tame,
                        "Chosen stock"=>tame,"Reed heads"=>m.sharedMesh,_=>null
                    };
                    if(!asset)continue;
                    m.sharedMesh=asset;
                    var r=m.GetComponent<MeshRenderer>();
                    AssignField(r,harvest);
                    EditorUtility.SetDirty(m);
                    if(PrefabUtility.IsPartOfPrefabInstance(m))PrefabUtility.RecordPrefabInstancePropertyModifications(m);
                    changes++;
                }
                var scene=j.gameObject.scene;
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                return EditorSceneManager.SaveScene(scene)?changes+" millet and grass meshes saved":"Save failed";
            }
            finally {Random.state=state;}
        }
    }
}
