using System.IO;
using UnityEngine;
var folder="Evidence/eras/";
var records=File.ReadAllLines(folder+"diff.csv");
if(records.Length!=19)throw new System.Exception("Missing view comparison");
var output=new System.Text.StringBuilder("previous,next,view,stored,recounted,pixels,percent\n");
var prior=new Color32[3][];
int minimum=1920*1080,maximum=0;
for(int era=0;era<7;era++){
    for(int v=0;v<3;v++){
        var tex=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
        var data=File.ReadAllBytes(folder+era+"-"+v+".png");
        Color32[] pixels;
        try{
            if(!tex.LoadImage(data) || tex.width!=1920 || tex.height!=1080)throw new System.Exception("Bad image");
            pixels=tex.GetPixels32();
        }finally{Object.DestroyImmediate(tex);}
        if(era>0){
            int changes=0;
            for(int n=0;n<pixels.Length;n++){
                var l=prior[v][n];var r=pixels[n];int a=l.r-r.r,b=l.g-r.g,c=l.b-r.b;
                if(a*a+b*b+c*c>=3600)changes++;
            }
            var fields=records[(era-1)*3+v+1].Split(',');
            int expected=int.Parse(fields[3]);
            if(int.Parse(fields[0])!=era-1 || int.Parse(fields[1])!=era || int.Parse(fields[2])!=v ||
                expected!=changes || int.Parse(fields[4])!=pixels.Length || changes*4<pixels.Length)
                throw new System.Exception($"Mismatch at {era}-{v}  {changes} / {expected}");
            output.AppendLine(System.FormattableString.Invariant($"{era-1},{era},{v},{expected},{changes},{pixels.Length},{changes*100.0/pixels.Length:F4}"));
            minimum=Mathf.Min(minimum,changes);maximum=Mathf.Max(maximum,changes);
        }
        prior[v]=pixels;
    }
}
File.WriteAllText(folder+"recount.csv",output.ToString());
return new {pairs=records.Length-1,minimum,maximum};
