using System.Linq;
using UnityEngine;
using UnityEditor;
using RaiseFarm.Forest;

// The first ring of each stalk in build.py is the bottom of a six-sided
// tube, followed by all the leaves, pods or grains that belong to it.
// Bake its root and lean once, before the player build can reorder vertices.
if(Application.isPlaying)throw new System.Exception("Use in edit mode");
var plan=AssetDatabase.LoadAssetAtPath<WatchPlan>("Assets/RaiseFarm/Data/FiveSeasons.asset");
var sources=AssetDatabase.LoadAllAssetsAtPath("Assets/RaiseFarm/Data/HearthWatch.asset").OfType<Mesh>().ToArray();
string result="";
for(int n=0;n<2;n++){
    var source=sources.Single(m=>m.name=="Harvest "+n);
    var v=source.vertices;
    var rings=Enumerable.Range(0,v.Length-24).Where(i=>Mathf.Abs(v[i].y)<.0038f &&
        v[i+1].y>.36f && v[i+2].y>.36f && Mathf.Abs(v[i+3].y)<.0038f).ToList();
    var starts=rings.Where((x,i)=>i==0 || x>rings[i-1]+32).ToList();
    if(starts.Count!=(n==0?19:5) || starts[0]!=0)throw new System.Exception("Recheck the stalk rings");
    var stem=new Vector4[v.Length];
    for(int id=0;id<starts.Count;id++){
        int first=starts[id],end=id+1<starts.Count?starts[id+1]:v.Length;
        Vector3 bottom=default,top=default;
        for(int k=0;k<6;k++){
            bottom+=v[first+k*4]/6;
            top+=v[first+k*4+1]/6;
        }
        var slope=(top-bottom)/(top.y-bottom.y);
        for(int i=first;i<end;i++)stem[i]=new Vector4(bottom.x,bottom.z,slope.x,slope.z);
    }
    string path="Assets/RaiseFarm/Data/"+(n==0?"MilletStems":"BeanStems")+".asset";
    var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
    if(!mesh){
        mesh=Object.Instantiate(source);mesh.name=source.name;
        mesh.SetUVs(2,stem);AssetDatabase.CreateAsset(mesh,path);
    }else{
        if(mesh.vertexCount!=v.Length)throw new System.Exception("Changed source geometry");
        mesh.SetUVs(2,stem);EditorUtility.SetDirty(mesh);
    }
    plan.crops[n].plant=mesh;
    AssetDatabase.SaveAssetIfDirty(mesh);
    result+=mesh.name+" "+starts.Count+" stems / "+mesh.uv3.Length+" verts. ";
}
EditorUtility.SetDirty(plan);AssetDatabase.SaveAssetIfDirty(plan);
return result;