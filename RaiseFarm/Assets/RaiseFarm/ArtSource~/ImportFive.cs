using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
int age=int.Parse(File.ReadAllText("Temp/InventionStage.txt").Trim());
var dir="Assets/RaiseFarm/Resources/Five/";
if(!AssetDatabase.IsValidFolder("Assets/RaiseFarm/Resources"))AssetDatabase.CreateFolder("Assets/RaiseFarm","Resources");
if(!AssetDatabase.IsValidFolder(dir.TrimEnd('/')))AssetDatabase.CreateFolder("Assets/RaiseFarm/Resources","Five");
var touched=new HashSet<string>();
using(var stream=new BinaryReader(File.OpenRead(Path.Combine(Application.dataPath,"../Temp/Arts"+age+"/Annex.meshpack")))){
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
    var file=dir+key+".asset";
    var m=AssetDatabase.LoadAssetAtPath<Mesh>(file);
    if(!m){m=new Mesh{name=key};AssetDatabase.CreateAsset(m,file);}
    m.Clear();m.indexFormat=count>65534?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16;
    m.vertices=verts;m.normals=norm;m.uv=uv;m.uv2=uv2;m.colors32=colors;m.triangles=tris;m.RecalculateBounds();
    EditorUtility.SetDirty(m);touched.Add(key);
    AssetDatabase.SaveAssetIfDirty(m);
 }
}
return new {meshes=touched.Count};
