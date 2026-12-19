#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        public static void AuditScene(FarmWatch w)
        {
            int components=0,materials=0,refs=0;
            void Scan(UnityEngine.Object obj)
            {
                Check(obj,"missing component");
                components++;
                using var serialized=new UnityEditor.SerializedObject(obj);
                using var field=serialized.GetIterator();
                while(field.Next(true)){
                    if(field.propertyType!=UnityEditor.SerializedPropertyType.ObjectReference)continue;
                    refs++;
                    Check(field.objectReferenceValue || field.objectReferenceInstanceIDValue==0,"missing "+obj.name+" "+field.propertyPath);
                }
                if(obj is Renderer r)foreach(var m in r.sharedMaterials){
                    Check(m && m.shader && m.shader.isSupported && !m.shader.name.Contains("Error"),"shader "+r.name);
                    materials++;
                }
            }
            foreach(var root in w.gameObject.scene.GetRootGameObjects())
                foreach(var c in root.GetComponentsInChildren<Component>(true))Scan(c);
            Scan(w.data);
            foreach(var enemy in w.data.invaders)foreach(var c in enemy.GetComponentsInChildren<Component>(true))Scan(c);
            foreach(var item in w.data.ages)Check(item.homeUpgrade && item.toolMesh && item.weaponMesh,"age data "+item.name);
            foreach(var plant in w.data.crops)Check(plant.plant,"crop "+plant.name);
            Check(components>100 && materials>100 && refs>100,"no scene");
            for(int i=0;i<7;i++){
                Ready(w,i);
                foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                    foreach(var m in r.sharedMaterials)Check(m && m.shader && m.shader.isSupported && !m.shader.name.Contains("Error"),"age shader "+i+" "+r.name);
            }
            string counts=$"components={components} references={refs} materials={materials} eras=7 missing=0 broken=0";
            File.WriteAllText("Evidence/test_results/references.txt",counts);Debug.Log(counts);
        }
        static double Value(string s)=>double.Parse(s,System.Globalization.CultureInfo.InvariantCulture);
        public static void MeasureEndurance()
        {
            for(int run=0;run<2;run++){
                var rows=File.ReadAllLines("Evidence/build/days"+run+".csv");
                Check(rows.Length==32,"30 full cycles");
                double baseline=Value(rows[1].Split(',')[5]);
                for(int i=1;i<=31;i++){
                    var a=rows[i].Split(',');
                    Check(Value(a[0])==i && Value(a[1])>=0 && Value(a[2])==0 && Value(a[3])==0 && Value(a[4])==(i-1)/3*run && Value(a[12])==i-1,"invalid day "+i);
                    Check(baseline>0 && Value(a[5])>0 && Value(a[5])/baseline<=1.20,"memory at dawn "+i);
                    if(i>1)Check(Value(a[6])>Value(rows[i-1].Split(',')[6]) && Value(a[7])>0,"pilot progress "+i);
                }
            }
        }
        public static void MeasureBuild()
        {
            Check(File.Exists("Builds/Windows/RaiseFarm.exe") && new FileInfo("Builds/Windows/RaiseFarm.exe").Length>10000,"player");
            var summary=File.ReadAllLines("Evidence/build/release.csv")[1].Split(',');
            Check(Value(summary[0])==1920 && Value(summary[1])==1080 && Value(summary[2])==0 && Value(summary[3])>0 && Value(summary[4])>0,"size, errors, presses or crop");
            var frames=File.ReadAllLines("Evidence/build/frames.csv");
            var dt=Array.ConvertAll(frames,Value);Array.Sort(dt);
            Check(Value(summary[10])==1 && Value(summary[13])>=frames.Length-1,"renderer skipped frames");
            double total=0,slow=0;int n=(int)Math.Ceiling(dt.Length*.01);
            for(int i=0;i<dt.Length;i++){
                Check(dt[i]>0 && !double.IsInfinity(dt[i]),"frame duration");
                total+=dt[i];if(i>=dt.Length-n)slow+=dt[i];
            }
            Check(total>=120 && dt.Length/total>=60 && n/slow>=30,"player performance "+dt.Length/total+" / "+n/slow);
        }
    }
}
#endif
