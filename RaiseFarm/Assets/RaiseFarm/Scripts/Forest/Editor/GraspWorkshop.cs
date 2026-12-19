using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;

namespace RaiseFarm.Forest
{
    public static partial class ForestWorkshop
    {
        // Ring lofts follow the wrist and each phalanx. Bake four intermediate poses
        // so the fingertip travels in an arc instead of shrinking through the palm.
        static Mesh Grasp(float flex,bool scoop=false)
        {
            var points=new List<Vector3>();
            var colors=new List<Color32>();
            var indices=new List<int>();
            const int steps=16;
            void Section(Vector3 center,Quaternion q,float width,float depth,int tone,bool first=false)
            {
                int start=points.Count;
                for(int k=0;k<steps;k++)
                {
                    float a=k*2*PI/steps;
                    points.Add(center+q*new Vector3(width*Cos(a),depth*Sin(a),0));
                    Color shade=Ink(tone)*(.955f+.045f*Sin(a));shade.a=1;
                    colors.Add(shade);
                    if(first)continue;
                    int next=start+(k+1)%steps,i=start+k;
                    indices.Add(i-steps);indices.Add(next-steps);indices.Add(i);
                    indices.Add(next-steps);indices.Add(next);indices.Add(i);
                }
            }
            var wrist=Quaternion.Euler(-31,-11,0);
            void Arm(float z,float w,float d,int tint,bool first=false)=>
                Section(wrist*new Vector3(0,0,z),wrist,w,d,tint,first);
            Arm(-.58f,.065f,.055f,0x88604c,true);
            Arm(-.225f,.049f,.041f,0xa26950);
            Arm(-.133f,.041f,.034f,0xb97d5a);
            Arm(-.076f,.036f,.031f,0xb77858);
            // Distribute wrist extension over several loops to keep the inner crease convex.
            Arm(-.036f,.032f,.025f,0xac7054);
            Section(new(.006f,-.011f,-.021f),Quaternion.Euler(-23,-8,0),.032f,.023f,0xb07a5a);
            Section(new(.003f,-.004f,-.009f),Quaternion.Euler(-12,-4,0),.033f,.021f,0xb9805e);
            void Palm(float z,float w,float y,float depth,int tint)=>
                Section(new(0,y,z),Quaternion.identity,w,depth,tint);
            Palm(.003f,.035f,0,.021f,0xbd8461);
            Palm(.019f,.042f,0,.023f,0xc58e6d);
            Palm(.043f,.045f,.001f,.021f,0xc48b65);
            Palm(.063f,.044f,.001f,.019f,0xc48a66);
            Palm(.072f,.041f,.001f,.016f,0xbd7b5d);
            Palm(.079f,.037f,0,.012f,0xb37253);
            Palm(.084f,.025f,0,.001f,0x995839);
            for(int i=0;i<4;i++)
            {
                float t=-.084f+i*.0106f,r=.0396f-i*.00125f;
                Arm(t-.0008f,r-.001f,r-.007f,0x39281e,true);
                Arm(t+.0025f,r+.0002f,r-.0047f,0x835336);
                Arm(t+.0074f,r,r-.0053f,i==1?0x754933:0x513524);
                Arm(t+.0106f,r-.001f,r-.0069f,0x41291b);
            }
            void Finger(int k)
            {
                bool thumb=k<0;
                float spread=thumb?-32+flex*31:(k-1.3f)*(10-8*flex);
                float curl=thumb?flex:Clamp01(flex*(.80f+.15f*k));
                float r=thumb?.0132f:.0117f-.00093f*k;
                float len=thumb?.064f:k==0?.077f:k==1?.085f:k==2?.078f:.063f;
                var start=thumb?new Vector3(-.023f,-.006f,.016f):new Vector3(-.031f+.0209f*k,.004f,.070f-.0035f*Abs(k-1));
                float angle=thumb?11+17*curl:-3+62*curl;
                var q=Quaternion.Euler(angle,spread,thumb?-48:0);
                var p=start;
                void Ring(float t,float size,int tint,bool first=false)
                {
                    p+=q*Vector3.forward*(t*len);
                    Section(p,q,size*r,size*r*.945f,tint,first);
                }
                Ring(-.087f,1.04f,0xbd805f,true);
                Ring(.112f,1.17f,0xc68a67);
                Ring(.098f,1.06f,0xcc916f);
                Ring(.235f,.91f,0xbe805f);
                Ring(.068f,.978f,0xc88865);
                q*=Quaternion.Euler(curl*(thumb?24:40),0,0);
                Ring(.048f,1.01f,0xbb7657);
                q*=Quaternion.Euler(curl*(thumb?12:34),0,0);
                Ring(.069f,.94f,0xd19370);
                Ring(.164f,.81f,0xc78561);
                q*=Quaternion.Euler(curl*(thumb?13:27),0,0);
                Ring(.047f,.834f,0xb97457);
                Ring(.097f,.825f,0xd19171);
                var nail=p;
                Ring(.105f,.72f,0xcc8966);
                Ring(.055f,.49f,0xb47253);
                Ring(.027f,.001f,0xba795a);
                void Nail(float dz,float w,float y,bool first=false)=>
                    Section(nail+q*new Vector3(0,y*r,dz*len),q,w*r,.083f*r,0xe6b69a,first);
                Nail(-.032f,.22f,.738f,true);Nail(-.012f,.50f,.753f);
                Nail(.059f,.52f,.719f);Nail(.111f,.43f,.65f);Nail(.13f,.04f,.57f);
            }
            int digits=points.Count;
            for(int k=-1;k<4;k++)Finger(k);
            if(scoop)
            {
                // Supinate the fingers in place, keeping the wrist on the same forearm.
                for(int i=digits;i<points.Count;i++)
                {
                    var v=points[i];
                    points[i]=new Vector3(-v.x*.93f,-v.y,v.z);
                }
            }
            var mesh=new Mesh{name="Forager hand"};
            mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            return mesh;
        }
        public static string FitGrasp()
        {
            var j=Current();
            var mesh=Grasp(0);
            var origin=mesh.vertices;var normals=mesh.normals;
            for(int k=1;k<=4;k++)
            {
                var next=Grasp(k*.25f);
                var dp=next.vertices;var dn=next.normals;
                for(int i=0;i<dp.Length;i++){dp[i]-=origin[i];dn[i]-=normals[i];}
                mesh.AddBlendShapeFrame("Close hand",25*k,dp,dn,null);
                Object.DestroyImmediate(next);
            }
            var cupped=Grasp(.29f,true);
            var shift=cupped.vertices;var curve=cupped.normals;
            for(int i=0;i<shift.Length;i++){shift[i]-=origin[i];curve[i]-=normals[i];}
            mesh.AddBlendShapeFrame("Scoop",100,shift,curve,null);
            Object.DestroyImmediate(cupped);
            const string file="Forager hand.asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(Kit+file);
            if(saved)
            {
                EditorUtility.CopySerialized(mesh,saved);
                // Refresh the GPU streams even when a rebake keeps the vertex count.
                saved.vertices=mesh.vertices;
                saved.triangles=mesh.triangles;
                saved.UploadMeshData(false);
                Object.DestroyImmediate(mesh);
            }
            else saved=Save(mesh,file);
            EditorUtility.SetDirty(saved);
            SkinnedMeshRenderer Attach(Transform palm)
            {
                var old=palm.GetComponent<MeshRenderer>();
                old.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(old);
                var skin=palm.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if(!skin)skin=Node("Articulated hand",palm).AddComponent<SkinnedMeshRenderer>();
                skin.sharedMesh=saved;skin.sharedMaterial=gear;
                skin.shadowCastingMode=ShadowCastingMode.Off;
                skin.localBounds=new Bounds(new(0,-.1f,-.1f),Vector3.one);
                skin.SetBlendShapeWeight(0,21);
                EditorUtility.SetDirty(skin);
                return skin;
            }
            j.rightFingers=Attach(j.hand);
            j.leftFingers=Attach(j.secondHand);
            EditorUtility.SetDirty(j);AssetDatabase.SaveAssets();
            var scene=j.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            return EditorSceneManager.SaveScene(scene)?$"Hand saved {saved.vertexCount} verts":"Save failed";
        }
    }
}