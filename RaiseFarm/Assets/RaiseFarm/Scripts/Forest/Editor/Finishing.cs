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
        // The grip is local to the axe so a detailed hand rig can later replace it.
        public static string FitHands()
        {
            var j=Current();
            if(j.sleeve)return "Already fitted";
            var hand=Save(GripPose(true).Bake("Finger grip"),"Finger grip.asset");
            foreach(var t in new[]{j.dibble,j.hoe})
            {
                var grip=t.Find("Fingers");
                grip.GetComponent<MeshFilter>().sharedMesh=hand;
            }
            var m=new Forms();
            m.Tube(new(0,0,-.019f),Vector3.forward,.046f,.083f,Ink(0x9e6346),13);
            Binding(m,Vector3.forward*.118f,Vector3.forward,.053f,5);
            j.sleeve=Shape("Working arm",m,gear,j.hand.parent,false).transform;
            j.sleeve.gameObject.SetActive(false);
            return Keep(j);
        }
        static Forms GripPose(bool fingersOnly=false)
        {
            Forms m=new();
            var skin=Ink(0xb88260);
            var palm=new Vector3(.041f,.132f,.002f);
            if(!fingersOnly)m.Tube(new(.162f,-.033f,-.204f),palm,.079f,.066f,Ink(0x946047),14);
            m.Oval(palm,new(.071f,.112f,.061f),skin,14,9,Quaternion.Euler(-12,13,-8));
            for(int i=0;i<4;i++)
            {
                float y=.182f-.033f*i;
                float z=.015f+.002f*i;
                float r=.019f-i*.0006f;
                Vector3 a=new(.028f,y,z+.017f),b=new(-.039f,y-.003f,z+.035f);
                Vector3 c=new(-.065f,y-.01f,z-.006f),d=new(-.053f,y-.019f,z-.037f);
                var tint=Ink(i==3?0xaa7356:0xc68a62);
                m.Tube(a,b,r*1.14f,r,tint,8);m.Tube(b,c,r,r,tint,9);m.Tube(c,d,r,r*.89f,tint,9);
                m.Oval(b,Vector3.one*r,tint,8,6);m.Oval(c,Vector3.one*r,tint,8,6);m.Oval(d,Vector3.one*r*.9f,tint,9,6);
            }
            m.Oval(new(.013f,.161f,-.041f),new(.061f,.044f,.036f),skin,12,7,Quaternion.Euler(0,-15,31));
            m.Tube(new(.054f,.158f,-.057f),new(-.043f,.206f,-.048f),.029f,.023f,Ink(0xc38a61),12);
            m.Oval(new(-.046f,.209f,-.049f),new(.026f,.023f,.023f),Ink(0xc38a61),12,7);
            if(fingersOnly)return m;
            for(int i=0;i<5;i++)
            {
                var a=new Vector3(.097f,.043f,-.108f)+i*new Vector3(.006f,-.008f,-.012f);
                m.Tube(a,a+new Vector3(.006f,-.008f,-.012f),.077f,.077f,Tone(0x6c4832),14);
            }
            var elbow=new Vector3(.162f,-.033f,-.204f);
            m.Tube(elbow,new(.44f,-.29f,-.54f),.079f,.103f,Ink(0x946047),14);
            return m;
        }
        public static string Finishing()
        {
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!=Scene || GameObject.Find("First three plots"))return "Not an unadorned clearing";
            var lesson=Object.FindFirstObjectByType<AxeLesson>();
            var hand=Shape("Right hand",GripPose(),lesson.axe.GetComponent<MeshRenderer>().sharedMaterial,lesson.axe,false);
            var old=Node("First three plots").transform;
            var soil=lesson.tree.fertileGround.GetComponent<MeshRenderer>().sharedMaterial;
            for(int k=0;k<3;k++)
            {
                var plot=new Forms();
                for(int j=0;j<30;j++)
                {
                    Vector3 Edge(int n)=>Rad(PI*2*n/30)*(.525f+Sin(2*n)*.013f);
                    plot.Tri(Up(.035f),Edge(j),Edge(j+1),Tone(0x785134,.08f));
                }
                var o=Shape("Earth "+(k+1),plot,soil,old,false);
                o.transform.position=new(-2.67f+.11f*k,.009f,.29f+1.13f*k);
            }
            var flames=lesson.fire.transform.parent.Find("Flame");
            var lit=flames.GetComponent<MeshFilter>().sharedMesh;
            var fireMesh=new Forms();
            for(int i=0;i<46;i++)
            {
                var p=Rad(i*2.39f)*R(.013f,.269f);
                Vector3 a=p+Up(.065f),b=.91f*p+Up(R(.139f,.31f)),c=p*.5f+Up(R(.31f,.61f));
                fireMesh.Tube(a,b,.047f,.03f,Tone(0xffb544),6);
                fireMesh.Tube(b,c,.03f,.002f,Tone(0xe8580d),6);
            }
            EditorUtility.CopySerialized(fireMesh.Bake(lit.name),lit);EditorUtility.SetDirty(lit);
            lesson.tree.fertileGround.transform.localScale=Vector3.one*.88f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(lesson.tree.fertileGround.transform);
            lesson.GetComponentInChildren<Camera>().clearFlags=CameraClearFlags.SolidColor;
            lesson.GetComponentInChildren<Camera>().backgroundColor=Ink(0x516254);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return scene.name;
        }
    }
}