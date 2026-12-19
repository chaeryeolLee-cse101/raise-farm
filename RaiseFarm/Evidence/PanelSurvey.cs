using RaiseFarm.Forest;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using System.Reflection;
FarmArchive.Session="Temp/Measurements-"+System.Guid.NewGuid().ToString("N");
var scenePath="Assets/RaiseFarm/Scenes/HearthWatch.unity";
int errors=0;
void OnLog(string msg,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)errors++;}
Application.logMessageReceived+=OnLog;
var interval=OnDemandRendering.renderFrameInterval;
try{

    var a=typeof(EditorWindow).Assembly;
    var type=a.GetType("UnityEditor.GameViewSizes");
    var sizes=type.BaseType.GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);
    var group=type.GetMethod("GetGroup").Invoke(sizes,new object[]{0});
    var v=EditorWindow.GetWindow(a.GetType("UnityEditor.GameView"));
    var index=v.GetType().GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);
    int original=(int)index.GetValue(v);
    // Temporarily resize the in-memory WXGA view and restore it without saving a custom size.
    var temp=group.GetType().GetMethod("GetGameViewSize").Invoke(group,new object[]{4});
    var width=temp.GetType().GetProperty("width");var height=temp.GetType().GetProperty("height");
    var oldW=width.GetValue(temp);var oldH=height.GetValue(temp);
    var folder="Evidence/ui/";
    Directory.CreateDirectory(folder);
    var report=new System.Text.StringBuilder("view,width,height,labels,overflow\n");
    try{
        width.SetValue(temp,1280);height.SetValue(temp,720);
        await EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
        await Awaitable.NextFrameAsync();
        var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();var s=w.State;
        var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Idle",152);
        async Awaitable Shoot(string path){
            foreach(int id in new int[]{3,4}){
                index.SetValue(v,id);
                for(int i=0;i<10;i++)await Awaitable.NextFrameAsync();
                await Awaitable.EndOfFrameAsync();var shot=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(folder+path+"-"+shot.width+".png",shot.EncodeToPNG());
                int labels=0;var over="";
                foreach(var t in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None)){
                    if(!t.isActiveAndEnabled || t.canvasRenderer.GetInheritedAlpha()<.1f || t.text.Length==0)continue;
                    labels++;
                    if(t.preferredHeight>t.rectTransform.rect.height+2)over+=" "+t.transform.parent.name;
                }
                report.AppendLine($"{path},{shot.width},{shot.height},{labels},{over}");
                UnityEngine.Object.Destroy(shot);
            }
        }
        await Shoot("title");
        w.NewFarm();await Shoot("guide");
        w.MenuKey(Key.Escape);await Shoot("pause");w.MoveMenu(1);w.SelectMenu();await Shoot("options");
        w.MenuKey(Key.Escape);w.MoveMenu(2);w.SelectMenu();await Shoot("keys");w.MenuKey(Key.Escape);w.MenuKey(Key.Escape);
        s.Tick(s.Remaining-9.8f);await Shoot("dusk");
        s.Tick(11);await Shoot("night");

        File.WriteAllText(folder+"sizes.csv",report.ToString());
        return new{errors,sizes=report.ToString()};
    }finally{
        width.SetValue(temp,oldW);height.SetValue(temp,oldH);index.SetValue(v,original);
    }
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
