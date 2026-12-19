using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using System.IO;

// Unity.PerformanceTesting otherwise writes a second XML to persistentDataPath.
// Keep the runner, full NUnit results and CLI collector. Route that export
// to the project only during Verify.ps1, and restore its callback immediately.
[InitializeOnLoad]
sealed class ProjectResults : ICallbacks
{
    static ProjectResults()=>TestRunnerApi.RegisterTestCallback(new ProjectResults(),100);
    ICallbacks exporter;
    const string Marker="Temp/raise-farm-verify.txt";
    void Route(){
        if(exporter!=null || !File.Exists(Marker))return;
        // The package callback is managed by the test API, and can have
        // no native resource after an EditMode scene transition.
        var holder=typeof(TestRunnerApi).Assembly.GetType("UnityEditor.TestTools.TestRunner.Api.CallbacksHolder");
        var instance=holder.BaseType.GetProperty("instance").GetValue(null);
        foreach(var callback in (ICallbacks[])holder.GetMethod("GetAll").Invoke(instance,null)){
            if(callback.GetType().FullName=="Unity.PerformanceTesting.Editor.PerformanceTestRunSaver"){
                exporter=callback;TestRunnerApi.UnregisterTestCallback(callback);break;
            }
        }
    }
    public void RunStarted(ITestAdaptor t)=>Route();
    public void TestStarted(ITestAdaptor t)=>Route();
    public void TestFinished(ITestResultAdaptor t){}
    public void RunFinished(ITestResultAdaptor t){
        if(exporter==null)return;
        try{
            var name=Path.GetFileName(File.ReadAllText(Marker).Trim());
            string dst=Path.GetFullPath("Evidence/test_results/"+name+"-"+t.Test.TestMode+".xml");
            TestRunnerApi.SaveResultToFile(t,dst);
        }finally{
            TestRunnerApi.RegisterTestCallback(exporter);exporter=null;
        }
    }
}
