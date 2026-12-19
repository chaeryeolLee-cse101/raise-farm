using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RaiseFarm.Forest
{
    // Only standardised, untextured prop meshes explicitly placed in the local art folder opt in.
    // The FBX's first UV layer is the grain direction. The second is reserved for the surface ID.
    public sealed class WoodlandProps : AssetPostprocessor
    {
        public const string Folder="Assets/RaiseFarm/Models/Woodland/";
        public const string Finish="Assets/RaiseFarm/Materials/Craft/Riven.mat";
        static readonly string[] Families={"Wood","Reed","Iron","Cloth","Leaf","Fur","Glow","Stone"};
        static readonly Color32[] Palette={
            new(152,106,66,255),new(184,147,91,255),new(114,116,112,255),new(146,109,79,255),
            new(101,138,60,255),new(133,121,100,255),new(255,180,79,255),new(117,110,96,255)
        };

        bool Ours=>assetPath.StartsWith(Folder,StringComparison.Ordinal) &&
            Path.GetExtension(assetPath).Equals(".fbx",StringComparison.OrdinalIgnoreCase);
        static int Family(string title)
        {
            for(int i=0;i<Families.Length;i++)
                if(title.StartsWith("RF_"+Families[i]+"_",StringComparison.OrdinalIgnoreCase))return i;
            return -1;
        }
        void OnPreprocessModel()
        {
            if(!Ours)return;
            var importer=(ModelImporter)assetImporter;
            importer.generateSecondaryUV=false;
            importer.importCameras=false;
            importer.importLights=false;
            importer.importAnimation=false;
            importer.isReadable=false;
            importer.materialImportMode=ModelImporterMaterialImportMode.None;
        }
        void OnPostprocessModel(GameObject root)
        {
            if(!Ours)return;
            context.DependsOnSourceAsset(Finish);
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Finish);
            if(!mat){context.LogImportError("숲 공용 재질을 찾지 못했습니다. "+Finish);return;}
            var mapped=new Dictionary<Mesh,int>();
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var m=f.sharedMesh;
                var renderer=f.GetComponent<MeshRenderer>();
                if(!m || !renderer)continue;
                int id=Family(f.name);
                if(id<0)id=Family(Path.GetFileNameWithoutExtension(assetPath));
                if(id<0){
                    context.LogImportWarning(f.name+" 물성 이름이 필요합니다. 예시 RF_Wood_Plank");
                    continue;
                }
                if(mapped.TryGetValue(m,out var prior) && prior!=id){
                    context.LogImportWarning(f.name+" 메쉬를 공유하는 물체는 같은 재질 종류를 사용해 주세요.");
                    continue;
                }
                if(!mapped.ContainsKey(m)){
                    if(m.uv.Length!=m.vertexCount || m.uv.Distinct().Take(3).Count()<3){
                        context.LogImportWarning(f.name+" 첫 UV가 없습니다. Blender에서 결 방향을 맞춰 다시 내보내세요.");
                        continue;
                    }
                    if(m.colors32.Length!=m.vertexCount){
                        m.colors32=Enumerable.Repeat(Palette[id],m.vertexCount).ToArray();
                        context.LogImportWarning(f.name+" 꼭짓점 색이 없어 숲 기본색을 적용했습니다.");
                    }
                    m.uv2=Enumerable.Repeat(new Vector2(id,1),m.vertexCount).ToArray();
                    mapped.Add(m,id);
                }
                renderer.sharedMaterials=Enumerable.Repeat(mat,m.subMeshCount).ToArray();
            }
        }

        [MenuItem("Raise Farm/숲 소품 검사")]
        static void InspectActive()=>Debug.Log(Check());
        public static string Check()
        {
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Finish);
            if(!mat||ShaderUtil.ShaderHasError(mat.shader)||!mat.GetTexture("_Albedo")||!mat.GetTexture("_Tangent"))
                throw new InvalidOperationException("공용 재질이나 결 텍스처를 확인하세요.");
            int count=0;
            var issues=new List<string>();
            void Inspect(GameObject root,bool imported)
            {
                foreach(var f in root.GetComponentsInChildren<MeshFilter>(true)){
                    var m=f.sharedMesh;
                    var view=f.GetComponent<MeshRenderer>();
                    if(!imported && (!m || AssetDatabase.GetAssetPath(m)!="Assets/RaiseFarm/Data/HearthWatch.asset" ||
                       m.name=="Bound palisade" || m.name=="Stakes"))continue;
                    count++;
                    if(!m || !view || view.sharedMaterials.Any(v=>v!=mat)
                       || !m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)
                       || !m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)
                       || !m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1))
                        issues.Add(root.name+"/"+f.name);
                }
            }
            foreach(var id in AssetDatabase.FindAssets("t:Model",new[]{Folder.TrimEnd('/')})){
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id));
                if(model)Inspect(model,true);
            }
            var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
            if(w){
                foreach(var go in w.gameObject.scene.GetRootGameObjects())Inspect(go,false);
                foreach(var prefab in w.data.invaders)Inspect(prefab,false);
                foreach(var m in w.data.crops.Select(c=>c.plant).Concat(w.data.ages.SelectMany(a=>new[]{a.weaponMesh,a.toolMesh,a.homeUpgrade})))
                    if(!m || m.vertexCount==0 || m.uv.Length!=m.vertexCount || m.uv2.Length!=m.vertexCount || m.colors32.Length!=m.vertexCount)
                        issues.Add(m?m.name:"누락된 메쉬");
            }
            return "렌더러 "+count+"개 검사, 확인 필요 "+issues.Count+"개  "+string.Join(", ",issues);
        }
    }
}
