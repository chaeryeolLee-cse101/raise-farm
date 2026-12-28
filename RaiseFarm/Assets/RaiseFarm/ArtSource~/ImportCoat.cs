// Blender 4.5: build.py -- --annex coastwear Builds/RoundWork/ClothB
// Run in Unity edit mode with the surviving game's WatchPlan. Keep all asset identifiers stable.
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using RaiseFarm.Forest;

if(Application.isPlaying)throw new System.Exception("Edit mode required");
string file="Assets/RaiseFarm/Data/FiveSeasons.asset";
var plan=AssetDatabase.LoadAssetAtPath<WatchPlan>(file);
if(!plan || !plan.Five || !plan.rounds.active)throw new System.Exception("Coast plan missing");
var meshes=AssetDatabase.LoadAllAssetsAtPath(file).OfType<Mesh>().ToDictionary(m=>m.name);
var expected=new HashSet<string>{"WatchCuff","KnifeCuff","BayHood","ReedHood","CoalHood","BayVest","ReedVest","CoalVest"};
var touched=new HashSet<string>();
using(var stream=new BinaryReader(File.OpenRead("Builds/RoundWork/ClothB/Annex.meshpack"))){
 int size=stream.ReadInt32();
 if(size!=expected.Count)throw new System.Exception("Incomplete tailoring");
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
    if(!expected.Contains(key) || touched.Contains(key) || count<100 || nc>15000 || tris.Any(x=>x<0||x>=count))throw new System.Exception("Check "+key);
    if(!meshes.TryGetValue(key,out var m)){
        m=new Mesh{name=key};AssetDatabase.AddObjectToAsset(m,plan);meshes.Add(key,m);
    }
    m.Clear();m.indexFormat=count>65534?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16;
    m.vertices=verts;m.normals=norm;m.uv=uv;m.uv2=uv2;m.colors32=colors;m.triangles=tris;m.RecalculateBounds();
    EditorUtility.SetDirty(m);touched.Add(key);
 }
}
var kit=plan.rounds;
kit.watchSleeve=meshes["WatchCuff"];kit.knifeSleeve=meshes["KnifeCuff"];
kit.bayHood=meshes["BayHood"];kit.reedHood=meshes["ReedHood"];kit.coalHood=meshes["CoalHood"];
kit.bayVest=meshes["BayVest"];kit.reedVest=meshes["ReedVest"];kit.coalVest=meshes["CoalVest"];
EditorUtility.SetDirty(plan);AssetDatabase.SaveAssetIfDirty(plan);
AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
var saved=AssetDatabase.LoadAllAssetsAtPath(file).OfType<Mesh>().Where(p=>expected.Contains(p.name)).ToList();
return new {changed=touched.Count,saved=saved.Count,shapes=saved.Select(m=>new{m.name,m.vertexCount,uv=m.uv2.Length,depth=m.bounds.size.z}).ToArray()};
