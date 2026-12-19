using UnityEngine;
using UnityEditor;

namespace RaiseFarm.Forest
{
    public static partial class ForestWorkshop
    {
        public static string FitFieldMaps()
        {
            Current();
            Texture2D Map(string family,bool normal)
            {
                var path="Assets/ThirdParty/PolyHaven/"+family+(normal?"_nor_gl":"_Diffuse")+".jpg";
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                if(!importer)throw new System.IO.FileNotFoundException(path);
                importer.textureType=TextureImporterType.Default;
                importer.sRGBTexture=!normal;
                importer.textureCompression=TextureImporterCompression.CompressedHQ;
                importer.maxTextureSize=1024;
                importer.wrapMode=TextureWrapMode.Repeat;
                importer.mipmapEnabled=true;
                importer.filterMode=FilterMode.Trilinear;
                importer.anisoLevel=4;
                importer.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            void Bind(Material m,string family)
            {
                m.SetTexture("_Albedo",Map(family,false));
                m.SetTexture("_Tangent",Map(family,true));
                EditorUtility.SetDirty(m);
            }
            Bind(bark,"bark_brown_01");
            Bind(Mat("Humus"),"forest_floor");
            Bind(rock,"mossy_rock");
            AssetDatabase.SaveAssets();
            return "1K GL pairs bound to "+bark.name+", "+rock.name+" and Humus";
        }
    }
}