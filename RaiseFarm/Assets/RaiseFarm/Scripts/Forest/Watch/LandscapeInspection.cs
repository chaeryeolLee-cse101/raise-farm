#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        public static void Tour(FarmWatch w)
        {
            var distinct=new System.Collections.Generic.HashSet<Mesh>();
            var log=new System.Text.StringBuilder("age,types,renderers,beds,triangles\n");
            for(int era=0;era<7;era++){
                Ready(w,era);
                int total=0,visible=0;
                var assets=new System.Collections.Generic.HashSet<Mesh>();
                foreach(var tile in w.Yard){
                    var mesh=tile.sharedMesh;
                    Check(mesh && mesh.name.EndsWith(era.ToString()),"wrong period "+era);
                    var r=tile.GetComponent<MeshRenderer>();
                    Check(r && r.enabled && r.sharedMaterial && r.sharedMaterial.shader.isSupported && mesh.vertexCount>30,"bad landscape");
                    if(tile.gameObject.activeInHierarchy){
                        visible++;assets.Add(mesh);total+=mesh.triangles.Length/3;
                    }
                }
                Check(assets.Count>=9 && visible>=9,"less than nine distinct types");
                foreach(var mesh in assets)Check(distinct.Add(mesh),"reused "+mesh.name);
                for(int land=3;land<=9;land++){
                    w.State.farm.Land=land;
                    w.J.RestoreClearing(w.CaptureFarm());
                    for(int n=0;n<land;n++){
                        if(n>=3)Check(!w.J.grove[n-3].gameObject.activeInHierarchy,"stump in cleared soil");
                        var tag=w.BedTags[n];
                        Check(tag.gameObject.activeInHierarchy && tag.sharedMesh.name=="FieldTag"+era && w.plotFrames[n].sharedMesh.name=="Furrow"+era,"expanded bed "+n);
                    }
                }
                log.AppendLine($"{era},{assets.Count},{visible},9,{total}");
            }
            File.WriteAllText("Evidence/eras/yard.csv",log.ToString());
        }
    }
}
#endif
