using System.IO;
using UnityEditor;
using System.Reflection;
var a=typeof(EditorWindow).Assembly;
var api=a.GetType("UnityEditor.LogEntries");
var row=a.GetType("UnityEditor.LogEntry");
var flags=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
var get=api.GetMethod("GetEntryInternal",flags);
var message=row.GetField("message",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
int n=(int)api.GetMethod("StartGettingEntries",flags).Invoke(null,null);
int warnings=0,errors=0;
var result=new System.Text.StringBuilder();
try{
    for(int i=0;i<n;i++){
        var item=System.Activator.CreateInstance(row,true);
        get.Invoke(null,new object[]{i,item});
        var text=(string)message.GetValue(item);
        if(text.Contains("warning CS")){result.AppendLine(text);warnings++;}
        if(text.Contains("error CS")){result.AppendLine(text);errors++;}
        if(i<4)result.AppendLine(text.Substring(0,System.Math.Min(330,text.Length)));
    }
}finally{
    api.GetMethod("EndGettingEntries",flags).Invoke(null,null);
}
File.WriteAllText("Evidence/test_results/compilerSurvey.txt",$"entries={n} warnings={warnings} errors={errors}\n"+result.ToString());
return new{n,warnings,errors,lines=result.ToString()};
