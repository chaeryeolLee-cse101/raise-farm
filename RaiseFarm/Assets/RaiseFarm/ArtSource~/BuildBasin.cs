// Run PassMarkers.py and CoastalTrees.py in Blender first. Evaluate this file in the FiveSeasons scene in Edit Mode.
// The four bends, approach markers and baked surfaces share the granary coordinate system.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using RaiseFarm.Forest;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

class PassMesh {
    public List<Vector3> pos=new();
    public List<Color32> tint=new();
    public List<Vector2> uv=new();
    public List<Vector3> shading=new();
    public List<Vector2> cloth=new();
    public List<int> index=new();
    public void V(Vector3 p, Color32 c, float wind=0,float glow=0) {
        pos.Add(p);tint.Add(c);uv.Add(new Vector2(wind,glow));
    }
    public void Quad(int a,int b,int c,int d){
        index.Add(a);index.Add(b);index.Add(c);index.Add(c);index.Add(d);index.Add(a);
    }
    public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 bottom,Color32 top,float wind=0) {
        int n=pos.Count;
        V(a,bottom);V(b,bottom);V(c,top,wind);V(d,top,wind);
        Quad(n,n+1,n+2,n+3);
    }
    public void Tri(Vector3 a,Vector3 b,Vector3 c,Color32 col){
        int n=pos.Count;V(a,col);V(b,col);V(c,col);index.Add(n);index.Add(n+1);index.Add(n+2);
    }
    public void Write(Mesh m){
        m.Clear();
        m.indexFormat=pos.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16;
        m.SetVertices(pos);m.SetColors(tint);m.SetUVs(0,uv);m.SetTriangles(index,0);
        if(shading.Count>0){m.SetNormals(shading);m.SetUVs(1,cloth);}else m.RecalculateNormals();
        m.RecalculateBounds();
    }
    public Mesh Save(string name){
        string path="Assets/RaiseFarm/Models/Basin/"+name+".asset";
        var m=AssetDatabase.LoadMainAssetAtPath(path) as Mesh;
        bool fresh=!m;
        if(fresh)m=new Mesh{name=name};
        Write(m);
        if(fresh)AssetDatabase.CreateAsset(m,path);else EditorUtility.SetDirty(m);
        return m;
    }
}
class Basin {
    const float outset=4.8f, rimScale=1.43f;
    const string matRoot="Assets/RaiseFarm/Materials/Basin/";
    public string source;
    public FarmWatch w;
    public Vector3 center;
    System.Random rng=new(26018);
    Material ground,stone,grass,fabric,peaks,ocean,foliage;
    Transform root;
    float R(float lo=0,float hi=1)=>Lerp(lo,hi,(float)rng.NextDouble());
    Color32 Tone(int rgb,float value=1)=>new Color32((byte)Clamp((rgb>>16)*value,0,255),(byte)Clamp(((rgb>>8)&255)*value,0,255),(byte)Clamp((rgb&255)*value,0,255),255);
    Vector3 Polar(float a)=>new Vector3(Sin(a),0,Cos(a));
    Transform Node(string name,Transform par,Vector3 p,float yaw=0){
        var t=par?par.Find(name):GameObject.Find(name)?.transform;
        if(!t)t=new GameObject(name).transform;
        t.SetParent(par,false);t.localPosition=p;t.localRotation=Quaternion.Euler(0,yaw,0);return t;
    }
    T Part<T>(Transform t) where T:Component =>t.TryGetComponent<T>(out var existing)?existing:t.gameObject.AddComponent<T>();
    Transform Draw(PassMesh geo, string label,Transform par,Material mat,bool cast=true){
        var t=Node(label,par,zero);
        Part<MeshFilter>(t).sharedMesh=geo.Save(label);
        var ren=Part<MeshRenderer>(t);ren.sharedMaterial=mat;
        ren.shadowCastingMode=cast?ShadowCastingMode.On:ShadowCastingMode.Off;
        ren.lightProbeUsage=LightProbeUsage.Off;ren.reflectionProbeUsage=ReflectionProbeUsage.Off;return t;
    }
    void Barrier(Transform par,string name,Vector3 position,float yaw,float span,float depth,bool solid=true){
        var box=Part<BoxCollider>(Node(name,par,position,yaw));
        box.center=up*2;box.size=new Vector3(span,6,depth);box.enabled=solid;
        // Offshore markers are for queries only. Depth limits the walker,
        // while timber can drift through the surf without hitting a box.
        if(name.StartsWith("Surf "))box.isTrigger=solid;
    }
    void Prepare(){
        if(!AssetDatabase.IsValidFolder("Assets/RaiseFarm/Models/Basin"))
            AssetDatabase.CreateFolder("Assets/RaiseFarm/Models","Basin");
        var noise=AssetDatabase.LoadAssetAtPath<Texture2D>(matRoot+"Wind.asset");
        if(!noise){
            const int n=256;
            noise=new Texture2D(n,n,TextureFormat.RGBA32,true,true){name="Wind",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
            float Layer(float x,float y,int freq,float offset){
                float Sample(float a,float b)=>PerlinNoise(a*freq+offset,b*freq+offset);
                return Lerp(Lerp(Sample(x,y),Sample(x-1,y),x),Lerp(Sample(x,y-1),Sample(x-1,y-1),x),y);
            }
            for(int i=0;i<n;i++)for(int j=0;j<n;j++){
                float x=i/(float)n,y=j/(float)n;
                float a=.42f*Layer(x,y,7,20)+.32f*Layer(x,y,18,40)+.26f*Layer(x,y,62,100);
                float b=.67f*Layer(x,y,6,33)+.22f*Layer(x,y,12,28)+.11f*Layer(x,y,24,64);
                noise.SetPixel(i,j,new Color(.5f+(a-.5f)*1.82f,.5f+(b-.5f)*1.55f,0));
            }
            noise.Apply();AssetDatabase.CreateAsset(noise,matRoot+"Wind.asset");
        }
        const string face="Assets/ThirdParty/PolyHaven/rock_face_nor_gl.jpg";
        var slopes=(TextureImporter)AssetImporter.GetAtPath(face);
        if(slopes && slopes.sRGBTexture){slopes.sRGBTexture=false;slopes.maxTextureSize=1024;slopes.SaveAndReimport();}
        Material Surface(string label,int family){
            string path=matRoot+label+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find(family<0?"RaiseFarm/Basin sky":"RaiseFarm/Highland pass"));AssetDatabase.CreateAsset(mat,path);}
            mat.SetTexture("_Noise",noise);
            if(family>=0){
                mat.SetTexture("_Rock",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/PolyHaven/"+(family==1?"rock_face":"mossy_rock")+"_Diffuse.jpg"));
                if(family==1)mat.SetTexture("_FaceNormal",AssetDatabase.LoadAssetAtPath<Texture2D>(face));
                mat.SetTexture("_Soil",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/PolyHaven/forest_floor_Diffuse.jpg"));
                mat.SetFloat("_Surface",family);mat.SetVector("_Center",center);
            }
            EditorUtility.SetDirty(mat);return mat;
        }
        ground=Surface("Sand tracks",0);ground.SetFloat("_SandStart",outset);stone=Surface("Limestone",1);grass=Surface("Wild oats",2);
        fabric=Surface("Dyed linen",3);peaks=Surface("Snow caps",4);foliage=Surface("Olive leaves",5);
        ocean=AssetDatabase.LoadAssetAtPath<Material>(matRoot+"Eastern sea.mat");
        if(!ocean){ocean=new Material(Shader.Find("RaiseFarm/Eastern sea"));AssetDatabase.CreateAsset(ocean,matRoot+"Eastern sea.mat");}
        ocean.SetTexture("_Noise",noise);ocean.SetVector("_Center",center);EditorUtility.SetDirty(ocean);
        RenderSettings.skybox=Surface("Open sky",-1);
        var cam=w.GetComponentInChildren<Camera>();cam.clearFlags=CameraClearFlags.Skybox;
        cam.farClipPlane=145;
    }
    float Creek(float z)=>Journey.BrookX(z);
    // Local X points east. The headland on the south side hides the eastern arrival.
    float Shore(float z){
        float cove=11.8f+.37f*Sin(z*.64f)+3.5f*SmoothStep(0,1,(z-3)/12);
        float point=7.85f*SmoothStep(0,1,(1.25f-z)/4.41f);
        return outset+Lerp(cove+point,8.45f,SmoothStep(0,1,(Abs(z)-15)/11));
    }
    void Sea(){
        var g=new PassMesh();
        const int rows=140,columns=128;
        for(int j=-rows;j<=rows;j++){
            float z=j*.22f;
            if(Abs(j)>87)z+=Sign(j)*(Abs(j)-87)*1.83f;
            for(int k=0;k<=columns;k++){
                float x=outset+8+k*.235f+Max(0,k-93)*1.68f;
                int i=g.pos.Count;
                g.V(new Vector3(x,-.202f,z),Tone(0xffffff),x-Shore(z));
                if(k>0 && j>-rows)g.Quad(i-columns-2,i-1,i,i-columns-1);
            }
        }
        Draw(g,"Eastern sea",root,ocean,false);
        // The outer five surf sections cross walkable rock. Keep the older
        // box objects for editing, but use the water depth at both headlands.
        for(int i=-17;i<=17;i++){
            float a=Shore(i-.5f),b=Shore(i+.5f);
            Barrier(root,"Surf "+i,new Vector3((a+b)*.5f+.86f,0,i),90+Atan(b-a)*Rad2Deg,
                Sqrt(1+(b-a)*(b-a))+.52f,.49f,i<=12);
        }
        Barrier(root,"Northern beach limit",new Vector3(15,0,10.66f+outset),0,13,1,false);
        Barrier(root,"Southern beach limit",new Vector3(18,0,-10.66f-outset),0,19,1,false);
    }
    float Height(Vector3 at){
        Vector3 p=at+center;
        float wet=1-SmoothStep(0,1,(Abs(p.x-Creek(p.z))-.61f)/.58f);
        return -.18f*wet*(1-SmoothStep(0,1,(Abs(p.z)-16.5f)/1.35f))-.73f*SmoothStep(0,1,(at.x-Shore(at.z)+.72f)/2);
    }
    void Floor(){
        var mesh=new PassMesh();
        const int half=127;
        for(int z=-half;z<=half;z++)for(int x=-half;x<=half;x++){
            Vector3 p=new Vector3(x,0,z)*.23f; p.y=Height(p);
            float shade=.72f+.26f*SmoothStep(0,1,(17-p.magnitude)*.4f);
            var q=p+center;
            shade*=.54f+.46f*SmoothStep(0,1,(p.magnitude-.46f)/1.74f);
            shade*=.67f+.33f*SmoothStep(0,1,(Distance(q,new Vector3(-7.25f,0,2.2f))-1.55f)/2.4f);
            int i=mesh.pos.Count;
            mesh.V(p,Tone(0xffffff,shade));
            if(z>-half && x>-half)mesh.Quad(i-2*half-2,i-1,i,i-2*half-1);
        }
        var t=Draw(mesh,"Crossroads",root,ground,false);
        var floor=Part<MeshCollider>(t);
        floor.sharedMesh=null;
        floor.sharedMesh=t.GetComponent<MeshFilter>().sharedMesh;
        Physics.SyncTransforms();
        // Keep the original shoreline assets intact. Re-seat each whole oval on the actual triangles.
        var filter=GameObject.Find("Wet shingle").GetComponent<MeshFilter>();
        var original=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/RaiseFarm/Data/Woodland/Wet shingle.asset");
        var v=original.vertices;
        const int stride=7*(4-1)*6; // Forms.Oval with 7 sides and 4 bands
        if(v.Length!=520*stride)throw new InvalidDataException("Unexpected brook mesh topology");
        for(int i=0;i<v.Length;i+=stride){
            var bounds=new Bounds(v[i],zero);
            for(int n=1;n<stride;n++)bounds.Encapsulate(v[i+n]);
            var at=filter.transform.TransformPoint(bounds.center);
            if(!floor.Raycast(new Ray(at+up*3,down),out var hit,6))throw new InvalidDataException("Missing creek bed");
            float dy=filter.transform.InverseTransformPoint(hit.point).y-bounds.center.y-bounds.extents.y*.12f;
            for(int n=0;n<stride;n++)v[i+n].y+=dy;
        }
        const string file="Assets/RaiseFarm/Models/Basin/Creek pebbles.asset";
        var stones=AssetDatabase.LoadAssetAtPath<Mesh>(file);
        if(!stones){
            stones=UnityEngine.Object.Instantiate(original);
            stones.name="Creek pebbles";AssetDatabase.CreateAsset(stones,file);
        }
        stones.vertices=v;stones.RecalculateBounds();EditorUtility.SetDirty(stones);
        filter.sharedMesh=stones;
        PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
    }
    // Bevels, tilted strata and broad flat fractured faces. Rock axes are local to each pass.
    void Rock(PassMesh g,Vector3 c,float yaw,float rx,float rz,float h,int pigment,float v=1){
        int n=8;
        var q=Quaternion.Euler(0,yaw,0);
        var shape=new Vector3[n];
        var lo=new Vector3[n];var hi=new Vector3[n];
        for(int k=0;k<n;k++){
            float a=(k+.5f)*2*PI/n;
            shape[k]=q*new Vector3(Sin(a)*rx*R(.91f,1.1f),0,Cos(a)*rz*R(.94f,1.08f));
        }
        float tilt=R(-.34f,.34f);
        Vector3 shift=q*right*R(-.14f,.14f)*rx;
        var steps=new[]{0f,.115f,.79f,1f};
        for(int layer=0;layer<4;layer++){
            float u=steps[layer];
            for(int k=0;k<n;k++){
                float f=layer==0?.84f:layer==3?.71f:1;
                hi[k]=c+shape[k]*f*R(.97f,1.03f)+shift*u+up*(u*h+tilt*shape[k].x*.37f+R(-.045f,.045f)*h);
            }
            for(int k=0;k<n;k++){
                int j=(k+1)%n;
                float lum=v*R(.89f,1.09f);
                if(layer>0)g.Face(lo[k],lo[j],hi[j],hi[k],Tone(pigment,lum*(layer==1?.45f:.87f)),Tone(pigment,lum*(layer==3?1.08f:1)));
                if(layer==3)g.Tri(hi[k],hi[j],c+up*h+shift,Tone(pigment,lum*1.07f));
            }
            (hi,lo)=(lo,hi);
        }
    }
    void Rim(Transform sector,int side){
        var rock=new PassMesh();
        int[] tones={0xb8a388,0x99816c,0x958773,0xc1ae93,0xa6937a};
        int Pick()=>tones[rng.Next(tones.Length)];
        for(int k=0;k<10;k++){
            float yaw=Lerp(23.5f,66.5f,k/9f);
            Vector3 normal=Polar(yaw*Deg2Rad);
            float r=R(12.25f,13.42f)+.43f*Sin(side*3+k*.87f);
            float height=R(3.4f,5.6f)+1.3f*Cos(k*.66f+side*4);
            Vector3 p=normal*r;
            bool coast=side==0?k>=5:side==1 && k<=4;
            var spur=sector.Find("Spur "+k);
            if(spur)spur.gameObject.SetActive(!coast);
            if(coast)continue;
            if(side==0 || side==1){
                float transition=side==0?4-k:k-5;
                height*=Min(1,.28f+.26f*transition);
            }
            Barrier(sector,"Spur "+k,normal*((r+.35f)*rimScale)-forward*outset,yaw,2.31f*rimScale,3.8f*rimScale,side>=2);
            int layers=rng.Next(3,6);
            float y=-.5f;
            for(int a=0;a<layers;a++){
                float rise=height/layers*R(.75f,1.31f);
                var basePoint=p+up*(y-.18f)+normal*a*.23f;
                Rock(rock,basePoint,yaw+R(-12,12),R(1.45f,2.13f),R(1.58f,2.2f),rise+.65f,Pick());
                y+=rise;
            }
            for(int a=0;k>=2 && k<=7 && a<3 && (side!=0 || k<3) && (side!=1 || k>6);a++){
                float h=R(3.4f,7.4f)+2.45f*Cos(k*.57f+side);
                Rock(rock,p+normal*(3+a*2)+up*(-.5f),yaw+R(-17,17),R(2.2f,3.5f),2.66f,h,Pick(),.93f);
            }
            for(int a=0;a<9;a++){
                float s=R(.18f,.81f);
                var point=p-normal*R(1.16f,2.51f)+Cross(up,normal)*R(-1.3f,1.3f);
                point.x=Max(2.84f,point.x);point.z=Max(2.84f,point.z);
                Rock(rock,point-up*(s*.25f),R(0,360),s,s*R(.52f,1.25f),s*R(.58f,1.52f),Pick());
            }
        }
        // Keep the full width of each bent approach clear of overhanging strata.
        for(int i=0;i<rock.pos.Count;i++){
            var p=rock.pos[i];
            p.x=Max(p.x,4.83f/rimScale);p.z=Max(p.z,4.83f/rimScale);
            rock.pos[i]=p;
        }
        var wall=Draw(rock,"Rim "+side,sector,stone);
        wall.localPosition=back*outset;
        wall.localScale=new Vector3(rimScale,1,rimScale);
        Part<MeshCollider>(wall).sharedMesh=wall.GetComponent<MeshFilter>().sharedMesh;
    }
    void Gate(Transform sector,int side){
        var ravine=new PassMesh();
        void Bluff(string label,float x,float z,float width,float depth,float h){
            Barrier(sector,label,new Vector3(x,0,z),0,width,depth,side!=1);
            for(int i=0;i<4;i++){
                float a=i*h*.25f;
                Rock(ravine,new Vector3(x,a-.54f,z),R(-3,3),width*.545f,depth*.535f,h*.25f+.85f,i%2==0?0x958572:0xb7a08a,R(.89f,1.08f));
            }
        }
        if(side==1){
            foreach(string old in new[]{"Left ridge","Beyond bend"}){
                var wall=sector.Find(old);if(wall)wall.gameObject.SetActive(false);
            }
            Barrier(sector,"Right ridge",new Vector3(4.12f,0,12.76f),0,3.8f,4.05f,false);
            // A staggered line of weathered rocks screens arrivals but leaves the open water clear.
            Rock(ravine,new Vector3(4.32f,-.49f,12.81f),21,2.14f,2.16f,2.23f,0xb6aa94);
            Rock(ravine,new Vector3(3.64f,-.32f,12.76f),-18,1.47f,1.83f,2.13f,0xa09888);
            Rock(ravine,new Vector3(4.61f,.74f,12.14f),-35,1.23f,1.18f,1.31f,0xa39b87);
            Rock(ravine,new Vector3(3.77f,-.28f,11.19f),-12,1.1f,.65f,1.42f,0xafa493);
            Rock(ravine,new Vector3(2.63f,-.23f,12.18f),31,.58f,.99f,.89f,0x938572);
            Rock(ravine,new Vector3(5.5f,-.32f,11.14f),18,.93f,.85f,1.27f,0x8d8376);
            for(int k=0;k<82;k++){
                float s=R(.07f,.51f);
                var x=R(2.39f,6.14f);
                Rock(ravine,new Vector3(x,-s*.38f,R(10.46f,11.2f)),R(0,180),s,s*.68f,s*R(.72f,1.32f),0x998a80);
            }
            for(int k=0;k<78;k++){
                float s=R(.21f,1.25f);
                float x=outset+R(9.8f,13.1f),z=R(9.28f,16.08f);
                Rock(ravine,new Vector3(-x,-s*.39f-.08f,z),R(0,180),s,s*1.19f,s*R(.68f,1.36f),0x958672);
            }
            Bluff("Pass end",6.21f,16.3f,2.1f,4.1f,1.31f);
            for(int k=0;k<23;k++){
                float s=R(.26f,.87f);
                Rock(ravine,new Vector3(R(5.36f,8.67f),-.22f,R(10.23f,15.2f)),k*21,s,s*1.29f,s*1.46f,0x958672);
            }
        }else{
        Bluff("Left ridge",-4.13f,14.4f,3.8f,7.2f,4.1f+side*.52f);
        Bluff("Right ridge",4.12f,12.76f,3.8f,4.05f,5.7f-side*.47f);
        Bluff("Beyond bend",1.25f,19.42f,10.4f,3.2f,3.15f+Sin(side*2));
        Bluff("Pass end",6.21f,16.3f,2.1f,4.1f,4.8f);
        // A distant landmark on each skyline: twin needles, a leaning slab, tabletop, or a broken ridge.
        for(int i=0;i<4;i++){
            float h=side==0?(i%2==0?10.5f:6.3f):side==1?6.5f+i*1.3f:side==2?7.7f:R(5,9);
            Rock(ravine,new Vector3(-6+i*3.7f,-1,23+i%2),i*7,side==2?4.6f:2.21f,3.7f,h,0xa29688);
        }
        }
        var face=Draw(ravine,"Pass "+side,sector,stone);
        Part<MeshCollider>(face).sharedMesh=face.GetComponent<MeshFilter>().sharedMesh;
        var marker=new PassMesh();
        using(var reader=new BinaryReader(File.OpenRead(Path.Combine(source,"Banner"+side+".bin")))){
            while(reader.BaseStream.Position<reader.BaseStream.Length){
                var v=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                var c=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),255);
                marker.index.Add(marker.pos.Count);
                marker.V(v,c,reader.ReadSingle(),reader.ReadSingle());
                marker.cloth.Add(new Vector2(reader.ReadSingle(),reader.ReadSingle()));
                marker.shading.Add(new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle()));
            }
        }
        var sign=Draw(marker,"Waymark "+side,sector,fabric);
        sign.localPosition=new Vector3(-2.02f,0,9.54f);
        sign.localRotation=Quaternion.Euler(0,-12,0);
        var twin=Node("Other bank",sector,new Vector3(2.02f,0,9.54f),12);
        twin.localScale=new Vector3(-1,1,1);
        Part<MeshFilter>(twin).sharedMesh=sign.GetComponent<MeshFilter>().sharedMesh;
        Part<MeshRenderer>(twin).sharedMaterial=fabric;
        foreach(var t in new[]{sign,twin}){
            var col=Part<CapsuleCollider>(t);col.center=up*2;col.height=4.3f;col.radius=.137f;
        }
        w.raidEntrances[side]=Node("Arrival",sector,new Vector3(3.84f,0,16.32f));
    }
    void Foothills(){
        var ridge=new PassMesh();
        const int n=248;
        for(int layer=0;layer<2;layer++){
            Vector3[,] grid=new Vector3[7,n];
            for(int i=0;i<n;i++){
                float theta=2*PI*i/n;
                float k=PerlinNoise(13+Cos(theta)*6,29+Sin(theta)*6+layer*8);
                float crest=(layer==0?6:14)+7.5f*k+3.6f*Sin(theta*6+layer)+R(-1.1f,1.1f);
                for(int j=0;j<7;j++){
                    float t=j/6f;
                    float range=outset+24+layer*15+21*t+R(-1.4f,1.4f);
                    grid[j,i]=Polar(theta+.04f*(1-t)*Sin(17*theta))*range+up*(crest*t+R(-.54f,.54f)-1.4f);
                }
            }
            for(int i=0;i<n;i++)for(int j=0;j<6;j++){
                if(Sin((i+.5f)*2*PI/n)>.52f)continue;
                int k=(i+1)%n;
                int hue=layer==0?0x667573:0x70859a;
                ridge.Face(grid[j,k],grid[j,i],grid[j+1,i],grid[j+1,k],Tone(hue,R(.66f,.95f)),Tone(hue,R(.85f,1.1f)));
            }
        }
        Draw(ridge,"High country",root,peaks,false);
    }
    void Meadow(){
        var g=new PassMesh();var pebbles=new PassMesh();
        for(int i=0;i<6350;i++){
            float a=R(0,PI*2);
            Vector3 at=Polar(a)*Sqrt(R(3,236));
            Vector3 wpos=at+center;
            float lane=Min(Abs(at.x),Abs(at.z));
            if(at.x>8.88f+outset || lane<1.24f || Abs(wpos.x)<2.55f && Abs(wpos.z-.55f)<3.1f || Height(at)<-.055f)continue;
            float patch=PerlinNoise(at.x*.42f+21,at.z*.42f+14);
            if(patch<.37f && R()<.78f)continue;
            if(i%9==0){
                float s=R(.036f,.18f);
                Rock(pebbles,at+up*(Height(at)-s*.28f),R(0,360),s,s*.68f,s*.81f,0xa79879);
            }
            int hue=patch>.56f?0xc5ad58:0x9f9e4e;
            for(int b=0;b<9;b++){
                Vector3 facing=Polar(R(0,PI*2));
                Vector3 p=at+facing*R(0,.24f);
                p.y=Height(p)-.016f;
                float h=R(.14f,.48f)*patch*1.68f;
                var width=Cross(up,facing)*R(.012f,.035f);
                Vector3 tip=p+up*h+facing*h*R(.23f,.91f);
                g.Face(p-width,p+width,tip+width*.085f,tip-width*.085f,Tone(0x4f5624),Tone(hue,R(.81f,1.31f)),h*.89f);
                if(b==0 && patch>.47f){
                    var ear=tip+up*.065f+facing*.026f;
                    g.Face(tip-width*.54f,tip+width*.54f,ear+width*.18f,ear-width*.18f,Tone(0xd4a044),Tone(0xffe0a1),h*.9f);
                }
            }
        }
        Draw(g,"Oat grass",root,grass,false);
        Draw(pebbles,"Gravel",root,stone,false);
    }
    PassMesh TreePart(string part){
        using var r=new BinaryReader(File.OpenRead(Path.Combine(source,part+".bin")));
        var g=new PassMesh();
        int vertices=r.ReadInt32(),triangles=r.ReadInt32();
        for(int n=0;n<vertices;n++){
            var v=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            g.V(v,new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255),r.ReadSingle());
            g.shading.Add(new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
            if(part.StartsWith("Sprays") && vertices*2==triangles*3)
                g.cloth.Add((n%6) switch {0=>new Vector2(0,0),1=>new Vector2(1,.285f),2=>new Vector2(-1,.285f),
                    3=>new Vector2(1,.688f),4=>new Vector2(-1,.688f),_=>new Vector2(0,1)});
        }
        for(int n=0;n<triangles*3;n++)g.index.Add(r.ReadInt32());
        return g;
    }
    // Keep a tree's stationary roots together with its other bark mesh
    // in the asset file. Never change the elm prefab used by older scenes.
    public void GroundTrees(Journey j){
        for(int i=0;i<6;i++){
            var tree=j.grove[i];
            var root=tree.transform.Find("Root flare").GetComponent<MeshFilter>();
            var stem=tree.bole.Find("Windfall "+i).GetComponent<MeshFilter>().sharedMesh;
            string file=AssetDatabase.GetAssetPath(stem);
            if(file!="Assets/RaiseFarm/Models/Basin/Windfall "+i+".asset")
                throw new InvalidOperationException("Unexpected coastal tree "+i);
            var collar=TreePart("Flare"+i);
            if(collar.index.Count>3*608 || collar.pos.Count<100 ||
                Abs(collar.pos.Max(v=>v.y)-.434f)>.0001f || collar.pos.Min(v=>v.y)>-.04f)
                throw new InvalidDataException("Check root dimensions "+i);
            string label="Coastal roots "+i;
            var m=AssetDatabase.LoadAllAssetsAtPath(file).OfType<Mesh>().SingleOrDefault(p=>p.name==label);
            if(!m){
                m=new Mesh{name=label};
                AssetDatabase.AddObjectToAsset(m,stem);
            }
            collar.Write(m);EditorUtility.SetDirty(m);
            if(root.sharedMesh==m)continue;
            Undo.RecordObject(root,"Fit coastal roots");
            root.sharedMesh=m;
            if(PrefabUtility.IsPartOfPrefabInstance(root))PrefabUtility.RecordPrefabInstancePropertyModifications(root);
            EditorUtility.SetDirty(root);
        }
    }
    void Orchard(Journey j){
        // Keep the authored walking capsule separate from the precise
        // bark sight tests. Decorative leaves have no collision response.
        for(int i=0;i<6;i++){
            var tree=j.grove[i];
            foreach(var m in tree.bole.GetComponentsInChildren<MeshRenderer>(true))
                if(m.name=="Main stem" || m.name=="Elm limbs" || m.name=="Sun canopy" || m.name.StartsWith("Splinters "))m.enabled=false;
            var col=tree.standing as CapsuleCollider;
            if(col){col.height=2.32f;col.center=up*col.height*.5f;}
            var bark=tree.bole.Find("Main stem").GetComponent<MeshRenderer>().sharedMaterial;
            Draw(TreePart("Bole"+i),"Windfall "+i,tree.bole,bark);
            tree.crown.gameObject.SetActive(true);
            tree.crown.localPosition=up*1.2f;
            tree.crown.localRotation=Quaternion.identity;
            tree.crown.localScale=one*.7f;
            var leaves=Draw(TreePart("Sprays"+i),"Olive sprays "+i,tree.crown,foliage);
            leaves.localPosition=down*1.2f/.7f;leaves.localScale=one/.7f;
            foreach(var t in new[]{tree.crown,tree.bole})PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }
        GroundTrees(j);
        foreach(var tree in j.grove.Take(6)){
            foreach(var r in tree.GetComponentsInChildren<MeshRenderer>()){
                if(!r.enabled || r.sharedMaterial.name!="Elm")continue;
                r.gameObject.layer=LayerMask.NameToLayer("Ignore Raycast");
                var query=Part<MeshCollider>(r.transform);
                query.sharedMesh=r.GetComponent<MeshFilter>().sharedMesh;
                query.excludeLayers=-1;
                query.layerOverridePriority=1;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r.gameObject);
            }
        }
        j.grove[6].gameObject.SetActive(false);
    }
    public string Run(){
        var scene=SceneManager.GetActiveScene();
        if(scene.name!="FiveSeasons"||Application.isPlaying || scene.isDirty)throw new InvalidOperationException("Open a saved FiveSeasons scene in Edit mode.");
        w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();center=w.depot.position;
        var j=w.GetComponent<Journey>();
        Prepare();
        string[] scenery={"Forest edge","Thicket boundary","Beyond the elms","Alluvial soil","Light through leaves","Falling light","Elm litter","Bracken","Wood sedge","Fallen leaves","Scree","Bank fescue"};
        foreach(var t in scene.GetRootGameObjects())if(scenery.Contains(t.name))t.SetActive(false);
        w.sunlight=Array.Empty<GameObject>();
        w.GetComponent<Sedge>().enabled=false;
        GameObject.Find("Reed shelter").transform.position=new Vector3(-7.25f,0,2.2f);
        root=Node("Four passes",null,center);
        var wind=Part<AudioSource>(Node("Pass wind",w.transform,zero));
        wind.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/RaiseFarm/Audio/PassWind.wav");
        wind.loop=true;wind.playOnAwake=true;wind.spatialBlend=0;wind.volume=.65f;wind.priority=190;
        var waves=Part<AudioSource>(Node("Shore break",root,new Vector3(13.7f+outset,.3f,.4f)));
        waves.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/RaiseFarm/Audio/Shorebreak.wav");
        waves.loop=true;waves.playOnAwake=true;waves.spatialBlend=1;waves.spread=116;
        waves.dopplerLevel=0;waves.rolloffMode=AudioRolloffMode.Linear;waves.minDistance=3;waves.maxDistance=15;
        waves.priority=191;
        w.shoreBreak=waves;
        Floor();Sea();Foothills();Orchard(j);Meadow();
        w.raidEntrances=new Transform[4];
        for(int side=0;side<4;side++){
            var sector=Node(new[]{"North - Vermilion","East - Jade","South - Ochre","West - Indigo"}[side],root,Polar(side*PI/2)*outset,side*90);
            Rim(sector,side);Gate(sector,side);
        }
        w.data.forecasts[0]="해안의 습격";
        EditorUtility.SetDirty(w.data);
        EditorUtility.SetDirty(w);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scene could not be saved");
        return root.childCount+" groups, "+root.GetComponentsInChildren<MeshFilter>().Sum(x=>x.sharedMesh.triangles.Length/3)+" triangles, "+WoodlandProps.Check();
    }
}
return new Basin{source=System.IO.Path.GetFullPath("Temp/BasinWaymarks")}.Run();