using System.IO;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    // Editor-only baking. Red and green hold surface slopes, blue holds cavity light.
    public static partial class ForestWorkshop
    {
        const int Size=1024;
        static float Hash(int i,int j)
        {
            unchecked
            {
                uint n=(uint)i*1597334677u+(uint)j*3812015801u;
                n=(n^(n>>16))*0x7feb352du;
                n=(n^(n>>15))*0x846ca68bu;
                return (n^(n>>16))/4294967296f;
            }
        }
        static float Field(float u,float v,int cols,int rows)
        {
            u*=cols;v*=rows;
            int x=FloorToInt(u),y=FloorToInt(v);
            u-=x;v-=y;
            int i=(x%cols+cols)%cols,j=(y%rows+rows)%rows;
            int right=(i+1)%cols,up=(j+1)%rows;
            u*=u*(3-2*u);v*=v*(3-2*v);
            return Lerp(Lerp(Hash(i,j),Hash(right,j),u),Lerp(Hash(i,up),Hash(right,up),u),v)-.5f;
        }
        static float Breaks(float u,float v,int cols,int rows)
        {
            u*=cols;v*=rows;
            int x=FloorToInt(u),y=FloorToInt(v);
            float first=10,second=11;
            for(int a=x-1;a<=x+1;a++)
            for(int b=y-1;b<=y+1;b++)
            {
                int i=(a+cols)%cols,j=(b+rows)%rows;
                float dx=a+.08f+Hash(i+2,j)*.84f-u,dy=b+.08f+Hash(i,j+5)*.84f-v;
                float d=dx*dx+dy*dy;
                if(d<first){second=first;first=d;}
                else if(d<second)second=d;
            }
            return Sqrt(second)-Sqrt(first);
        }
        static float Relief(float u,float v,bool trunk)
        {
            float grain=Field(u,v,490,496);
            float fleck=Field(u,v,243,253)*.55f+Field(u,v,121,137);
            if(trunk)
            {
                float x=u+.021f*Field(u,v,12,6)+.009f*Field(u,v,37,24)+.004f*fleck;
                float y=v+.034f*Field(u,v,23,13)+.014f*fleck;
                float furrow=Breaks(x,y,27,6);
                float split=Breaks(x,y,65,14);
                float deep=SmoothStep(0,1,furrow*6);
                float small=SmoothStep(0,1,split*7);
                return .18f+.41f*deep+.18f*small+.24f*Field(x,y,124,17)
                    +.15f*Field(x,y,249,52)+.16f*Field(x,y,62,12)+.11f*fleck+.13f*grain;
            }
            float dirt=Field(u,v,62,68)*.28f+.26f*fleck+.22f*grain;
            float pebbles=Breaks(u+.004f*fleck,v+.003f*grain,109,104);
            return .44f+dirt+.21f*SmoothStep(0,1,pebbles*3)+.16f*Field(u,v,26,25);
        }
        static Texture2D DetailMap(bool trunk)
        {
            float[] h=new float[Size*Size];
            var pixels=new Color32[h.Length];
            System.Threading.Tasks.Parallel.For(0,Size,y=>{
                for(int x=0;x<Size;x++)h[x+y*Size]=Relief(x/(float)Size,y/(float)Size,trunk);
            });
            int Wrap(int a,int b)=>(a&(Size-1))+(b&(Size-1))*Size;
            for(int i=0;i<h.Length;i++)
            {
                int x=i%Size,y=i/Size;
                float dx=h[Wrap(x-1,y)]-h[Wrap(x+1,y)];
                float dy=h[Wrap(x,y-1)]-h[Wrap(x,y+1)];
                pixels[i]=new Color(.5f+dx*.91f,.5f+dy*.91f,h[i],1);
            }
            return StoreMap(trunk?"Elm relief":"Soil relief",pixels,Size,true);
        }
        static Texture2D StoreMap(string name,Color32[] pixels,int width,bool tile)
        {
            var t=new Texture2D(width,width,TextureFormat.RGB24,false,true);
            t.SetPixels32(pixels);t.Apply();
            string path=Kit+name+".png";
            File.WriteAllBytes(path,t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture=false;importer.mipmapEnabled=true;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;
            importer.wrapMode=tile?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
            importer.filterMode=FilterMode.Trilinear;
            importer.maxTextureSize=width;importer.anisoLevel=4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Texture2D UnderTrees(Journey j)
        {
            const int width=512;
            var pixels=new Color32[width*width];
            System.Array.Fill(pixels,new Color32(255,255,255,255));
            void Print(Vector3 p,float rad)
            {
                int px=RoundToInt(p.x*16)+256,py=RoundToInt(p.z*16)+256,r=CeilToInt(rad*16);
                for(int y=Max(0,py-r);y<=Min(511,py+r);y++)
                for(int x=Max(0,px-r);x<=Min(511,px+r);x++)
                {
                    int k=y*width+x;
                    float d=Sqrt((x-px)*(x-px)+(y-py)*(y-py))/(16*rad);
                    byte a=(byte)(255*SmoothStep(.08f,1,InverseLerp(.26f,1,d)));
                    if(a<pixels[k].r)pixels[k]=new Color32(a,a,a,255);
                }
            }
            foreach(var root in j.gameObject.scene.GetRootGameObjects())
            foreach(var t in root.GetComponentsInChildren<ForestTree>(true))
                Print(t.transform.position,Max(.96f,t.diameter*1.27f));
            Print(j.fire.position,1.03f);Print(j.basket.position,.79f);
            return StoreMap("Root shade",pixels,width,false);
        }

        public static string BakeSurfaces()
        {
            var j=Current();
            var dirt=DetailMap(false);
            var elm=DetailMap(true);
            var shade=UnderTrees(j);
            foreach(var mat in new[]{Mat("Humus"),bark,rock})
            {
                mat.SetTexture("_Relief",mat==bark?elm:dirt);
                mat.SetTexture("_Footprint",shade);
                EditorUtility.SetDirty(mat);
            }
            AssetDatabase.SaveAssets();
            return $"Maps ready {dirt.width} {elm.width} {shade.width}";
        }
    }
}