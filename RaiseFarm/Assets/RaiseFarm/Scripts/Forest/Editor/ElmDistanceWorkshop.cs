using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;

namespace RaiseFarm.Forest
{
    public static partial class ForestWorkshop
    {
        static Forms TornRings(int seed)
        {
            var f=new Forms();
            Random.InitState(seed);
            // The hinge fibres tear along one side. Most of the cut surface
            // remains clear of large splinters.
            const int sides=54;
            Vector3 At(int k,float t)
            {
                float a=k*PI*2/sides;
                float rad=.322f*t*(1+.026f*Cos(a*4)+.019f*Sin(a*9));
                float height=.456f-.014f*t+.003f*Sin(3*a)*t;
                return new Vector3(rad*Sin(a)+.012f*(1-t),height,rad*Cos(a));
            }
            for(int k=0;k<sides;k++)
            {
                f.Tri(At(k,0),At(k,1),At(k+1,1),Ink(0xbb8750));
                f.Quad(At(k,1),At(k,1)-Up(.018f),At(k+1,1)-Up(.018f),At(k+1,1),Ink(0x684426));
            }
            for(int i=0;i<9;i++)
            {
                float a=R(0,PI*2);
                var along=Rad(a);var side=Vector3.Cross(along,Vector3.up);
                var p=along*R(.08f,.25f)+Up(.456f);
                var q=along*.31f+Up(.448f);
                var bend=Vector3.Lerp(p,q,.48f)+side*R(-.016f,.016f);
                f.Tri(p,bend-side*.003f,bend+side*.003f,Ink(0x50351e));
                f.Quad(bend-side*.003f,bend+side*.003f,q+side*.005f,q-side*.005f,Ink(0x4b321b));
            }
            for(int i=0;i<88;i++)
            {
                float x=R(-.195f,.195f);
                float z=R(.105f,.23f)-Abs(x)*.32f;
                var p=new Vector3(x,.445f,z);
                var tip=p+new Vector3(R(-.016f,.016f),R(.024f,.096f)*(1-.4f*Abs(x)*4),R(-.028f,.036f));
                f.Tube(p,tip,R(.003f,.011f),R(.0006f,.0033f),Tone(0xad7846,.21f),4,false);
            }
            return f;
        }

        // Keep branch distribution continuous across the switch. The far
        // canopy retains the same clusters but uses wider, sparser sprays.
        static Mesh LightCrown(Mesh original,int species)
        {
            var f=new Forms();
            var v=original.vertices;var colors=original.colors32;
            int stride=species<2?4:2;
            for(int i=0;i+5<v.Length;i+=6*stride)
            {
                var mid=(v[i]+v[i+2])*.5f;
                Vector3 W(int k)=>mid+(v[i+k]-mid)*(stride==4?1.47f:1.17f);
                f.Quad(W(0),W(1),W(2),W(5),colors[i]);
            }
            return Detail("Distance crown "+species,f);
        }

        public static string ElmDistance()
        {
            var j=Current();
            var state=Random.state;
            try
            {
                var wood=LayerMat("Cut sapwood",Mat("Elm"),15);
                var axe=j.GetComponent<AxeLesson>();
                axe.sapwood=wood;
                EditorUtility.SetDirty(axe);
                if(PrefabUtility.IsPartOfPrefabInstance(axe))PrefabUtility.RecordPrefabInstancePropertyModifications(axe);
                var torn=new Mesh[3];
                for(int i=0;i<j.grove.Length;i++)
                {
                    var top=j.grove[i].transform.Find("Stump heartwood");
                    var m=top.GetComponent<MeshFilter>();
                    if(!torn[i%3])torn[i%3]=Detail("Torn heartwood "+(i%3),TornRings(672+i%3));
                    m.sharedMesh=torn[i%3];
                    AssignField(top.GetComponent<MeshRenderer>(),wood);
                    EditorUtility.SetDirty(m);
                    if(PrefabUtility.IsPartOfPrefabInstance(m))PrefabUtility.RecordPrefabInstancePropertyModifications(m);
                }
                int count=0;
                var distant=new Mesh[4];
                foreach(var root in j.gameObject.scene.GetRootGameObjects())
                foreach(var trunk in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if(!trunk.name.StartsWith("Old elm "))continue;
                    int kind=trunk.name[trunk.name.Length-1]-'0';
                    if(kind<0 || kind>=4)continue;
                    var crown=trunk.transform.Find("Crown "+kind);
                    if(!crown)continue;
                    var group=trunk.GetComponent<LODGroup>();
                    if(!group)group=trunk.gameObject.AddComponent<LODGroup>();
                    var reduced=trunk.transform.Find("Outer branches");
                    if(!reduced)
                    {
                        reduced=new GameObject("Outer branches").transform;
                        reduced.SetParent(trunk.transform,false);
                        reduced.gameObject.AddComponent<MeshFilter>();
                        reduced.gameObject.AddComponent<MeshRenderer>();
                    }
                    var leaves=crown.GetComponent<MeshRenderer>();
                    var far=reduced.GetComponent<MeshRenderer>();
                    reduced.localPosition=crown.localPosition;
                    reduced.localRotation=crown.localRotation;
                    reduced.localScale=crown.localScale;
                    if(!distant[kind])distant[kind]=LightCrown(crown.GetComponent<MeshFilter>().sharedMesh,kind);
                    reduced.GetComponent<MeshFilter>().sharedMesh=distant[kind];
                    far.sharedMaterial=leaves.sharedMaterial;
                    far.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    // A shared trunk has exactly the same outline at all distances.
                    group.SetLODs(new[]{new LOD(.31f,new Renderer[]{leaves}),new LOD(.023f,new Renderer[]{far})});
                    group.localReferencePoint=Up(3.8f);
                    group.size=4.6f;
                    EditorUtility.SetDirty(group);count++;
                }
                var scene=j.gameObject.scene;
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                return EditorSceneManager.SaveScene(scene)?count+" distance groups saved":"Save failed";
            }
            finally{Random.state=state;}
        }
    }
}
