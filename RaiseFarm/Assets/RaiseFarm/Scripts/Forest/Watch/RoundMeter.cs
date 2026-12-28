using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RaiseFarm.Forest
{
    public sealed partial class WatchRules
    {
        internal void BeginSamplePass(){Health=plan.playerLife;Integrity=plan.baseLife;}
    }
    public sealed partial class FarmWatch
    {
        // Off the normal start path. This scene fixture uses the live combat and rendering
        // systems with isolated saves, with a denser group than a typical day produces.
        internal Raider[] BeginCrowd()
        {
            if(!AtTitle || HasContinue || !State.Round)throw new InvalidOperationException("Expected an isolated title screen");
            NewFarm();
            var r=CaptureFarm();
            r.farmSeed=516;r.age=r.seed=1;r.day=18;r.survived=17;r.lesson=5;
            r.goods.bins[0]=56;r.goods.bins[1]=155;r.food=211;
            State.Restore(r);Lesson=5;RaidSeed=r.farmSeed;SetEra();
            if(!State.Goods.Finish(State.Goods.Quote(3),1))throw new InvalidOperationException("pike");
            EquipWeapon(3);
            MoveObserver();
            State.Tick(data.daySeconds);
            InputAndTime(.01f,FarmPilot.Keys,false);
            dusk=1;Lighting(0);
            var raiders=new Raider[data.rounds.limit];
            for(int i=0;i<raiders.Length;i++){
                var role=State.Craft.attackers[i%4];
                bool leader=i==9;
                var slot=new WaveMember(role,1,i/4,0,Mathf.RoundToInt(role.life*data.rounds.vitality[State.Tonight.local-1]*(leader?data.rounds.bossLife:1)),leader,false);
                raiders[i]=SpawnVisitor(i,slot);
            }
            spawnCursor=Spawned;
            return raiders;
        }
        internal void MoveObserver()
        {
            J.Player.Body.enabled=false;
            transform.position=new Vector3(-.74f,.03f,-1.61f);
            J.Player.Body.enabled=true;
            J.Player.Face(new Vector3(1,-.11f,0));shove=Vector3.zero;
        }
        internal void ResetLane(Raider r,int index,int wave)
        {
            float lane=(index%4-1.5f)*1.49f;
            var spot=new Vector3(5.45f+index/4*1.81f,0,-1.61f+lane+.13f*Mathf.Sin(wave+index));
            var cell=paths.FreeCell(spot);
            r.transform.position=paths.Point(cell);r.transform.rotation=Quaternion.LookRotation(Vector3.left);
            r.cell=cell;r.route.Clear();r.route.Push(cell);
            r.wind=r.onField=r.runLeft=r.fire=r.still=0;
            r.flank=0;r.trampled=r.bashed=r.rushed=false;r.plot=r.plotCell=-1;
            r.delay=.1f*(index%3);r.stepOrigin=r.transform.position;
        }
    }

    // Started exclusively by -roundBenchmark. Every frame of the fixed interval counts,
    // including hitches, combat, and all resets. Screenshots occur before measurement.
    [DefaultExecutionOrder(7500)]
    public sealed class RoundMeter:MonoBehaviour
    {
        const int Required=12;
        const double Warmup=12,Seconds=60;
        readonly double[] samples=new double[131072];
        FarmWatch w;
        Raider[] actors;
        int errors,passes,count,startFrame,firstVisible=Required,minLive=Required,pass;
        double first,begin,previous,next;
        bool photo,flushed;
        string dir;
        Camera view;
        RenderTexture buffer;
        RenderPipeline.StandardRequest request;
        int drawn,startDrawn;
        bool sampling;
        void Rendered(ScriptableRenderContext context,Camera cam)
        {
            if(sampling && cam==view)drawn++;
        }
        void EnableCapture()
        {
            // Hidden Windows players can advance Time.renderedFrameCount without
            // drawing to a swapchain. Make one real URP render per game tick.
            buffer=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            buffer.Create();
            view.enabled=false;
            view.targetTexture=buffer;
            view.aspect=16f/9;
            var overlay=GameObject.Find("Woodland overlay").GetComponent<Canvas>();
            overlay.renderMode=RenderMode.ScreenSpaceCamera;overlay.worldCamera=view;
            overlay.planeDistance=view.nearClipPlane+.004f;
            request=new RenderPipeline.StandardRequest {destination=buffer};
            RenderPipelineManager.endCameraRendering+=Rendered;
        }
        void Draw()
        {
            sampling=true;
            try { RenderPipeline.SubmitRenderRequest(view,request); }
            finally { sampling=false; }
        }
        void Picture()
        {
            var original=RenderTexture.active;
            var rgb=new Texture2D(buffer.width,buffer.height,TextureFormat.RGB24,false);
            try{
                RenderTexture.active=buffer;
                rgb.ReadPixels(new Rect(0,0,buffer.width,buffer.height),0,0,false);
                rgb.Apply(false);
                File.WriteAllBytes(Path.Combine(dir,"crowd.png"),rgb.EncodeToPNG());
            }finally{
                RenderTexture.active=original;Destroy(rgb);
            }
        }
        void OnLog(string message,string trace,LogType level){
            if(level is LogType.Assert or LogType.Exception or LogType.Error)errors++;
        }
        void Awake(){
            Application.runInBackground=true;
            Application.logMessageReceived+=OnLog;
        }
        void OnDestroy(){
            Application.logMessageReceived-=OnLog;
            RenderPipelineManager.endCameraRendering-=Rendered;
            if(buffer){
                if(view)view.targetTexture=null;
                buffer.Release();Destroy(buffer);
            }
        }
        void Start()
        {
            w=GetComponent<FarmWatch>();view=w.J.Player.Eye;
            dir=Path.GetDirectoryName(FarmArchive.MainFile);
            Directory.CreateDirectory(dir);
            OnDemandRendering.renderFrameInterval=1;
            UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior=
                UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            var bot=gameObject.AddComponent<FarmPilot>();bot.Connect("Idle",516);
            actors=w.BeginCrowd();EnableCapture();
            ResetApproach();
            first=Time.realtimeSinceStartupAsDouble;
        }
        void ResetApproach()
        {
            w.State.BeginSamplePass();w.MoveObserver();
            for(int j=0;j<actors.Length;j++)w.ResetLane(actors[j],j,pass);
            pass++;next=Time.timeAsDouble+3.15;
        }
        void LateUpdate()
        {
            if(flushed || actors==null)return;
            if(Time.timeAsDouble>=next)ResetApproach();
            Draw();
            double now=Time.realtimeSinceStartupAsDouble;
            if(!photo && now-first>4.1){
                Picture();photo=true;
            }
            if(now-first<Warmup)return;
            if(begin==0){
                begin=previous=now;
                startFrame=Time.renderedFrameCount;startDrawn=drawn;
                return;
            }
            int live=0,visible=0;
            foreach(var r in actors){
                if(!r || r.Dead || !r.gameObject.activeInHierarchy)continue;
                live++;
                var p=view.WorldToViewportPoint(r.Aim);
                if(p.z>0 && p.x>=0 && p.x<1 && p.y>=0 && p.y<1)visible++;
            }
            minLive=Math.Min(minLive,live);firstVisible=Math.Min(firstVisible,visible);
            if(live==Required && w.State.AgeIndex==1 && w.State.Dark && Time.timeScale==1 &&
                Time.captureDeltaTime==0 && OnDemandRendering.renderFrameInterval==1 && w.LiveVisitors==Required)passes++;
            samples[count++]=now-previous;previous=now;
            if(now-begin>=Seconds || count==samples.Length){
                flushed=true;
                Write(now);
                StartCoroutine(Close());
            }
        }
        void Write(double now)
        {
            var text=new StringBuilder("frame,ms\n");
            double slow=0,window=0,worstWindow=double.MaxValue;
            int low=0,j=0;
            for(int k=0;k<count;k++){
                var dt=samples[k];slow=Math.Max(slow,dt);
                if(dt>1.0/30)low++;
                window+=dt;
                while(k>j && window-samples[j]>=1)window-=samples[j++];
                if(window>=1)worstWindow=Math.Min(worstWindow,(k-j+1)/window);
                text.Append(k+1).Append(',').AppendLine((dt*1000).ToString("F6",CultureInfo.InvariantCulture));
            }
            File.WriteAllText(Path.Combine(dir,"frames.csv"),text.ToString());
            int rendered=Time.renderedFrameCount-startFrame;
            var urp=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var title="width,height,quality,renderScale,gpu,api,guid,warmup,seconds,frames,rendered,validFrames,minAlive,minInView,errors,averageFPS,minimumFPS,worstSecondFPS,over33ms,interval,passes,cameraRenders,targetWidth,targetHeight,frameLimit";
            var line=FormattableString.Invariant($"{Screen.width},{Screen.height},{QualitySettings.names[QualitySettings.GetQualityLevel()]},{urp.renderScale:F2},{SystemInfo.graphicsDeviceName},{SystemInfo.graphicsDeviceType},{Application.buildGUID},{Warmup},{now-begin:F6},{count},{rendered},{passes},{minLive},{firstVisible},{errors},{count/(now-begin):F3},{1/slow:F3},{worstWindow:F3},{low},{OnDemandRendering.renderFrameInterval},{pass},{drawn-startDrawn},{buffer.width},{buffer.height},{Application.targetFrameRate}");
            File.WriteAllText(Path.Combine(dir,"night.csv"),title+"\n"+line+"\n");
            Debug.Log("Crowd sample complete "+line);
        }
        IEnumerator Close()
        {
            yield return null;yield return null;
            Application.Quit();
        }
    }
}
