using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using RaiseFarm.Forest;
var scene=EditorSceneManager.GetActiveScene();
if(scene.name!="HearthWatch" || scene.isDirty || Application.isPlaying)return "Need clean HearthWatch in edit mode";
var w=Object.FindFirstObjectByType<FarmWatch>();
const string dir="Assets/RaiseFarm/Materials/Craft/";
var asset=AssetDatabase.GetAssetPath(w.data);
var meshes=AssetDatabase.LoadAllAssetsAtPath(asset).OfType<Mesh>().ToDictionary(m=>m.name);
var touched=new HashSet<string>();
var mat=AssetDatabase.LoadAssetAtPath<Material>(dir+"Riven.mat");
if(!mat){
    mat=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/RaiseFarm/Data/Woodland/Hemp and leather.mat"));
    mat.name="Riven";AssetDatabase.CreateAsset(mat,dir+"Riven.mat");
}
mat.SetFloat("_Kind",15);mat.SetFloat("_Wind",0);mat.enableInstancing=true;
foreach(var tex in new[]{"RivenGrain","RivenNormal"}){
 var file=dir+tex+".png";
 var imp=(TextureImporter)AssetImporter.GetAtPath(file);
 if(imp.sRGBTexture||imp.maxTextureSize!=1024){
   imp.sRGBTexture=false;imp.alphaSource=TextureImporterAlphaSource.None;imp.maxTextureSize=1024;
   imp.mipmapEnabled=true;imp.wrapMode=TextureWrapMode.Repeat;imp.anisoLevel=4;
   imp.textureCompression=TextureImporterCompression.CompressedHQ;
   imp.SaveAndReimport();
 }
 mat.SetTexture(tex=="RivenGrain"?"_Albedo":"_Tangent",AssetDatabase.LoadAssetAtPath<Texture2D>(file));
}
EditorUtility.SetDirty(mat);
using(var stream=new BinaryReader(File.OpenRead(Path.Combine(Application.dataPath,"../Temp/HearthArt/Hearth.meshpack")))){
 int size=stream.ReadInt32();
 for(int group=0;group<size;group++){
    string key=Encoding.ASCII.GetString(stream.ReadBytes(40)).TrimEnd((char)0);
    int count=stream.ReadInt32(),nc=stream.ReadInt32();
    var verts=new Vector3[count];var norm=new Vector3[count];var uv=new Vector2[count];var uv2=new Vector2[count];var colors=new Color32[count];
    for(int i=0;i<count;i++){
        verts[i]=new Vector3(stream.ReadSingle(),stream.ReadSingle(),stream.ReadSingle());
        norm[i]=new Vector3(stream.ReadSingle(),stream.ReadSingle(),stream.ReadSingle());
        uv[i]=new Vector2(stream.ReadSingle(),stream.ReadSingle());uv2[i]=new Vector2(stream.ReadSingle(),stream.ReadSingle());
        colors[i]=new Color32(stream.ReadByte(),stream.ReadByte(),stream.ReadByte(),stream.ReadByte());
    }
    int[] tris=new int[nc];
    for(int i=0;i<nc;i+=3){tris[i]=stream.ReadInt32();tris[i+2]=stream.ReadInt32();tris[i+1]=stream.ReadInt32();}
    Mesh m;
    if(!meshes.TryGetValue(key,out m)){
       if(key!="Harvest 0" && !key.StartsWith("Found "))throw new System.Exception("Unexpected ID "+key);
       m=new Mesh{name=key};AssetDatabase.AddObjectToAsset(m,w.data);meshes.Add(key,m);
    }
    m.Clear();m.indexFormat=count>65534?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16;
    m.vertices=verts;m.normals=norm;m.uv=uv;m.uv2=uv2;m.colors32=colors;m.triangles=tris;m.RecalculateBounds();
    EditorUtility.SetDirty(m);touched.Add(key);
 }
}
if(touched.Contains("Harvest 0")){
    w.data.crops[0].plant=meshes["Harvest 0"];
    foreach(var plant in w.plants)plant.sharedMesh=w.data.crops[0].plant;
    EditorUtility.SetDirty(w.data);
}
foreach(var item in w.GetComponent<Journey>().sites){
    var view=item.prop.GetComponentInChildren<MeshFilter>(true);
    if(view && meshes.TryGetValue("Found "+view.name,out var crafted))view.sharedMesh=crafted;
}
int painted=0;
bool Apply(GameObject go){
    bool changed=false;
    foreach(var item in go.GetComponentsInChildren<MeshFilter>(true)){
        if(!item.sharedMesh|| !touched.Contains(item.sharedMesh.name) || AssetDatabase.GetAssetPath(item.sharedMesh)!=asset)continue;
        var draw=item.GetComponent<MeshRenderer>();if(!draw)continue;
        if(draw.sharedMaterial!=mat){draw.sharedMaterial=mat;EditorUtility.SetDirty(draw);changed=true;}
        painted++;
    }
    return changed;
}
foreach(var p in w.data.invaders){
    if(!touched.Contains(p.name+" body"))continue;
    var path=AssetDatabase.GetAssetPath(p);
    var root=PrefabUtility.LoadPrefabContents(path);
    try{if(Apply(root))PrefabUtility.SaveAsPrefabAsset(root,path);}
    finally{PrefabUtility.UnloadPrefabContents(root);}
}
foreach(var root in scene.GetRootGameObjects())Apply(root);
EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();
if(!EditorSceneManager.SaveScene(scene))return "Save failed";
return new{modified=touched.Count,painted,untouched=meshes.Keys.Where(k=>!touched.Contains(k)).ToArray(),bad=ShaderUtil.ShaderHasError(mat.shader)};
