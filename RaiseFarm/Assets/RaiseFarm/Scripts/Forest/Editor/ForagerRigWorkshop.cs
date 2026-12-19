using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

namespace RaiseFarm.Forest
{
    public static partial class ForestWorkshop
    {
        // A turned linen sleeve with a double-stitched leather fastening.
        static Forms WornLinen()
        {
            var cloth=new Forms();
            Vector3 Point(float z,float angle,float width)
            {
                float side=Cos(angle),up=Sin(angle);
                return new Vector3(side*width+z*.009f,up*width*.94f,z+.003f*Sin(angle*2f+z*51));
            }
            void Band(float z,float end,float r,float last,int tone,float fold=0)
            {
                for(int k=0;k<40;k++)
                {
                    float a=k*PI/20,b=(k+1)*PI/20;
                    float Crease(float t,float d)=>fold*(Sin(5*t+d*74)+.48f*Cos(11*t+d*42));
                    Vector3 P(float h,float v,float radius)=>Point(h,v,radius+Crease(v,h));
                    var color=Ink(tone)*(.95f+.051f*Sin(5*a));
                    cloth.Quad(P(z,a,r),P(z,b,r),P(end,b,last),P(end,a,last),color);
                }
            }
            Band(.024f,.028f,.023f,.037f,0x372521);
            Band(.028f,.034f,.037f,.038f,0x96623a);
            Band(.034f,.073f,.038f,.041f,0x63422e);
            Band(.073f,.078f,.041f,.043f,0x996b43);
            Band(.078f,.085f,.043f,.044f,0x442e22);
            for(int k=0;k<52;k++)
            {
                float t=k*PI/26f;
                cloth.Tube(Point(.039f,t,.0387f),Point(.039f,t+.066f,.0387f),.00066f,.00068f,Ink(0xc19966),5,false);
                cloth.Tube(Point(.069f,t,.0411f),Point(.069f,t+.066f,.0411f),.00068f,.00069f,Ink(0xb48b59),5,false);
            }
            Band(.078f,.087f,.041f,.053f,0x42382c,.001f);
            Band(.087f,.113f,.053f,.055f,0x9e865f,.002f);
            Band(.113f,.119f,.055f,.052f,0x624e36,.002f);
            for(int k=0;k<16;k++)
            {
                float Radius(int i)=>.056f+i*.00133f+.0038f*Sin(1.7f*i);
                float d=.119f+.012f*k;
                Band(d,d+.012f,Radius(k),Radius(k+1),k%4==1?0x66583f:0x78684b,.0034f);
            }
            return cloth;
        }

        // The imported body includes upper arms and shoulders. The cuff overlaps
        // the last 3 cm of visible skin. Trim at the bind pose so bending the wrist
        // never exposes skin through the cloth or hides fingers during a grasp.
        static Mesh BelowCuff(GameObject model,string folder)
        {
            var source=model.GetComponentInChildren<SkinnedMeshRenderer>();
            var original=source.sharedMesh;
            var mesh=Object.Instantiate(original);
            mesh.name="Forager hands";
            var bones=new Dictionary<string,Transform>();
            foreach(var bone in model.GetComponentsInChildren<Transform>(true))bones[bone.name]=bone;
            var points=mesh.vertices;
            var faces=mesh.triangles;
            var margin=new float[points.Length];
            var details=new List<Vector2>(points.Length);
            var weights=mesh.boneWeights;
            for(int i=0;i<points.Length;i++)
            {
                var p=source.transform.TransformPoint(points[i]);
                var side=p.x>0?".R":".L";
                var wrist=bones["hand"+side];
                var fore=bones["forearm"+side];
                float z=Vector3.Dot(p-wrist.position,(fore.position-wrist.position).normalized);
                margin[i]=z;
                // Keep vertices with no assigned weight out of the draw list.
                if(weights[i].weight0<.0001f)margin[i]=10;
                float knuckle=1;
                var bone=source.bones[weights[i].boneIndex0];
                if(bone.name.StartsWith("f_") || bone.name.StartsWith("thumb"))
                {
                    var along=(bone.GetChild(0).position-bone.position).normalized;
                    float span=Vector3.Dot(along,p-bone.position);
                    float end=(bone.GetChild(0).position-bone.position).magnitude;
                    knuckle=SmoothStep(0,1,Min(Abs(span),Abs(end-span))/.008f);
                }
                details.Add(new Vector2(knuckle,SmoothStep(0,1,InverseLerp(-.009f,.036f,z))));
            }
            var keep=new List<int>(faces.Length);
            for(int i=0;i<faces.Length;i+=3)
            {
                if(Max(margin[faces[i]],Max(margin[faces[i+1]],margin[faces[i+2]]))>.074f)continue;
                keep.Add(faces[i]);keep.Add(faces[i+1]);keep.Add(faces[i+2]);
            }
            mesh.triangles=keep.ToArray();
            mesh.SetUVs(2,details);
            string path=folder+"Forager hands.asset";
            var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!asset){AssetDatabase.CreateAsset(mesh,path);return mesh;}
            EditorUtility.CopySerialized(mesh,asset);
            asset.triangles=keep.ToArray();asset.UploadMeshData(false);
            EditorUtility.SetDirty(asset);
            Object.DestroyImmediate(mesh);
            return asset;
        }

        public static string FitForager()
        {
            const string source="Assets/ThirdParty/ParaFPSArms/";
            var j=Current();
            var go=AssetDatabase.LoadAssetAtPath<GameObject>(source+"FPS ARMS RIG 1.fbx");
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(source+"new_diff.png");
            if(!go || !texture)throw new System.IO.FileNotFoundException(source);
            var mat=Mat("Weathered skin");
            if(!mat)mat=Save(new Material(Shader.Find("RaiseFarm/ForagerSkin")),"Weathered skin.mat");
            mat.SetTexture("_Skin",texture);
            mat.SetTexture("_SkinGrain",plain.GetTexture("_Grain"));
            EditorUtility.SetDirty(mat);
            var water=Mat("Water between fingers");
            if(!water)water=Save(new Material(Shader.Find("RaiseFarm/PalmWater")),"Water between fingers.mat");
            water.SetTexture("_Grain",plain.GetTexture("_Grain"));
            var pool=j.water.GetComponent<MeshRenderer>();
            pool.sharedMaterial=water;
            EditorUtility.SetDirty(water);
            EditorUtility.SetDirty(pool);
            if(PrefabUtility.IsPartOfPrefabInstance(pool))PrefabUtility.RecordPrefabInstancePropertyModifications(pool);
            var rig=j.GetComponentInChildren<ForagerArms>(true);
            if(!rig)
            {
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(go,j.hand.parent);
                rig=instance.AddComponent<ForagerArms>();
            }
            var cuff=Detail("Gathered linen",WornLinen());
            Transform Sleeve(string title)
            {
                var node=rig.transform.Find(title);
                if(!node)
                {
                    node=new GameObject(title).transform;
                    node.SetParent(rig.transform,false);
                    node.gameObject.AddComponent<MeshFilter>();
                    node.gameObject.AddComponent<MeshRenderer>();
                }
                node.GetComponent<MeshFilter>().sharedMesh=cuff;
                var renderer=node.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=gear;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                node.gameObject.SetActive(false);
                return node;
            }
            rig.rightCuff=Sleeve("Right linen");
            rig.leftCuff=Sleeve("Left linen");
            rig.journey=j;
            rig.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            rig.skin=rig.GetComponentInChildren<SkinnedMeshRenderer>(true);
            rig.skin.sharedMesh=BelowCuff(go,source);
            rig.skin.sharedMaterial=mat;
            rig.skin.rootBone=rig.transform;
            rig.skin.shadowCastingMode=ShadowCastingMode.Off;
            rig.skin.receiveShadows=false;
            rig.skin.localBounds=new Bounds(Vector3.zero,Vector3.one*3);
            rig.skin.enabled=false;
            var axe=j.GetComponent<AxeLesson>().axe;
            rig.placeholders=new Renderer[]{j.rightFingers,j.leftFingers,j.sleeve.GetComponent<Renderer>(),
                axe.Find("Right hand").GetComponent<Renderer>(),
                j.hoe.Find("Fingers").GetComponent<Renderer>(),j.dibble.Find("Fingers").GetComponent<Renderer>()};
            foreach(var t in new Object[]{rig.skin,rig,rig.transform})
            {
                EditorUtility.SetDirty(t);
                if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            var scene=j.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            return EditorSceneManager.SaveScene(scene)?"Mounted "+rig.skin.bones.Length+" bones":"Save failed";
        }
    }
}