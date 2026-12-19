using System.Collections.Generic;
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
        static Mesh Detail(string name, Forms geometry)
        {
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Kit+name+".asset");
            var src=geometry.Bake(name);
            if(!mesh)return Save(src,name+".asset");
            // Rebuild live vertex buffers too. CopySerialized can leave a renderer
            // bound to its old buffer until the next editor launch.
            mesh.Clear();
            mesh.indexFormat=src.indexFormat;
            mesh.vertices=src.vertices;
            mesh.colors32=src.colors32;
            mesh.triangles=src.triangles;
            mesh.normals=src.normals;
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            Object.DestroyImmediate(src);EditorUtility.SetDirty(mesh);
            return mesh;
        }
        static Material LayerMat(string name,Material source,int kind)
        {
            var mat=Mat(name);
            if(!mat)mat=Save(new Material(source){name=name},name+".mat");
            mat.CopyPropertiesFromMaterial(source);
            mat.SetFloat("_Kind",kind);
            mat.enableInstancing=true;
            EditorUtility.SetDirty(mat);
            return mat;
        }
        static void AssignField(Renderer r,Material mat)
        {
            if(!r || r.sharedMaterial==mat)return;
            r.sharedMaterial=mat;
            if(PrefabUtility.IsPartOfPrefabInstance(r))PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            EditorUtility.SetDirty(r);
        }
        static Forms Tuft(int count)
        {
            Random.InitState(724);
            var grass=new Forms();
            for(int b=0;b<count;b++)
            {
                var dir=Rad(b*2.399f);
                float f=R(.08f,1);
                float h=R(.21f,.45f)*(1-.48f*f);
                var basePoint=dir*.149f*f-Up(.021f);
                var lean=dir*R(.06f,.215f)*f+Vector3.forward*.056f;
                var side=Vector3.Cross(dir,Vector3.up)*R(.0029f,.0076f);
                Vector3 Bend(float u)=>basePoint+lean*u*u+Up(h*u*(1-.45f*f*u*u));
                var mid=Bend(.48f);var neck=Bend(.79f);
                var c=Tone(b%9==0?0xa69953:b%5==0?0x739145:0x829248,.18f);
                grass.Quad(basePoint-side,basePoint+side,mid+side*.82f,mid-side*.82f,c*.77f);
                grass.Quad(mid-side*.82f,mid+side*.82f,neck+side*.49f,neck-side*.49f,c*.94f);
                grass.Tri(neck-side*.49f,neck+side*.49f,Bend(1),c);
            }
            return grass;
        }
        static Sedge SowUnderstory(Journey j)
        {
            var plant=j.GetComponent<Sedge>();
            if(!plant)plant=j.gameObject.AddComponent<Sedge>();
            plant.close=Detail("Sedge full",Tuft(47));
            plant.far=Detail("Sedge thin",Tuft(14));
            plant.leaves=LayerMat("Hair grass",leaf,7);
            plant.walker=j.GetComponent<Walker>();
            Random.InitState(7892);
            var patches=new List<Sedge.Patch>();
            for(int iz=-3;iz<3;iz++)for(int ix=-3;ix<3;ix++)
            {
                var group=new List<Vector4>();
                for(int i=0;i<236;i++)
                {
                    float x=(ix+R(0,1))*4,z=(iz+R(0,1))*4;
                    float bank=Abs(x-Creek(z));
                    if(bank<.89f || x< -4&&z> -1&&z<3.7f)continue;
                    var p=Land(x,z);
                    if((p-j.fire.position).sqrMagnitude<1.24f)continue;
                    float margin=10;
                    foreach(var site in j.sites)margin=Min(margin,(p-site.Center).sqrMagnitude);
                    if(margin<.15f)continue;
                    float clump=.65f*PerlinNoise(x*.75f+32,z*.75f+17)+.35f*PerlinNoise(x*2.2f+49,z*2.2f+50);
                    if(Abs(x)<1.26f && z<.28f || (p-j.basket.position).sqrMagnitude<.55f)clump-=.21f;
                    if(clump<.386f && bank>1.35f)continue;
                    float scale=R(.94f,1.78f)*SmoothStep(.41f,1.1f,InverseLerp(.32f,.68f,clump));
                    if(margin<.57f || Abs(x)<2.33f&&z<3.4f)scale*=.73f;
                    group.Add(new Vector4(p.x,p.y,p.z,scale));
                }
                if(group.Count>0)patches.Add(new(){center=new(ix*4+2,0,iz*4+2),roots=group.ToArray()});
            }
            plant.patches=patches.ToArray();EditorUtility.SetDirty(plant);
            return plant;
        }
        static Forms SoilRim()
        {
            var m=new Forms();
            const int count=61;
            float Radius(int v)=>.545f+.028f*Sin(v*PI*10/count)+.041f*Sin(v*PI*28/count)+.026f*Cos(v*PI*6/count);
            Vector3 Point(int v,int k)
            {
                float u=k/7f;
                var p=Rad(PI*2*v/count)*(Radius(v)*u);
                float noise=PerlinNoise(p.x*12+113,p.z*12+16)-.5f;
                return p+Up(Lerp(.032f,-.011f,u*u)+(.05f*noise+.024f*Sin(36*p.x+noise))*u*(1-u)*3);
            }
            for(int i=0;i<count;i++)
            {
                m.Tri(Point(i,0),Point(i+1,1),Point(i,1),Tone(0x735034));
                for(int k=1;k<7;k++)m.Quad(Point(i,k),Point(i+1,k),Point(i+1,k+1),Point(i,k+1),Tone(0x74523a,.061f));
                for(int r=0;r<3;r++)
                {
                    var pos=Rad(PI*2*i/count)*Radius(i)*R(.64f,1.1f);
                    float size=R(.009f,.047f);
                    m.Oval(pos+Up(.006f),new(size,size*R(.38f,.81f),size*.73f),Tone(r==0?0x947356:0x624732,.26f),6,3,Quaternion.Euler(13*i,i*28,4));
                }
            }
            return m;
        }
        static Forms CarveHoe()
        {
            var m=new Forms();
            Vector3 Handle(float t)=>new(.007f*Sin(t*11),t,.008f*Sin(t*16));
            for(int i=0;i<24;i++)
            {
                float start=i*.03f-.23f;
                float Radius(float v)=>.0205f+.002f*Cos(24*v)+.005f*Max(0,v*2);
                m.Tube(Handle(start),Handle(start+.03f),Radius(start),Radius(start+.03f),Tone(0x996a43,.08f),17);
            }
            m.Tube(Up(.385f)-Vector3.forward*.059f,Up(.385f)+Vector3.forward*.196f,.041f,.028f,Ink(0x60432d),13);
            Vector3 Stone(int i,int j,int side)
            {
                float u=i/12f*2-1,v=j*.2f;
                float chip=Sin(i*16.7f+4.6f*j);
                float edge=1-u*u;
                float thickness=(.014f+.016f*edge+.003f*chip)*(1-v*v)+.002f;
                return new(u*(.045f+v*.069f)+.0035f*chip,
                    .424f-.14f*v-.042f*v*v+thickness*side+.012f*edge,
                    .071f+.251f*v+.033f*edge+.004f*chip);
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<12;i++)for(int j=0;j<5;j++)
                {
                    var tint=Tone(j==4?0x88908b:0x636b69,.135f);
                    var a=Stone(i,j,side);var b=Stone(i+1,j,side);
                    var c=Stone(i+1,j+1,side);var d=Stone(i,j+1,side);
                    m.Tri(a,b,c,tint);m.Tri(c,d,a,tint*.91f);
                    if(j==4 && side>0)m.Quad(d,c,Stone(i+1,5,-side),Stone(i,5,-side),Tone(0xb1b7ae));
                    if(j==0 && side>0)m.Quad(a,b,Stone(i+1,0,-side),Stone(i,0,-side),Ink(0x515554));
                    if(side>0 && (i==0 || i==11))
                    {
                        int end=i==0?0:12;
                        m.Quad(Stone(end,j,1),Stone(end,j,-1),Stone(end,j+1,-1),Stone(end,j+1,1),Ink(0x505953));
                    }
                }
                for(int i=0;i<5;i++)
                {
                    Vector3 Wind(float a)=>new(.060f*Cos(a),.396f+.043f*Sin(a),.093f+.012f*i+.017f*side*Sin(a));
                    for(int k=0;k<24;k++)m.Tube(Wind(k*PI/12),Wind((k+1)*PI/12),.006f,.006f,Tone(0xad895d),6,false);
                }
            }
            Binding(m,Up(.303f),Vector3.up,.036f,6);
            return m;
        }

        static void CreekDetails(Journey j,Material fibre)
        {
            Random.InitState(3211);
            // Keep the pickup handles, bounds and ingredient IDs intact.
            var reeds=new Forms();
            for(int k=0;k<21;k++)
            {
                var basePoint=Rad(k*2.4f)*R(.05f,.37f)-Up(.065f);
                float h=R(.68f,1.13f);
                var lean=Rad(k*5)*R(.026f,.175f);
                Vector3 Point(float u)=>basePoint+Up(h*u)+lean*u*u;
                reeds.Tube(basePoint,Point(.66f),.008f,.005f,Tone(0x747f3c),7);
                reeds.Tube(Point(.66f),Point(1),.005f,.0027f,Tone(0xb5ab6b),7);
                if(k%3!=0)
                {
                    var axis=(Point(1)-Point(.8f)).normalized;
                    var c=Tone(0x704122,.26f);
                    reeds.Tube(Point(.82f),Point(.99f),.018f,.016f,c,12);
                    foreach(float u in new[]{.82f,.99f})reeds.Oval(Point(u),new(.017f,.017f,.017f),c,10,5);
                    reeds.Tube(Point(.99f),Point(1)+axis*R(.04f,.107f),.0031f,.001f,Ink(0xbb9455),5);
                }
                for(int b=0;b<6;b++)
                {
                    float height=R(.38f,.85f);
                    var f=Rad(2.4f*b+1.7f*k);
                    var side=Vector3.Cross(f,Vector3.up);
                    float bend=R(.11f,.41f);
                    Vector3 Mid(float u)=>basePoint+Up(height*u*(1-bend*u*u))+f*u*u*bend;
                    Vector3 Edge(float u)=>side*(.013f*(1-u*u));
                    var tint=Tone(b==0?0x94843f:0x697938,.16f);
                    for(int i=0;i<6;i++)
                    {
                        float u=i/6f,v=u+.16667f;
                        reeds.Quad(Mid(u)-Edge(u),Mid(u)+Edge(u),Mid(v)+Edge(v),Mid(v)-Edge(v),tint*(.62f+u*.52f));
                    }
                }
            }
            Detail("Reed heads",reeds);
            Detail("Bound stone axe",Flint());
            Detail("Lashed stone hoe",CarveHoe());
            var gourd=new Forms();
            Vector3 Surface(float u,float angle)
            {
                float r=.154f*Pow(Max(.0001f,Sin(u*PI)),.61f)*(.82f+.24f*Sin(u*PI*2.39f)+.024f*Sin(9*angle))
                    *(1-.63f*Exp(-Pow((u-.56f)*9,2)));
                return Rad(angle)*r+Up(.46f*u-.014f)+Vector3.right*(.043f*u*u);
            }
            for(int v=0;v<28;v++)for(int i=0;i<41;i++)
            {
                float u=v/28f,t=u+1f/28,a=2*PI*i/41,b=a+2*PI/41;
                gourd.Quad(Surface(u,a),Surface(t,a),Surface(t,b),Surface(u,b),Tone(i%5==0?0xaa6f30:0xbc843d,.061f));
            }
            gourd.Tube(new(.043f,.427f,0),new(.084f,.511f,.017f),.017f,.009f,Ink(0x6e482c),9);
            Detail("Dry gourd",gourd);
            var flames=new Forms();
            for(int k=0;k<51;k++)
            {
                var p=Rad(k*2.4f)*R(.05f,.27f);
                float height=R(.32f,.71f);
                var side=Vector3.Cross(p.normalized,Vector3.up);
                var a=p+Up(.14f);
                var b=p*.71f+Up(.21f+height*.29f);
                var tip=p*.45f+Up(height+.071f);
                flames.Quad(a-side*.067f,a+side*.067f,b+side*.041f,b-side*.041f,Color.white);
                flames.Tri(b-side*.041f,b+side*.041f,tip,Color.white);
            }
            Detail("Flame",flames);
            AssignField(j.sites[7].prop.GetComponent<MeshRenderer>(),fibre);
            for(int index=2;index<=5;index+=3)
            {
                var vine=new Forms();
                Vector3 At(float a)=>Rad(a)*(.17f+.014f*Sin(2.13f*a)+.015f*Cos(a*4.8f))
                    +Up(a*.0051f-.081f+.012f*Sin(a*2.9f));
                for(int v=0;v<146;v++)
                {
                    float a=.17f*v;
                    vine.Tube(At(a),At(a+.17f),.0137f,.014f,Tone(v%23<5?0x726037:0x697635,.12f),8);
                    if(v%8!=0)continue;
                    var p=At(a);
                    var end=p+Rad(a+.73f)*.094f+Up(.037f);
                    var mid=(p+end)*.5f;
                    var edge=Rad(a+2.3f)*.029f;
                    vine.Quad(p,mid+edge,end,mid+Up(.009f),Tone(0x657635));
                    vine.Quad(p,mid+Up(.009f),end,mid-edge,Tone(0x849441));
                }
                Detail(j.sites[index].prop.GetComponent<MeshFilter>().sharedMesh.name,vine);
            }
            // Hand-bound thatch fringe, split upright reeds and a woven doorway.
            var hut=GameObject.Find("Reed shelter");
            var roof=new Forms();
            for(int sign=-1;sign<=1;sign+=2)
            {
                for(int i=0;i<550;i++)
                {
                    float x=R(.56f,2.02f);
                    float y=(2.13f-x)*1.425f;
                    var top=new Vector3(x*sign,y,-2.058f-R(.001f,.032f));
                    roof.Tube(top,new(x*sign+R(-.04f,.04f),.008f,top.z),.005f,.009f,Tone(0x896032,.37f),4,false);
                }
                for(int tier=0;tier<6;tier++)
                {
                    var start=new Vector3(.48f*sign,.24f+.35f*tier,-2.125f);
                    roof.Tube(start,start+Vector3.right*sign*(1.45f-.227f*tier),.022f,.016f,Tone(0x503620),7);
                }
                for(int i=0;i<420;i++)
                {
                    float t=R(0,1);
                    var p=new Vector3(sign*(.02f+2.14f*t),3.12f*(1-t)+.038f,-2.178f);
                    roof.Tube(p,p+new Vector3(R(.01f,.16f)*sign,-R(.24f,.49f),R(-.14f,.02f)),.019f,.002f,Tone(0xaa8746,.32f),4,false);
                }
                for(int k=0;k<20;k++)
                {
                    var center=new Vector3(.51f*sign,.21f+.098f*k,-2.167f);
                    roof.Tube(center,center+Vector3.right*sign*-.71f*R(.16f,.28f),.041f,.036f,Tone(0x5d351a,.34f),6);
                }
            }
            var title="Woven porch";
            if(!hut.transform.Find(title))Shape(title,roof,fibre,hut.transform,false);
            else Detail(title,roof);
        }
        public static string Thicket()
        {
            var j=Current();
            var state=Random.state;
            try
            {
                var plant=SowUnderstory(j);
                var woods=LayerMat("Understorey",leaf,8);
                var bed=LayerMat("Turned earth",Mat("Humus"),9);
                var canopy=LayerMat("Leaf sprays",leaf,10);
                canopy.EnableKeyword("_LEAF_SPRAYS");
                var thatch=LayerMat("Reed fibres",bark,11);
                var flame=Mat("Live fire");
                if(!flame)flame=Save(new Material(Shader.Find("RaiseFarm/Kindling")),"Live fire.mat");
                var tool=LayerMat("Adze and axe",bark,12);
                tool.SetTexture("_Relief",rock.GetTexture("_Albedo"));
                AssignField(j.hoe.GetComponent<MeshRenderer>(),tool);
                AssignField(j.dibble.GetComponent<MeshRenderer>(),tool);
                AssignField(j.GetComponent<AxeLesson>().axe.GetComponent<MeshRenderer>(),tool);
                flame.shader=Shader.Find("RaiseFarm/Kindling");
                flame.SetTexture("_Grain",plain.GetTexture("_Grain"));
                EditorUtility.SetDirty(flame);
                foreach(var root in j.gameObject.scene.GetRootGameObjects())
                foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    string n=r.name;
                    if(n=="Flame")AssignField(r,flame);
                    if(n=="Wood sedge" || n=="Bracken" || n=="Bank fescue")AssignField(r,woods);
                    if(n.StartsWith("Crown ")||n=="Sun canopy")AssignField(r,canopy);
                    if(n=="Bound straw" || n=="Reed shelter" || n=="Kindling")AssignField(r,thatch);
                }
                for(int k=0;k<j.beds.Length;k++)
                {
                    var b=j.beds[k];
                    var soil=b.transform.parent;
                    if(k<3)Detail(soil.name,SoilRim());
                    AssignField(soil.GetComponent<MeshRenderer>(),bed);
                    foreach(var layer in new[]{b.hollow,b.cover,b.wet})AssignField(layer.GetComponent<MeshRenderer>(),bed);
                }
                CreekDetails(j,thatch);
                var scene=j.gameObject.scene;
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                return EditorSceneManager.SaveScene(scene)?plant.patches.Length+" patches and nine beds saved":"Save failed";
            }
            finally{Random.state=state;}
        }
    }
}