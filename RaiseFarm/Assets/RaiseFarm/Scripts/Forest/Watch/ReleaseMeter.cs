#if !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace RaiseFarm.Forest
{
    // Opt-in release-player measurement. No test runner, accelerated time or rendering skips.
    public sealed class ReleaseMeter:MonoBehaviour
    {
        public static readonly bool Crowd=Array.IndexOf(Environment.GetCommandLineArgs(),"-roundBenchmark")>=0;
        public static readonly bool Running=Crowd || Array.IndexOf(Environment.GetCommandLineArgs(),"-farmAudit")>=0;
        public static readonly string Id=Guid.NewGuid().ToString("N");
        readonly List<double> frames=new(36000);
        FarmWatch watch;
        FarmPilot pilot;
        int errors,firstRendered;
        double previous,begin;
        string root;
        void Awake()
        {
            Application.logMessageReceived+=OnLog;
            Application.runInBackground=true;
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            root=Path.GetFullPath(Path.Combine(Application.dataPath,"..","..","..","Evidence",GetComponent<FarmWatch>().data.Five?"Five":".","build"));
            Directory.CreateDirectory(root);
        }
        void OnLog(string message,string stack,LogType kind)
        {
            if(kind==LogType.Exception || kind==LogType.Error || kind==LogType.Assert)errors++;
        }
        void OnDestroy()=>Application.logMessageReceived-=OnLog;
        void Start()
        {
            watch=GetComponent<FarmWatch>();
            // Let the audit's virtual devices drive the player when its window is in the background.
            UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior=
                UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            pilot=gameObject.AddComponent<FarmPilot>();
            pilot.Connect("Full",225);
        }
        void LateUpdate()
        {
            double now=Time.realtimeSinceStartupAsDouble;
            if(begin==0){
                if(watch.AtTitle)return;
                firstRendered=Time.renderedFrameCount;previous=begin=now;
                return;
            }
            frames.Add(now-previous);previous=now;
            if(now-begin<120)return;
            enabled=false;
            var s=watch.State;
            var quality=GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            var info=FormattableString.Invariant($"{Screen.width},{Screen.height},{errors},{pilot.Presses},{s.farm.Harvested},{s.Day},{s.AgeIndex},{s.Dark},{s.Kills},{quality.renderScale:F2},{OnDemandRendering.renderFrameInterval},{SystemInfo.graphicsDeviceName},{Application.buildGUID},{Time.renderedFrameCount-firstRendered}");
            File.WriteAllLines(Path.Combine(root,"frames.csv"),frames.ConvertAll(f=>f.ToString("R",CultureInfo.InvariantCulture)));
            File.WriteAllText(Path.Combine(root,"release.csv"),"width,height,errors,inputs,harvest,day,era,night,kills,renderScale,interval,gpu,buildGUID,rendered\n"+info+"\n");
            Debug.Log("Release measurement complete "+info);
            ScreenCapture.CaptureScreenshot(Path.Combine(root,"release.png"));
            StartCoroutine(QuitNext());
        }
        System.Collections.IEnumerator QuitNext()
        {
            for(int i=0;i<8;i++)yield return null;
            Application.Quit();
        }
    }
}
#endif
