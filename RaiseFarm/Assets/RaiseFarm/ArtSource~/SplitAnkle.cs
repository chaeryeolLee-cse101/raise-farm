// Run as an Editor script from the project root. Split existing connected
// shells without changing any vertex, UV, normal, material, or triangle.
using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
using RaiseFarm.Forest;
const string file="Assets/RaiseFarm/Data/FiveSeasons.asset";
var p=AssetDatabase.LoadAssetAtPath<WatchPlan>(file);
var output=new List<string>();
var split=new Mesh[6];
for(int index=0;index<3;index++){
    var r=p.invaders[index].GetComponent<Raider>();
    var original=r.forelegs[0].GetComponent<MeshFilter>().sharedMesh;
    var v=original.vertices;var t=original.triangles;
    int[] link=Enumerable.Range(0,v.Length).ToArray();
    int Root(int i){while(i!=link[i])i=link[i];return i;}
    var first=new Dictionary<Vector3,int>();
    for(int i=0;i<v.Length;i++){
        if(first.TryGetValue(v[i],out int j))link[i]=j;
        else first.Add(v[i],i);
    }
    for(int i=0;i<t.Length;i+=3){
        int a=Root(t[i]);link[Root(t[i+1])]=a;link[Root(t[i+2])]=a;
    }
    float cut=r.Beast?-.25f:-.36f;
    var foot=new HashSet<int>(Enumerable.Range(0,v.Length).Where(i=>v[i].y<cut).Select(Root));
    int total=0;
    foreach(bool shoe in new[]{false,true}){
        string title=r.kind+(shoe?" Sole":" Calf");
        var indices=t.Where(i=>foot.Contains(Root(i))==shoe).ToArray();
        var source=indices.Distinct().OrderBy(i=>i).ToArray();
        int[] map=new int[v.Length];for(int j=0;j<source.Length;j++)map[source[j]]=j;
        if(indices.Length%3!=0 || source.Length<50)throw new System.InvalidOperationException(title);
        T[] Gather<T>(T[] src)=>src.Length==0?src:source.Select(i=>src[i]).ToArray();
        var mesh=AssetDatabase.LoadAllAssetsAtPath(file).OfType<Mesh>().FirstOrDefault(m=>m.name==title);
        if(!mesh){mesh=new Mesh{name=title};AssetDatabase.AddObjectToAsset(mesh,p);}
        mesh.Clear();mesh.vertices=Gather(v);mesh.normals=Gather(original.normals);
        mesh.colors32=Gather(original.colors32);mesh.uv=Gather(original.uv);mesh.uv2=Gather(original.uv2);
        if(original.tangents.Length>0)mesh.tangents=Gather(original.tangents);
        mesh.triangles=indices.Select(i=>map[i]).ToArray();mesh.RecalculateBounds();
        if(shoe && Mathf.Abs(mesh.bounds.min.y-original.bounds.min.y)>.00001f)throw new System.Exception("sole reference");
        output.Add($"{mesh.name} {source.Length} vertices {indices.Length/3} tris {mesh.bounds.min.y:F5}..{mesh.bounds.max.y:F5}");
        total+=indices.Length;split[2*index+(shoe?1:0)]=mesh;
        EditorUtility.SetDirty(mesh);
    }
    if(total!=t.Length)throw new System.Exception("triangle count");
}
p.rounds.ankles=split;EditorUtility.SetDirty(p);AssetDatabase.SaveAssets();
return output;
