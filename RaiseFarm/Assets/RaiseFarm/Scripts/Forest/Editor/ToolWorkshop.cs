using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;

namespace RaiseFarm.Forest
{
    public static partial class ForestWorkshop
    {
        // A continuous, tapered finger curves from the knuckle around the handle.
        static Mesh WrappedGrip()
        {
            var m=new Forms();
            var skin=Ink(0xbd8666);
            m.Oval(new(.048f,.13f,-.003f),new(.052f,.092f,.057f),skin,18,12,Quaternion.Euler(-12,13,-8));
            for(int f=0;f<4;f++)
            {
                float y=.187f-.036f*f;
                float radius=.019f-.001f*f;
                Vector3 Point(float t)
                {
                    float a=t*3.69f+.13f;
                    return new(.06f*Cos(a)-.009f,y+.005f*Sin(a*1.4f),.056f*Sin(a));
                }
                Vector3 Vertex(float t,int side)
                {
                    float a=side*PI/6,b=t*3.69f+.13f;
                    var offset=new Vector3(Cos(b)*Cos(a),Sin(a),Sin(b)*Cos(a));
                    return Point(t)+offset*radius*(1+.073f*Cos(t*PI*5)-.16f*t);
                }
                for(int k=0;k<16;k++)
                for(int r=0;r<12;r++)
                {
                    float u=k/16f,v=(k+1)/16f;
                    m.Quad(Vertex(u,r),Vertex(u,r+1),Vertex(v,r+1),Vertex(v,r),
                        Color.Lerp(skin,Ink(0xd29776),.45f+.37f*Cos(PI*u*6)));
                }
                m.Oval(Point(1),Vector3.one*radius*.89f,Ink(0xbf8260),12,7);
                m.Oval(Point(.94f)+new Vector3(-.014f,0,-.004f),new(.0026f,.010f,.012f),Ink(0xdbab90),10,6,Quaternion.Euler(0,-18,0));
            }
            m.Oval(new(.036f,.155f,-.039f),new(.051f,.043f,.033f),skin,15,10);
            m.Tube(new(.052f,.16f,-.049f),new(-.04f,.206f,-.048f),.028f,.021f,Ink(0xc68968),14);
            m.Oval(new(-.041f,.205f,-.048f),new(.024f,.023f,.023f),Ink(0xc98a69),14,9);
            m.Oval(new(-.042f,.209f,-.069f),new(.015f,.012f,.0028f),Ink(0xe5b298),12,6);
            return m.Bake("Grip");
        }
        static Mesh Cuff()
        {
            var m=new Forms();
            Vector3 Axis(float z)=>Vector3.forward*z;
            // A tapered forearm with a gathered linen cuff. Use shallow folds so
            // the wrist can turn toward the stone without intersecting the sleeve.
            m.Tube(Axis(-.016f),Axis(.16f),.032f,.0405f,Ink(0xb98060),28);
            m.Tube(Axis(.16f),Axis(.51f),.0405f,.053f,Ink(0xac7452),28);
            float Radius(int k)=>.053f+.0014f*k+.0022f*Sin(1.4f*k)+.0019f*Cos(k*2.5f);
            for(int k=0;k<18;k++)
            {
                float z=.38f+.035f*k;
                m.Tube(Axis(z),Axis(z+.035f),Radius(k),Radius(k+1),Ink(k%4==2?0x584d3d:0x716147),26,false);
            }
            m.Tube(Axis(.331f),Axis(.38f),.05f,.057f,Ink(0x8e7350),28);
            m.Tube(Axis(.328f),Axis(.345f),.05f,.052f,Ink(0x41372a),28);
            for(int i=0;i<4;i++)
            {
                float z=.115f+i*.023f,r=.0418f+i*.001f;
                m.Tube(Axis(z),Axis(z+.004f),r,r+.001f,Ink(0x96613e),26);
                m.Tube(Axis(z+.004f),Axis(z+.022f),r+.001f,r,i==1?Ink(0x73432c):Ink(0x513320),26);
            }
            return m.Bake("Working arm");
        }
        public static string FitTools()
        {
            var j=Current();
            void UpdateMesh(Transform target,Mesh src)
            {
                var dst=target.GetComponent<MeshFilter>().sharedMesh;
                dst.Clear();dst.vertices=src.vertices;dst.colors32=src.colors32;
                dst.triangles=src.triangles;dst.normals=src.normals;
                dst.RecalculateBounds();dst.UploadMeshData(false);EditorUtility.SetDirty(dst);
                Object.DestroyImmediate(src);
            }
            var a=j.GetComponent<AxeLesson>().axe;
            UpdateMesh(a.Find("Right hand"),WrappedGrip());
            UpdateMesh(j.hoe.Find("Fingers"),WrappedGrip());
            UpdateMesh(j.sleeve,Cuff());
            var puddle=new Forms();
            puddle.Oval(Vector3.zero,new(.042f,.010f,.049f),Ink(0x749b99),32,10);
            UpdateMesh(j.water,puddle.Bake("Palm water"));
            var rend=j.water.GetComponent<MeshRenderer>();
            rend.sharedMaterial=Mat("Current");
            EditorUtility.SetDirty(rend);PrefabUtility.RecordPrefabInstancePropertyModifications(rend);
            var scene=j.gameObject.scene;
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            return UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene)?"Tool rig saved":"Save failed";
        }
    }
}