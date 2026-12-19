using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;
using Random=UnityEngine.Random;

namespace RaiseFarm.Forest
{
    public static partial class ForestWorkshop
    {
        static Forms Foxtails(int count)
        {
            var plant=new Forms();
            for(int i=0;i<count;i++)
            {
                var dir=Rad(i*2.4f);
                var root=dir*R(.03f,.20f);
                var length=R(.65f,1.05f);
                var lean=dir*R(.075f,.30f);
                Vector3 Stalk(float u)=>root+Up(length*u)+lean*(u*u);
                for(int k=0;k<5;k++)
                    plant.Tube(Stalk(k*.2f),Stalk(k*.2f+.2f),.006f-k*.0006f,.006f-(k+1)*.0006f,
                        Tone(0xb3a254),5,false);
                for(int k=0;k<6;k++)
                {
                    var a=Stalk(.11f+.119f*k);
                    var f=Rad(3.54f*k+i);
                    var side=Vector3.Cross(f,Vector3.up);
                    float span=R(.29f,.48f);
                    Vector3 Mid(float t)=>a+span*(f*t+Up(.48f*Sin(PI*t*.91f)+t*.09f));
                    Vector3 Edge(float t)=>side*(.002f+.021f*Sin(t*PI));
                    var tint=Tone(k<2?0x8a7b38:0x98a448,.15f);
                    for(int v=0;v<5;v++)
                    {
                        float t=v*.2f,b=t+.2f;
                        var ridge=Up(.0045f);
                        plant.Quad(Mid(t)-Edge(t),Mid(t)+ridge,Mid(b)+ridge,Mid(b)-Edge(b),tint);
                        plant.Quad(Mid(t)+Edge(t),Mid(t)+ridge,Mid(b)+ridge,Mid(b)+Edge(b),tint*.84f);
                    }
                }
                Vector3 Ear(float t)=>Stalk(1)+dir*.191f*t+Up(.217f*t-.126f*t*t);
                plant.Tube(Ear(0),Ear(.54f),.013f,.015f,Ink(0x987038),6);
                plant.Tube(Ear(.54f),Ear(1),.015f,.003f,Ink(0xb98b4a),6);
                for(int g=0;g<57;g++)
                {
                    float t=g/57f;
                    var off=Rad(g*2.4f);
                    var a=Ear(t)+off*(.012f+.006f*Sin(t*PI));
                    var q=Quaternion.FromToRotation(Vector3.up,(Ear(t+.04f)-Ear(t)).normalized+off*.7f);
                    plant.Oval(a,new(.009f,.016f,.009f),Tone(0xe2bb67,.19f),5,3,q);
                    var hair=q*Up(R(.024f,.051f));
                    plant.Tri(a-Vector3.right*.0011f,a+Vector3.right*.0011f,a+hair,Ink(0xf1cf85));
                }
            }
            return plant;
        }

        // The whole border is two shared mesh batches. Keep the aisle and pickups unobstructed.
        public static string WoodlandFringe()
        {
            var j=Current();
            var state=Random.state;
            Random.InitState(6013);
            try
            {
                var blades=new Forms();
                var litter=new Forms();
                for(int i=0;i<3400;i++)
                {
                    float x=R(-8.8f,8.8f),z=R(-8,8);
                    float bank=Abs(x-Creek(z));
                    if(bank<.88f||Abs(x)<1.22f&&z<0 || x< -4&&z> -1&&z<3.4f)continue;
                    var p=Land(x,z);
                    if((p-j.fire.position).sqrMagnitude<1.35f)continue;
                    float dist=99;
                    foreach(var site in j.sites)dist=Min(dist,(p-site.Center).sqrMagnitude);
                    if(dist<.18f)continue;
                    float clump=PerlinNoise(30+x*.97f,42+z*.97f);
                    if(clump<.44f && bank>1.4f)continue;
                    float coverage=SmoothStep(0,1,InverseLerp(.31f,.75f,clump));
                    float h=R(.08f,.31f)*(.52f+.73f*coverage);
                    if(Abs(x)<2.5f&&z<4)h*=.66f;
                    for(int b=0;b<11;b++)
                    {
                        var dir=Rad(i+b*2.4f);
                        var side=Vector3.Cross(dir,Vector3.up)*R(.003f,.009f);
                        var start=p+dir*R(0,.12f)-Up(.013f);
                        var mid=start+dir*h*.18f+Up(h*R(.51f,.76f));
                        var tip=mid+dir*h*R(.23f,.68f)+Up(h*R(.09f,.58f));
                        var tint=Tone(b%5==0?0x969447:0x738741,.26f);
                        blades.Quad(start-side,start+side,mid+side,mid-side,tint*.74f);
                        blades.Tri(mid-side,mid+side,tip,tint);
                    }
                    if(i%12!=0)continue;
                    for(int k=0;k<6;k++)
                    {
                        var dir=Rad(k*2.4f+i);
                        var side=Vector3.Cross(dir,Vector3.up);
                        var span=R(.24f,.55f);
                        Vector3 Point(float u)=>p+span*(dir*u+Up(.55f*Sin(u*2.66f)+u*.29f));
                        for(int n=0;n<11;n++)
                        {
                            float u=n/11f;
                            var stem=Point(u);
                            var strip=side*.0027f;
                            blades.Quad(stem-strip,stem+strip,Point(u+.094f)+strip,Point(u+.094f)-strip,Ink(0x879447));
                            if(n<2)continue;
                            var c=Tone(n<6?0x66883b:0x92aa47,.16f);
                            for(int l=-1;l<=1;l+=2)
                            {
                                var v=stem+(dir*.102f+l*side*Sin(u*PI)*.178f+Up(.021f))*span;
                                var a=Vector3.Lerp(stem,v,.46f)+Up(.014f);
                                var d=dir*span*.036f;
                                blades.Quad(stem,a-d,v,a+d,c);
                            }
                        }
                    }
                }
                // Irregular ground rosettes break the repetition of straight stems.
                for(int i=0;i<740;i++)
                {
                    float x=R(-7,7),z=R(-7,7);
                    if(Abs(x-Creek(z))<1 || (Abs(x)<2.4f && z<4) || (x< -3 && z> -2 && z<3))continue;
                    var a=Land(x,z);
                    if(PerlinNoise(x*.71f+33,z*.71f+18)<.44f)continue;
                    for(int k=0;k<7;k++)
                    {
                        var f=Rad(i+k*2.4f);var side=Vector3.Cross(f,Vector3.up);
                        float h=R(.08f,.29f);
                        var stem=a+Up(.03f);
                        var tip=stem+(f+Up(.39f))*h;
                        var mid=(stem+tip)*.5f+Up(h*.26f);
                        var tint=Tone(k<4?0x738735:0x93a74d,.23f);
                        blades.Quad(stem,mid-side*h*.225f,tip,mid+Up(.009f),tint);
                        blades.Quad(stem,mid+side*h*.225f,tip,mid+Up(.009f),tint*.74f);
                    }
                }
                for(int i=0;i<4800;i++)
                {
                    float x=R(-7,7),z=R(-7,7);
                    if(Abs(x-Creek(z))<.96f || PerlinNoise(30+x,21+z)<.43f)continue;
                    var p=Land(x,z)+Up(.005f);
                    var v=Rad(i*2.4f)*R(.035f,.129f);
                    var w=Vector3.Cross(v,Vector3.up)*R(.14f,.34f);
                    var c=Tone(i%3==1?0x986235:0x94723e,.36f);
                    var ridge=p+v*.47f+Up(.009f);
                    litter.Quad(p,p+v*.38f+w,p+v,ridge,c);
                    litter.Quad(p,ridge,p+v,p+v*.56f-w,c*.78f);
                }
                // Break up distant gaps with a low-cost silhouette band beyond the playable ring.
                var edge=new Forms();
                for(int n=0;n<192;n++)
                {
                    float ang=n*2.39996f;
                    var dir=Rad(ang);
                    var lateral=Rad(ang+PI*.5f);
                    var foot=dir*R(15.7f,23.8f)-Up(1.8f);
                    var top=foot+Up(R(11f,22f))+lateral*R(-1.4f,1.4f);
                    var tint=Tone(0x574c36);
                    edge.Tube(foot,top,R(.21f,.56f),.082f,tint,5,false);
                    for(int k=0;k<4;k++)
                    {
                        var a=Vector3.Lerp(foot,top,R(.26f,.73f));
                        var branch=a+lateral*(k%2==0?1:-1)*R(1,3)+Up(R(.3f,1.6f));
                        edge.Tube(a,branch,.067f,.018f,tint,4,false);
                        for(int f=0;f<9;f++)
                        {
                            var p=branch+Random.insideUnitSphere*.82f;
                            var v=lateral*R(.6f,1.35f)+Up(R(-.41f,.37f));
                            var w=Up(R(.17f,.57f));
                            edge.Quad(p-v,p+w,p+v,p-w,Tone(0x475930));
                        }
                    }
                }
                var bankStones=new Forms();
                for(int n=0;n<91;n++)
                {
                    float z=R(-5.2f,5.6f);
                    float x=Creek(z)+R(.79f,1.17f);
                    float size=R(.097f,.35f);
                    bankStones.Oval(new(x,-.08f,z),new(size*1.12f,size*.75f,size*1.24f),
                        Tone(0x736b58,.37f),9,5,Quaternion.Euler(0,43*n,15));
                }
                void Apply(string title,Forms model,Material mat)
                {
                    var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Kit+title+".asset");
                    if(!mesh){Shape(title,model,mat,null,false);return;}
                    var fresh=model.Bake(title);
                    EditorUtility.CopySerialized(fresh,mesh);
                    Object.DestroyImmediate(fresh);EditorUtility.SetDirty(mesh);
                }
                void Refresh(Mesh dst,Forms model)
                {
                    var src=model.Bake(dst.name);
                    dst.Clear();dst.indexFormat=src.indexFormat;
                    dst.vertices=src.vertices;dst.colors32=src.colors32;
                    dst.triangles=src.triangles;dst.normals=src.normals;
                    dst.RecalculateBounds();
                    EditorUtility.SetDirty(dst);
                    Object.DestroyImmediate(src);
                }
                Refresh(j.stalks[0].GetComponent<MeshFilter>().sharedMesh,Foxtails(6));
                Refresh(j.beds[0].millet.GetComponent<MeshFilter>().sharedMesh,Foxtails(10));
                Apply("Beyond the elms",edge,leaf);
                Apply("Riverbed cobbles",bankStones,rock);
                Apply("Bank fescue",blades,leaf);
                Apply("Elm litter",litter,plain);
                var scene=j.gameObject.scene;
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                return EditorSceneManager.SaveScene(scene)?"Fringe saved":"Save failed";
            }
            finally{Random.state=state;}
        }
    }
}