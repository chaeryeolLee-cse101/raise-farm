using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;
using System.Collections.Generic;
using System.Linq;

namespace RaiseFarm.Forest
{
    public static partial class WatchWorkshop
    {
        const string Root="Assets/RaiseFarm/",Scene=Root+"Scenes/HearthWatch.unity",
            File=Root+"Data/HearthWatch.asset", Foes=Root+"Prefabs/Watch";
        static WatchPlan plan;
        static Material paint,glow;
        static Dictionary<string,Mesh> existing;
        static Vector3 Y(float y)=>Vector3.up*y;
        static Vector3 Z(float z)=>Vector3.forward*z;
        static Vector3 X(float x)=>Vector3.right*x;
        static readonly Color timber=Ink(0x7e4c2b),wood=Ink(0x493122),rope=Ink(0xca9b5a),
            iron=Ink(0x56595a),steel=Ink(0xb3c1bc),gold=Ink(0xe3ae4c),ember=Ink(0xff512d),blue=Ink(0x53e5dc);
        static Mesh Part(string name,Forms f)
        {
            var m=f.Bake(name);
            if(existing.TryGetValue(name,out var saved)){
                // Keep references to the subasset and refresh the live vertex buffers.
                saved.Clear();
                saved.indexFormat=m.indexFormat;
                saved.vertices=m.vertices;
                saved.colors=m.colors;
                saved.normals=m.normals;
                saved.triangles=m.triangles;
                saved.RecalculateBounds();
                Object.DestroyImmediate(m);
                EditorUtility.SetDirty(saved);
                return saved;
            }
            AssetDatabase.AddObjectToAsset(m,plan);existing.Add(name,m);return m;
        }
        static Transform Empty(Transform parent,string name,Vector3 pos)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=pos;return t;
        }
        static Transform Shape(Transform parent,string name,Vector3 pos,Mesh mesh,Material mat=null)
        {
            var t=Empty(parent,name,pos);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat?mat:paint;
            return t;
        }
        static Mesh Crop(int n)
        {
            var f=new Forms();
            Color leaf=Ink(n==1?0x5e9235:n==3?0x92b849:0x899932);
            float high=n==4?1.42f:n==5?1.3f:.93f;
            int count=n==1?4:n==4 || n==5?3:n==3?1:14;
            for(int k=0;k<count;k++)
            {
                float a=k*2.4f,r=.31f*Sqrt(k/(float)count);
                Vector3 root=new(Cos(a)*r,0,Sin(a)*r),dir=new(Cos(a),0,Sin(a));
                Vector3 top=root+dir*(.052f+.04f*Sin(k))+Y(high*(.84f+.14f*Cos(k*9)));
                if(n!=3)f.Tube(root,top,n>=4?.016f:.008f,.005f,leaf,6);
                if(n==3)
                {
                    for(int i=0;i<29;i++){
                        float azimuth=i*2.4f;
                        Vector3 outwards=new Vector3(Cos(azimuth),0,Sin(azimuth)),sideways=Vector3.Cross(outwards,Vector3.up);
                        var tip=outwards*(.5f-.015f*i)+Y(.18f+.011f*i);
                        var tint=Color.Lerp(Ink(0x338148),Ink(0xdde879),i/29f);
                        var prior=Y(.02f);var l=prior;var outerEdge=prior;
                        for(int z=1;z<=6;z++){
                            float v=z/6f;
                            var mid=tip*v-Y(.11f*Sin(v*PI));
                            var nl=mid-sideways*(.146f*Sin(PI*v))+Y(.068f*Sin(v*PI));
                            var nr=mid+sideways*(.146f*Sin(PI*v))+Y(.053f*Sin(v*PI));
                            f.Quad(prior,l,nl,mid,tint);f.Quad(prior,mid,nr,outerEdge,tint*.88f);
                            f.Tube(prior,mid,.008f,.004f,tint*1.3f,5);
                            prior=mid;l=nl;outerEdge=nr;
                        }
                    }
                    for(int i=0;i<8;i++){
                        float angle=i*2.4f;
                        f.Oval(Y(.237f+i*.009f)+Quaternion.Euler(0,angle*Rad2Deg,0)*Z(.112f-i*.008f),new(.15f,.21f,.058f),
                         Color.Lerp(Ink(0x428741),Ink(0xcadd78),i/35f),8,5,Quaternion.Euler(11-i,angle*Rad2Deg,9));
                    }
                    continue;
                }
                for(int i=0;i<6;i++){
                    Vector3 p=Vector3.Lerp(root,top,.20f+.11f*i);
                    var v=Quaternion.Euler(0,166*i+k*21,0)*dir;
                    var side=Vector3.Cross(v,Vector3.up)*(n==1 || n==5?.085f:n==4?.06f:.024f);
                    Vector3 end=p+v*(n>=4?.33f:.187f)+Y(.09f);
                    var ridge=Vector3.Lerp(p,end,.51f)+Y(.058f);
                    f.Quad(p,ridge-side,end,ridge,leaf);f.Quad(p,ridge,end,ridge+side,leaf*.78f);
                    if(n==1)f.Oval(p+v*.073f-Y(.018f),new(.025f,.091f,.023f),Ink(0xa5c33e),7,4);
                }
                if(n==1)continue;
                if(n==5){
                    f.Oval(top,new(.113f,.11f,.042f),Ink(0x58361f),12,6);
                    for(int i=0;i<17;i++){
                        float angle=i*360f/17;
                        var turn=Quaternion.Euler(0,0,angle);
                        f.Oval(top+turn*Y(.137f),new(.031f,.066f,.015f),Ink(0xffb408),7,4,turn);
                    }
                }
                else if(n==4){
                    for(int i=-1;i<=1;i+=2){
                        var ear=top+X(.087f*i)-Y(.27f);
                        f.Oval(ear,new(.061f,.17f,.061f),Ink(0xf0be34),10,7,Quaternion.Euler(0,0,-16*i));
                        f.Tube(ear+Y(.14f),ear+Y(.23f),.026f,.002f,rope,6);
                    }
                }
                else{
                    var color=n==6?blue:n==0?Ink(0xd8a13c):Ink(0xf7cd67);
                    var axis=(Y(1)+dir*(n==0?.64f:.24f)).normalized;
                    for(int i=0;i<11;i++){
                        var at=top+axis*(i*.015f)+X(.008f*Sin(i*4));
                        f.Oval(at,new(.022f,.029f,.017f),color*(.85f+.12f*Cos(i)),6,4);
                        if(n==2)f.Tube(at,at+axis*.088f+X(.024f*Sin(i*4)),.002f,0,color,4);
                    }
                }
            }
            return Part("Harvest "+n,f);
        }
        static Mesh Weapon(int n)
        {
            var f=new Forms();bool gun=n>=4;Color metal=n==1?Ink(0xbd7737):n==6?Ink(0x478399):iron;
            f.Tube(Y(-.15f),Y(.113f),.019f,.019f,wood,12);
            for(int i=-10;i<10;i++)f.Tube(Y(i*.01f),Y(i*.01f+.008f),.020f,.020f,i%4==1?rope:timber,12);
            if(n==0 || n==1)
            {
                float h=n==0?.66f:.141f;
                if(n==0){
                    for(int k=0;k<14;k++){
                        float a=k*PI/7;
                        var v=new Vector3(Cos(a),0,Sin(a))*.0182f;
                        f.Tube(v+Y(.131f+.03f*Sin(12*a)),v+Y(.56f+.025f*Sin(7*a)),.0008f,.0004f,k%3==0?rope*.71f:wood,4);
                    }
                    for(int k=0;k<6;k++) f.Tube(Y(.496f+k*.009f),Y(.503f+k*.009f),.0204f,.0204f,wood);
                }
                f.Tube(Y(-.21f),Y(h),.017f,.019f,n==0?timber:wood,10);
                if(n==1)f.Tube(new(-.133f,h,0),new(.133f,h,0),.019f,.019f,gold,12);
                for(int i=0;i<9;i++)f.Tube(Y(h-.008f*i),Y(h-.008f*i-.006f),.023f,.023f,rope,10);
                float w=n==0?.041f:.044f;
                Vector3 l=new(-w,h+.055f,0),r=new(w,h+.055f,0),tip=Y(h+(n==0?.246f:.61f));
                for(int i=-1;i<=1;i+=2){
                    var spine=Y(h+.05f)+Z(.017f*i);
                    f.Tri(l,spine,tip,metal);f.Tri(spine,r,tip,n==0?steel:gold);
                    f.Tri(l,Y(h),spine,iron);f.Tri(r,spine,Y(h),metal);
                }
                for(int i=-1;i<=1;i+=2)
                {
                    var v=X(i*w)+Y(h+.055f);
                    f.Tube(v,tip,.004f,.0001f,n==0?iron:rope,5);
                    if(n==0){
                        f.Tube(Y(h-.02f)+X(-i*.018f)+Z(.013f),v+Z(.008f),.006f,.006f,timber,7);
                        for(int k=0;k<5;k++){
                            var at=Vector3.Lerp(v,tip,.16f*k);
                            f.Tri(at,at+Y(.032f)-X(.006f*i),Y(at.y+.018f)+Z(.014f),k%2==0?steel*.81f:iron);
                        }
                    }
                    else{
                        for(int k=0;k<5;k++)f.Tube(X(i*(.038f+.018f*k))+Y(h),X(i*(.046f+.018f*k))+Y(h),.021f,.021f,metal,9);
                        f.Oval(Y(h)+X(.132f*i),Vector3.one*.026f,metal,10,6);
                    }
                }
                f.Oval(Y(-.145f),new(.026f,.028f,.026f),n==1?gold:rope);
            }
            if(n==2 || n==3)
            {
                bool cross=n==2;
                if(cross){
                    f.Bar(new(0,.068f,-.091f),new(0,.067f,.61f),.054f,timber,.064f);
                    for(int i=-1;i<=1;i+=2){
                        f.Bar(new(i*.017f,.103f,-.09f),new(i*.017f,.103f,.597f),.008f,steel,.01f);
                        for(int z=0;z<6;z++)f.Oval(new(i*.027f,.071f,z*.098f),Vector3.one*.007f,gold);
                    }
                    for(int i=0;i<5;i++)f.Tube(new(0,.066f,.41f+.014f*i),new(0,.066f,.418f+.014f*i),.041f,.041f,rope);
                }
                var at=cross?new Vector3(0,.094f,.58f):Vector3.zero;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var prior=at;
                    for(int j=1;j<=9;j++)
                    {
                        float u=j/9f;
                        var end=at+(cross?X(.39f):Y(.61f))*(sign*u)-Z(.18f*u*u);
                        f.Tube(prior,end,.021f-.01f*u,.019f-.011f*u,j==8?gold:wood,9);
                        prior=end;
                    }
                    f.Tube(prior,at-Z(cross?.38f:.29f),.0023f,.0023f,rope,5);
                }
                var bolt=Y(cross?.12f:.086f)-X(cross?0:.026f);
                f.Tube(bolt-Z(cross?.105f:.17f),bolt+Z(.72f),.007f,.007f,rope);
                f.Tube(bolt+Z(.7f),bolt+Z(.786f),.021f,.001f,steel);
            }
            if(gun){
                Color stock=n==4?timber:n==5?Ink(0x485341):metal;
                f.Bar(new(0,.036f,-.177f),new(0,.077f,.38f),.066f,stock,.064f);
                f.Tube(new(0,.08f,-.116f),new(0,.08f,.325f),.044f,.037f,stock,9);
                for(int i=-1;i<=1;i+=2){
                    f.Tube(new(i*.023f,.122f,-.04f),new(i*.023f,.122f,.31f),.004f,.004f,steel,7);
                    for(int z=0;z<11;z++)
                        f.Box(new(i*.033f,.086f,.098f+z*.019f),new(.009f,.021f,.009f),n==6?blue:iron);
                }
                f.Oval(new(.044f,.106f,.028f),Vector3.one*.014f,steel);
                f.Tube(new(-.043f,.072f,.041f),new(.043f,.072f,.041f),.007f,.007f,steel,8);
                f.Tube(new(0,.114f,-.06f),new(0,.114f,.72f),.032f,.017f,iron,14);
                for(int i=0;i<11;i++)f.Tube(new(0,.114f,.19f+.04f*i),new(0,.114f,.202f+.04f*i),.031f,.031f,n==6?blue:metal,10);
                f.Box(new(0,.157f,.57f),new(.013f,.04f,.02f),steel);
                f.Box(new(0,.143f,.025f),new(.05f,.025f,.033f),iron);
                if(n>=5)f.Box(new(0,.006f,.162f),new(.05f,.178f,.079f),iron,Quaternion.Euler(-9,0,0));
            }
            return Part("Watch arm "+n,f);
        }
        static GameObject Enemy(RaiderKind kind)
        {
            string name=kind.ToString();
            var root=new GameObject(name);
            var r=root.AddComponent<Raider>();r.kind=kind;
            var f=new Forms();var h=new Forms();var legs=new Forms();var foot=new Forms();var eyes=new Forms();
            bool boar=kind==RaiderKind.Boar;
            Color hide=boar?Ink(0x604432):Ink(0x767368),dark=Ink(0x282728);
            Color coat=kind switch{RaiderKind.Scout=>Ink(0xab552e),RaiderKind.Soldier=>Ink(0x723525),RaiderKind.Knight=>Ink(0x435376),_=>Ink(0x484f40)};
            var bulk=boar?1.2f:1;
            Vector3 face=Vector3.zero;
            if(r.Beast)
            {
                f.Oval(new(0,.56f,0),new(.223f*bulk,.24f*bulk,.57f),hide,12,7);
                f.Oval(new(0,.61f,.27f),new(.24f*bulk,.31f*bulk,.33f),hide*.87f,10,7);
                f.Oval(new(0,.63f,-.35f),new(.19f,.225f,.24f),hide);
                f.Tube(new(0,.68f,-.47f),new(.037f,.38f,-.88f),.079f,.025f,hide,8);
                for(int n=0;n<10;n++){
                    float z=-.07f+n*.052f;
                    f.Tube(new(0,.77f,z),new(0,.89f+.05f*Sin(n*.34f),z-.109f),.096f,.006f,hide*.62f,6);
                }
                face=new(0,.729f,.49f);
                h.Oval(Vector3.zero,new(.207f,.2f,.214f),hide,10,7);
                h.Tube(new(0,-.05f,.1f),new(0,-.109f,.348f),.146f,.078f,hide*.83f,9);
                h.Oval(new(0,-.11f,.34f),new(.085f,.057f,.064f),dark);
                h.Oval(new(0,-.179f,.2f),new(.08f,.05f,.126f),hide*.58f);
                for(int i=-1;i<=1;i+=2){
                    h.Tube(new(i*.133f,.088f,0),new(i*.19f,boar?.21f:.31f,-.047f),.088f,.007f,hide,5);
                    h.Tube(new(.09f*i,-.148f,.24f),new(.133f*i,boar?.032f:-.079f,.31f),.032f,.003f,rope,6);
                    eyes.Oval(new(.107f*i,.028f,.188f),new(.038f,.014f,.023f),Ink(0xff9144),7,4,Quaternion.Euler(0,0,i*17));
                }
                legs.Tube(Y(.042f),Y(-.264f)+Z(-.048f),.117f,.047f,hide);
                foot.Tube(Z(-.048f),Y(-.259f),.053f,.031f,hide*.73f);
                foot.Oval(Y(-.256f)+Z(.035f),new(.055f,.041f,.081f),dark);
            }
            else if(r.Flying)
            {
                f.Oval(Vector3.zero,new(.285f,.15f,.24f),metallic(),12,6);
                for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){
                    var p=new Vector3(x*.4f,.084f,z*.259f);
                    f.Bar(Vector3.zero,p,.044f,iron);
                    f.Tube(p,p+Y(.058f),.061f,.056f,steel);
                    f.Oval(p+Y(.06f),new(.208f,.008f,.022f),dark);
                }
                Color metallic()=>Ink(0x577882);
                face=new(0,-.039f,.174f);
                h.Oval(Vector3.zero,new(.122f,.099f,.112f),dark);
                eyes.Oval(Z(.09f),new(.071f,.038f,.04f),ember);
            }
            else
            {
                bool bot=kind==RaiderKind.Walker;
                bool metal=kind!=RaiderKind.Scout;
                bool knight=kind==RaiderKind.Knight;
                Color suit=bot?iron:coat,mask=metal?iron:wood;
                f.Tube(Y(.687f),Y(1.06f),.267f,.19f,suit,10);
                f.Tube(Y(1.01f),Y(1.384f),.19f,.267f,suit,12);
                f.Oval(Y(1.39f),new(.288f,.118f,.222f),suit);
                f.Tube(Y(.93f),Y(1.012f),.223f,.215f,wood,12);
                f.Box(new(0,.98f,.213f),new(.104f,.065f,.021f),gold);
                f.Bar(new(-.155f,.98f,.128f),new(.22f,1.39f,.144f),.064f,timber,.027f);
                if(metal)for(int i=0;i<4;i++)f.Tube(Y(1.1f+i*.074f),Y(1.165f+i*.074f),.229f+i*.014f,.239f+i*.014f,mask*(1+.1f*i),10);
                f.Tube(Y(1.396f),Y(1.565f),.11f,.093f,mask);
                face=Y(1.594f);
                h.Oval(Vector3.zero,new(.154f,.189f,.154f),mask,12,8);
                h.Oval(Z(.093f)-Y(.027f),new(.123f,.127f,.071f),dark);
                h.Oval(Y(.086f),new(.179f,.144f,.184f),mask*1.24f,10,7);
                h.Tube(Y(.045f),Y(.088f),.181f,.173f,knight?gold:suit,12);
                if(knight)h.Oval(new(0,.244f,-.054f),new(.039f,.132f,.17f),Ink(0xa03626));
                if(bot)h.Box(Z(.123f),new(.33f,.129f,.122f),dark);
                eyes.Box(new(0,.008f,bot?.191f:.172f),new(.18f,.025f,.019f),ember);
                legs.Tube(Y(.022f),Y(-.384f),.124f,.085f,bot?iron:wood);
                foot.Tube(Vector3.zero,Y(-.384f),.093f,.058f,dark);
                foot.Oval(new(0,-.371f,.038f),new(.083f,.07f,.141f),dark);
            }
            r.body=Shape(root.transform,"Body",Vector3.zero,Part(name+" body",f));
            r.head=Shape(r.body,"Head",face,Part(name+" head",h));
            Shape(r.head,"Eyes",Vector3.zero,Part(name+" eyes",eyes),glow);
            r.legs=new Transform[r.Beast?4:r.Flying?0:2];r.forelegs=new Transform[r.legs.Length];
            if(!r.Flying)
            {
                var hip=Part(name+" leg",legs);var paw=Part(name+" foot",foot);
                for(int i=0;i<r.legs.Length;i++){
                    var pos=new Vector3(i%2==0?-.121f:.121f,r.Beast?.548f:.81f,r.Beast?(i<2?.295f:-.327f):0);
                    r.legs[i]=Shape(r.body,"Hip",pos,hip);
                    r.forelegs[i]=Shape(r.legs[i],"Joint",Y(r.Beast?-.255f:-.38f),paw);
                }
            }
            if(!r.Beast && !r.Flying)for(int i=-1;i<=1;i+=2){
                var arm=new Forms();
                arm.Tube(Vector3.zero,new(i*.054f,-.304f,-.04f),.092f,.068f,coat);
                arm.Oval(Vector3.zero,new(.14f,.12f,.135f),iron);
                var fist=new Vector3(i*.036f,-.56f,.03f);
                arm.Tube(new(i*.054f,-.304f,-.04f),fist,.079f,.054f,wood);
                arm.Oval(fist,new(.077f,.083f,.067f),timber);
                if(i>0){
                    arm.Tube(fist-Z(.17f),fist+Z(.26f),.026f,.031f,wood);
                    arm.Tube(fist+Z(.22f),fist+Z(.6f),.062f,.007f,steel,6);
                }else arm.Oval(fist+Y(.145f),new(.056f,.285f,.25f),coat,12,6);
                Shape(r.body,i>0?"Strike":"Guard",new(.251f*i,1.363f,0),Part(name+" arm "+i,arm));
            }
            var warn=new Forms();
            warn.Tube(Y(.044f),Y(.23f),.023f,.044f,ember);
            warn.Oval(Y(-.025f),Vector3.one*.032f,ember);
            r.warning=Shape(r.body,"Warning",Y(r.Beast?1.16f:r.Flying?.38f:2.04f),Part(name+" warning",warn),glow).gameObject;
            r.warning.SetActive(false);
            var saved=PrefabUtility.SaveAsPrefabAsset(root,Foes+"/"+name+".prefab");
            Object.DestroyImmediate(root);return saved;
        }
        static Mesh Home(int age)
        {
            var f=new Forms();
            if(age==0)
            {
                for(int i=-1;i<=1;i+=2)for(int k=-1;k<=1;k+=2)
                    f.Tube(new(.45f*i,0,.33f*k),new(.45f*i,1.23f,.33f*k),.051f,.043f,wood);
                for(int i=0;i<8;i++)
                    f.Box(Y(.23f+.085f*i),new(.94f,.078f,.696f),timber*(.8f+.08f*(i%4)));
                for(int i=-1;i<=1;i+=2)
                    f.Box(Y(1.26f)+X(.32f*i),new(.78f,.12f,1.04f),rope*.71f,Quaternion.Euler(0,0,-i*31));
                for(int i=0;i<13;i++)
                    f.Tube(new(-.32f+.055f*i,.9f,0),new(-.32f+.055f*i,1.047f,.019f),.039f,.019f,gold);
            }
            if(age==0){
                for(int side=-1;side<=1;side+=2){
                    var start=Y(1.55f)+X(.012f*side);
                    for(int n=0;n<52;n++){
                        float z=(n-25.5f)*.021f;
                        var a=start+Z(z);
                        var b=new Vector3(side*(.695f+.021f*Sin(27*n)),1.126f+.021f*Cos(17*n),z);
                        f.Tube(a,b,.016f,.019f,rope*(.67f+.21f*Sin(12*n)),6);
                        for(int t=0;t<3;t++)
                            f.Tube(b-Z(t*.006f),b+new Vector3(side*(.032f+.011f*t),-.083f+.027f*Cos(n*7+t),-t*.006f),.006f,.002f,timber,4);
                    }
                    for(int i=0;i<4;i++){
                        var pt=new Vector3(side*(.148f*i+.063f),1.54f-.088f*i,0);
                        f.Tube(pt-Z(.569f),pt+Z(.569f),.018f,.018f,wood,7);
                    }
                    for(int i=0;i<4;i++){
                        var pt=X(side*.457f)+Y(.383f+i*.02f);
                        f.Tube(pt-Z(.343f),pt+Z(.343f),.013f,.013f,rope);
                    }
                    for(int n=0;n<6;n++){
                        var a=Y(.32f+.081f*n)+Z(.359f*side);
                        f.Tube(a-X(.463f),a+X(.463f),.044f,.041f,n%2==0?timber:wood,9);
                    }
                }
                f.Tube(Y(1.58f)-Z(.61f),Y(1.58f)+Z(.61f),.046f,.043f,timber,9);
            }
            if(age==1){
                for(int i=-1;i<=1;i+=2){
                    f.Bar(new(i*.494f,.22f,-.41f),new(-i*.494f,.81f,-.41f),.071f,rope);
                    f.Bar(new(i*.494f,.22f,.41f),new(-i*.494f,.81f,.41f),.071f,rope);
                }
                f.Tube(Y(1.5f),Y(2.17f),.025f,.025f,wood);
                f.Tri(Y(2.16f),Y(1.87f),new(.42f,2.03f,0),Ink(0xbf4f25));
            }
            if(age==2)for(int i=0;i<14;i++){
                float a=i*PI/7;
                f.Oval(new(.54f*Cos(a),.122f,.419f*Sin(a)),new(.162f,.166f,.151f),iron*(.86f+.2f*Cos(a*4)));
            }
            if(age==3)for(int i=-1;i<=1;i+=2)for(int n=0;n<6;n++)
                f.Box(new(i*(.063f+.118f*n),1.607f-n*.069f,0),new(.154f,.058f,1.14f),Ink(n%2==0?0x93432a:0xa45240),Quaternion.Euler(0,0,-i*31));
            if(age==4){
                f.Tube(X(-.39f),new(-.39f,2.4f,0),.147f,.109f,iron,12);
                for(int k=0;k<4;k++)f.Tube(new(-.39f,1.47f+.27f*k,0),new(-.39f,1.518f+.27f*k,0),.155f,.155f,steel);
            }
            if(age==5)for(int i=0;i<7;i++)
                f.Box(new(.12f+i*.079f,1.633f-.046f*i,0),new(.073f,.033f,1.05f),Ink(0x225679),Quaternion.Euler(0,0,-31));
            if(age==6){
                for(int i=0;i<20;i++){
                    float a=i*PI/10;
                    f.Bar(new(.492f*Cos(a),2.54f,.492f*Sin(a)),new(.492f*Cos(a+.31416f),2.54f,.492f*Sin(a+.31416f)),.042f,blue);
                }
                f.Oval(Y(2.53f),Vector3.one*.115f,blue,9,6);
            }
            return Part("Granary "+age,f);
        }
        static Mesh Equipment(int index)
        {
            var f=new Forms();
            f.Box(Y(.39f),new(.55f,.46f,.81f),index==1?Ink(0x477051):Ink(0xad532d));
            f.Tube(Y(.54f),Y(.83f),.24f,.218f,iron);
            f.Tube(Y(.83f),Y(.94f),.216f,.09f,steel);
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){
                var p=new Vector3(.22f*x,.22f,.26f*z);
                f.Tube(p,p+X(.15f*x),.23f,.23f,Ink(0x2a2721),12);
                f.Tube(p,p+X(.159f*x),.103f,.103f,rope,12);
            }
            for(int j=-2;j<=2;j++)f.Bar(new(.11f*j,.31f,.32f),new(.11f*j,.08f,.71f),.042f,iron);
            if(index==2)f.Oval(Y(.921f),Vector3.one*.1f,blue);
            return Part("Agriculture "+index,f);
        }
        static Mesh Plough(int n)
        {
            var f=new Forms();var end=new Vector3(0,.265f,.353f);
            f.Bar(end-X(.11f+n*.014f),end+X(.11f+n*.014f),.068f,n==1?timber:iron);
            for(int i=-n;i<=n;i++){
                var p=end+X(i*.031f);
                f.Tube(p,p+Z(.092f),.021f,.006f,n==1?rope:n==6?blue:steel);
            }
            return Part("Tines "+n,f);
        }
        static void Seasons(Journey j)
        {
            Age Record(int i,string title,string tool,string arm,string description,RaiderKind low,RaiderKind high,int score,
                int span,float seconds,int power,float cooldown,float reach,int hp,int count,float speed)
            {
                return new Age{name=title,implement=tool,weapon=arm,threat=description,target=score,
                    reachBeds=span,digSeconds=seconds,power=power,interval=cooldown,reach=reach,
                    life=hp,raid=count,speed=speed,raider=low,lieutenant=high,style=(WeaponKind)i,
                    toolMesh=Plough(i),weaponMesh=Weapon(i),homeUpgrade=Home(i)};
            }
            plan.ages=new[]{
                Record(0,"석기","맨손","돌창","늑대와 멧돼지",RaiderKind.Wolf,RaiderKind.Boar,100,1,j.plan.handSeconds,24,.74f,3.35f,41,3,1.04f),
                Record(1,"청동기","청동 괭이","청동검","약탈 부족",RaiderKind.Scout,RaiderKind.Boar,148,1,2.15f,35,.57f,3.17f,68,4,1.2f),
                Record(2,"철기","철제 쟁기","쇠뇌","철갑 약탈자",RaiderKind.Soldier,RaiderKind.Knight,192,3,2.08f,65,.88f,15,105,5,1.25f),
                Record(3,"중세","물길 쟁기","장궁","기사단",RaiderKind.Knight,RaiderKind.Soldier,246,3,1.48f,54,.59f,18,124,6,1.31f),
                Record(4,"산업","증기 경운기","소총","소총 용병",RaiderKind.Soldier,RaiderKind.Gunner,295,9,1.26f,96,.61f,20,174,6,1.41f),
                Record(5,"현대","트랙터","자동소총","기계화 부대",RaiderKind.Gunner,RaiderKind.Walker,360,9,.86f,46,.19f,24,224,7,1.5f),
                Record(6,"미래","자동 경작기","전기 발사기","드론과 보행 기계",RaiderKind.Drone,RaiderKind.Walker,0,9,.47f,82,.22f,25,316,8,1.66f)
            };
            Cultivar Seed(int i,string name,int points,int goods,float time)=>new Cultivar{name=name,points=points,goods=goods,seconds=time,plant=i==0?j.beds[0].millet.GetComponent<MeshFilter>().sharedMesh:Crop(i)};
            plan.crops=new[]{Seed(0,"조",21,5,6),Seed(1,"콩",26,9,7),Seed(2,"밀",32,12,6),
                Seed(3,"배추",38,15,8),Seed(4,"옥수수",45,19,7),Seed(5,"해바라기",53,23,8),Seed(6,"빛이삭",64,30,6)};
            plan.calendar=new[]{RaidKind.Pack,RaidKind.Mist,RaidKind.Rest,RaidKind.Siege,RaidKind.Pack,RaidKind.Rest,RaidKind.Mist,RaidKind.Siege};
            plan.forecasts=new[]{"숲의 습격","안개 습격","고요한 밤","대규모 침공"};
            plan.invaders=System.Enum.GetValues(typeof(RaiderKind)).Cast<RaiderKind>().Select(Enemy).ToArray();
            plan.embers=glow;
            var trace=AssetDatabase.LoadAllAssetsAtPath(File).OfType<Material>().FirstOrDefault(t=>t.name=="Arrow light");
            if(!trace){trace=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="Arrow light"};AssetDatabase.AddObjectToAsset(trace,plan);}
            trace.SetColor("_BaseColor",Ink(0xffce77));plan.tracer=trace;
        }
        static void Surfaces(FarmWatch w,Journey j)
        {
            var weapon=AssetDatabase.LoadAssetAtPath<Material>(Root+"Data/Woodland/Adze and axe.mat");
            var structure=AssetDatabase.LoadAssetAtPath<Material>(Root+"Data/Woodland/Hemp and leather.mat");
            w.blade.GetComponent<MeshRenderer>().sharedMaterial=weapon;
            w.farmTool.GetComponent<MeshRenderer>().sharedMaterial=weapon;
            foreach(var e in w.changes.Take(6))e.GetComponent<MeshRenderer>().sharedMaterial=structure;
            foreach(var o in w.walls.Concat(w.stakes))o.GetComponent<MeshRenderer>().sharedMaterial=structure;
            // A short clear approach, facing the ready-to-harvest plant.
            j.transform.position=new(-.51f,.037f,-3.86f);
        }

        public static string RefreshParts()
        {
            var scene=EditorSceneManager.GetActiveScene();
            if(Application.isPlaying || scene.name!="HearthWatch" || scene.isDirty)return "Open a clean HearthWatch";
            var w=Object.FindFirstObjectByType<FarmWatch>();var j=Object.FindFirstObjectByType<Journey>();
            plan=w.data;existing=AssetDatabase.LoadAllAssetsAtPath(File).OfType<Mesh>().ToDictionary(m=>m.name);
            // The original greybox generator cannot rebuild the Blender UVs or material channels.
            if(existing.ContainsKey("Harvest 0"))return "This scene uses the Blender art set. See docs/WOODLAND_ART.md.";
            for(int n=0;n<7;n++)Weapon(n);
            Crop(3);Home(0);
            Surfaces(w,j);
            EditorUtility.SetDirty(w);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
            return EditorSceneManager.SaveScene(scene)?"Refined":"Save failed";
        }
        public static string Build()
        {
            var source=EditorSceneManager.GetActiveScene();
            if(Application.isPlaying || source.isDirty || source.name!="ForestClearing")return "Needs a clean ForestClearing in edit mode";
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene))return "Scene already exists";
            if(!EditorSceneManager.SaveScene(source,Scene,true))return "Scene copy failed";
            var scene=EditorSceneManager.OpenScene(Scene);
            plan=AssetDatabase.LoadAssetAtPath<WatchPlan>(File);
            if(!plan){plan=ScriptableObject.CreateInstance<WatchPlan>();AssetDatabase.CreateAsset(plan,File);}
            existing=AssetDatabase.LoadAllAssetsAtPath(File).OfType<Mesh>().ToDictionary(m=>m.name);
            if(!AssetDatabase.IsValidFolder(Foes))AssetDatabase.CreateFolder(Root+"Prefabs","Watch");
            var j=Object.FindFirstObjectByType<Journey>();var w=j.gameObject.AddComponent<FarmWatch>();w.data=plan;
            paint=j.GetComponent<AxeLesson>().wood;glow=AssetDatabase.LoadAssetAtPath<Material>(Root+"Data/Woodland/Embers.mat");
            Seasons(j);
            var depot=w.depot=Empty(null,"Granary",new(-2.79f,0,-2.97f));
            var store=depot.gameObject.AddComponent<BoxCollider>();store.size=new(.91f,1.12f,.68f);store.center=Y(.56f);
            w.changes=new Transform[7];
            for(int i=0;i<7;i++){
                w.changes[i]=Shape(depot,plan.ages[i].name,Vector3.zero,plan.ages[i].homeUpgrade,i==6?glow:paint);
                w.changes[i].gameObject.SetActive(i==0);
            }
            w.plants=j.beds.Select(b=>b.millet.GetComponent<MeshFilter>()).ToArray();
            w.weapon=Shape(j.hand.parent,"Arms",new(.21f,-.17f,.43f),plan.ages[0].weaponMesh);
            w.blade=w.weapon.GetComponent<MeshFilter>();
            var flare=new Forms();
            flare.Oval(Vector3.zero,new(.048f,.041f,.119f),Ink(0xffbf53),7,4);
            Shape(w.weapon,"Muzzle",new(0,.12f,.72f),Part("Flash",flare),glow).gameObject.SetActive(false);
            w.weapon.gameObject.SetActive(false);
            w.cultivator=Shape(j.hoe,"Replaceable tines",Vector3.zero,plan.ages[1].toolMesh);
            w.farmTool=w.cultivator.GetComponent<MeshFilter>();w.cultivator.gameObject.SetActive(false);
            var fence=new Forms();var spikes=new Forms();
            for(int i=-4;i<=4;i++){
                var p=X(i*.133f);
                fence.Tube(p,p+Y(.72f),.057f,.049f,timber,8);
                fence.Tube(p+Y(.72f),p+Y(.85f+.055f*Sin(i*13)),.049f,.003f,rope,8);
                spikes.Tube(p,p+Y(.32f)+Z(.226f),.043f,.002f,timber,6);
                spikes.Tube(p+Y(.218f)+Z(.155f),p+Y(.36f)+Z(.254f),.024f,.002f,steel,6);
            }
            for(int i=0;i<2;i++){
                fence.Bar(new(-.63f,.19f+i*.38f,.069f),new(.63f,.19f+i*.38f,.069f),.073f,wood);
                spikes.Tube(new(-.61f,.054f,i*.14f),new(.61f,.054f,i*.14f),.051f,.051f,wood);
            }
            var wall=Part("Bound palisade",fence);var spike=Part("Stakes",spikes);
            w.walls=new GameObject[4];w.stakes=new GameObject[4];
            for(int i=0;i<4;i++){
                var d=FarmWatch.Directions[i];
                var v=Shape(depot,"Wall "+i,d*.97f,wall);v.rotation=Quaternion.LookRotation(d);
                var t=Shape(depot,"Trap "+i,d*1.37f,spike);t.rotation=v.rotation;
                w.walls[i]=v.gameObject;w.stakes[i]=t.gameObject;
                v.gameObject.SetActive(false);t.gameObject.SetActive(false);
            }
            var stand=new Forms();stand.Tube(Vector3.zero,Y(1.45f),.046f,.036f,wood);
            stand.Tube(Y(1.24f),Y(1.333f),.076f,.122f,iron);
            stand.Tube(Y(1.55f),Y(1.66f),.128f,.026f,wood);
            for(int k=0;k<4;k++){
                var p=Quaternion.Euler(0,k*90,0)*Z(.094f);
                stand.Tube(p+Y(1.3f),p+Y(1.563f),.013f,.013f,iron);
            }
            var paper=new Forms();paper.Tube(Y(1.33f),Y(1.55f),.092f,.089f,Ink(0xffb13e),9);
            var post=Part("Lantern",stand);var light=Part("Oil paper",paper);
            var at=new Vector3[]{new(-2.21f,0,-2.45f),new(2.28f,0,-2.38f),new(-3.83f,0,-2.94f),new(2.41f,0,1.62f)};
            w.lanterns=new GameObject[at.Length];
            for(int i=0;i<at.Length;i++){
                var pole=Shape(null,"Lantern "+i,at[i],post);
                w.lanterns[i]=Shape(pole,"Paper",Vector3.zero,light,glow).gameObject;
                w.lanterns[i].SetActive(false);
            }
            w.machines=new GameObject[3];
            for(int i=0;i<3;i++){
                w.machines[i]=Shape(null,"Field engine "+i,new(2.48f,0,-.96f+i*.995f),Equipment(i)).gameObject;
                w.machines[i].SetActive(false);
            }
            w.sunlight=scene.GetRootGameObjects().Where(o=>o.name=="Light through leaves").ToArray();
            var sky=new Material(Shader.Find("RaiseFarm/ButtermilkSky")){name="Watch sky"};
            AssetDatabase.AddObjectToAsset(sky,plan);RenderSettings.skybox=sky;
            foreach(var p in j.sites)if(p.kind==Supply.Hemp)p.prop.position=new(-1.62f,.075f,-3.18f);
            Surfaces(w,j);
            EditorUtility.SetDirty(plan);EditorUtility.SetDirty(w);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
            return EditorSceneManager.SaveScene(scene)?"HearthWatch ready: "+plan.ages.Length+" ages, "+plan.invaders.Length+" enemies":"Not saved";
        }
    }
}
