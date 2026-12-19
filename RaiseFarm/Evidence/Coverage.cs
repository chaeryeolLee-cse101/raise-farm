using RaiseFarm.Forest;
using UnityEngine;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
FarmArchive.Session="Temp/Measurements-"+System.Guid.NewGuid().ToString("N");
var scenePath="Assets/RaiseFarm/Scenes/HearthWatch.unity";
int errors=0;
void OnLog(string msg,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)errors++;}
Application.logMessageReceived+=OnLog;
var interval=OnDemandRendering.renderFrameInterval;
try{

    var file="Evidence/test_results/usage.csv";
    var steps="Evidence/test_results/session.csv";
    File.WriteAllText(steps,"frame,day,era,elapsed_seconds,points,food,harvest,land,defeats,choices,stage,event\n");
    var count=new SortedDictionary<string,int>();
    void Add(string name,int n=1){count[name]=(count.ContainsKey(name)?count[name]:0)+n;}
    void Demand(bool b,string note){if(!b)throw new System.InvalidOperationException(note);}
    await EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
    await Awaitable.NextFrameAsync();
    var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();var s=w.State;
    var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Idle",423);bot.ConnectPad();
    var body=w.transform;
    double start=Time.timeAsDouble;
    void Log(string action){
        File.AppendAllText(steps,System.FormattableString.Invariant($"{Time.frameCount},{s.Day},{s.AgeIndex},{Time.timeAsDouble-start:F3},{s.Total},{s.Food},{s.farm.Harvested},{s.farm.Land},{s.TotalDefeats},{w.Choices},{w.SiegePart},{action}\n"));
    }
    int era=-1,previous=-1,prevDay=0,previousMedals=0,stage=0,maxStage=0,notices=0;
    bool night=false,credits=false,offered=false,clip=false,summary=false;
    int[] phases=new int[9];
    var sown=new bool[9];
    int saveAge=-1;
    var guards=new HashSet<int>();
    int[] heard=new int[18];
    int sampleFrames=0;long lastSave=0;
    var seen=new HashSet<RaiderKind>();
    var different=new HashSet<Mesh>();
    var poses=new Dictionary<Raider,Vector3>();
    var voiceRef=typeof(FarmWatch).GetField("voices",BindingFlags.Instance|BindingFlags.NonPublic);
    string toast="";
    int lastWall=0,lastTrap=0;
    var seenWeather=new HashSet<int>();
    var seenPages=new HashSet<string>();
    void Measure(){
        if(!w || w.AtTitle)return;
        sampleFrames++;
        if(w.Paused && seenPages.Add(w.Page.ToString())){Add("menu."+w.Page);Log("open-"+w.Page);}
        if(w.Presenting && !clip){Add("era.cinematic");Log("cinema");}
        clip=w.Presenting;
        if(w.Summary && w.Presenting && !summary)Add("era.summary");summary=w.Summary&&w.Presenting;
        if(w.Gifts && !offered){Add("gift.offers");Log("choice");}offered=w.Gifts;
        if(w.EndScreen && !credits){Add("ending.shown");Log("credits");}credits=w.EndScreen;
        if(w.SiegePart>stage && s.LastRaid){stage=w.SiegePart;maxStage=Mathf.Max(maxStage,stage);Log("siege-"+stage);}
        if(era!=s.AgeIndex){
            era=s.AgeIndex;Log("age-"+era);
            foreach(var part in w.Yard)if(part && part.gameObject.activeInHierarchy && part.sharedMesh)different.Add(part.sharedMesh);
            Add("yard.eras");
        }
        if(previous!=w.Lesson){Add("guide."+w.Lesson);previous=w.Lesson;}
        if(prevDay!=s.Day){Log("morning");prevDay=s.Day;}
        if(night!=s.Dark){
            night=s.Dark;if(night){Add("nights.started");Log("night");}
            else {Add("dawn");Log("night-finished");}
        }
        if(w.SkyActive && !s.Dark && seenWeather.Add(s.Day)){Add("weather."+s.Weather);Log("sky-"+s.Weather);}
        if(w.NewMedal.Length>0 && toast!=w.NewMedal)notices++;
        toast=w.NewMedal;
        if(w.MedalCount>previousMedals){previousMedals=w.MedalCount;Log("medals-"+previousMedals);}
        for(int i=0;i<s.farm.Land;i++){
            int next=(int)s.farm.rows[i].Phase;
            if(phases[i]!=next){
                if(phases[i]==(int)Phase.Hollow && next!=(int)Phase.Ground)sown[i]=true;
                if(phases[i]==(int)Phase.Ripe && (next==(int)Phase.Ground || next==(int)Phase.Hollow)){
                    Add("reap.age"+era);
                    if(sown[i] && s.cultivar[i]==era){
                        Add("cultivar.age"+era);
                        if(saveAge!=era){saveAge=era;Log("crop-"+era);}
                    }
                    sown[i]=false;
                }
                Add("phase."+s.farm.rows[i].Phase);phases[i]=next;
            }
        }
        foreach(var a in w.Enemies)if(a && a.gameObject.activeInHierarchy && !a.Dead){
            if(poses.TryGetValue(a,out var old) && Vector3.Distance(a.transform.position,old)>.001f)Add("motion.movingSamples");
            poses[a]=a.transform.position;seen.Add(a.kind);
        }
        if(w.WallsPlaced>lastWall){Log("palisade");lastWall=w.WallsPlaced;}
        if(w.SnaresPlaced>lastTrap){Log("trap");lastTrap=w.SnaresPlaced;}
        if(w.Theme && w.Theme.isPlaying && w.Theme.timeSamples>0)Add(s.Dark?"score.nightSamples":"score.daySamples");
        var voices=(AudioSource[])voiceRef.GetValue(w);
        for(int i=0;i<voices.Length;i++)if(voices[i] && voices[i].isPlaying && voices[i].timeSamples>0)heard[i]++;
        var changed=File.GetLastWriteTimeUtc(FarmArchive.MainFile).Ticks;
        if(changed!=lastSave && File.Exists(FarmArchive.MainFile)){lastSave=changed;Add("save.observedWrites");}
        if(FarmInput.UsingPad)Add("pad.activeSamples");
        if(FarmPilot.Keys!=null)foreach(var control in FarmPilot.Keys.allKeys)if(control.wasPressedThisFrame)Add("key."+control.keyCode);
        if(FarmInput.Use)Add("use.heldSamples");
        if(s.Food<0 || float.IsNaN(s.Remaining) || !float.IsFinite(body.position.x))throw new System.Exception("invalid frame");
    }
    async Awaitable Frame(){await Awaitable.NextFrameAsync();Measure();}
    async Awaitable Tap(Key k){
        bot.TestKey=k;await Frame();await Frame();bot.TestKey=Key.None;await Frame();await Frame();
    }
    async Awaitable Pad(params GamepadButton[] keys){
        bot.PadState=new GamepadState(keys);await Frame();await Frame();bot.PadState=default;await Frame();await Frame();
    }
    Time.captureDeltaTime=.05f;OnDemandRendering.renderFrameInterval=12;
    Demand(w.AtTitle && !w.HasContinue && s.Total==0,"starting state");
    Log("empty-title");
    await Pad(GamepadButton.North);await Pad(GamepadButton.South);
    Demand(!w.AtTitle && FarmInput.UsingPad,"pad start");Add("pad.newGame");
    await Pad(GamepadButton.Start);await Pad(GamepadButton.DpadDown);await Pad(GamepadButton.South);
    await Pad(GamepadButton.DpadLeft);Demand(w.Options.master<1,"volume");Add("settings.adjusted");
    await Pad(GamepadButton.East);await Pad(GamepadButton.Start);
    await Tap(Key.Escape);await Tap(Key.DownArrow);await Tap(Key.DownArrow);await Tap(Key.Enter);await Tap(Key.Enter);
    await Tap(Key.LeftArrow);for(int j=0;j<3;j++)await Tap(Key.DownArrow);
    await Tap(Key.Enter);await Tap(Key.U);await Tap(Key.Escape);await Tap(Key.Escape);await Tap(Key.Escape);
    await Tap(Key.U);Demand(w.Help && FarmInput.Assigned(Key.H)==Key.U,"rebinding");Add("bindings.used");await Tap(Key.U);
    await Tap(Key.Tab);Demand(w.J.BookOpen,"notes");Add("journal.open");await Tap(Key.Tab);
    await Pad(GamepadButton.DpadUp);
    var axe=w.J.axe;
    for(int i=0;i<480 && s.farm.Land==3 && w.Axing;i++){
        var v=axe.tree.Hinge-w.Eye.position;
        var wanted=Quaternion.LookRotation(v).eulerAngles;var now=w.Eye.eulerAngles;
        var aim=new Vector2(Mathf.DeltaAngle(now.y,wanted.y),Mathf.DeltaAngle(wanted.x,now.x));
        bot.PadState=new GamepadState{
            rightStick=Vector2.ClampMagnitude(aim*.12f,1),
            leftStick=!axe.InReach && Mathf.Abs(aim.x)<28?Vector2.up:Vector2.zero,
            rightTrigger=axe.InReach && axe.Aimed?1:0};
        await Frame();
    }
    Log("axe-land-"+s.farm.Land);
    bot.PadState=default;await Frame();await Pad(GamepadButton.DpadLeft);
    Add("trees.felled",s.farm.Land-3);
    int landBefore=s.farm.Land;
    await Tap(Key.Escape);await Tap(Key.UpArrow);
    Log("leave-to-title");
    bot.TestKey=Key.Enter;
    for(int i=0;i<600 && w;i++)await Awaitable.NextFrameAsync();
    Demand(!w,"load did not start");
    await Awaitable.NextFrameAsync();await Awaitable.NextFrameAsync();
    w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();s=w.State;body=w.transform;
    Demand(w.AtTitle && w.HasContinue,"title after save");
    bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Idle",423);
    await Tap(Key.Enter);
    Demand(!w.AtTitle && s.farm.Land==landBefore && w.Options.master<1 && FarmInput.Assigned(Key.H)==Key.U,"restored");
    Add("save.fullReload");Log("continued");
    bot.Disconnect();bot.Connect("Full",423);
    Time.captureDeltaTime=1f/80;OnDemandRendering.renderFrameInterval=84;
    bool panels=false,didDodge=false;
    int wet=0,daysFinished=0;
    int currentDay=s.Day;
    for(int i=0;i<59000 && s.Day<=30;i++){
        if(!w.Paused && !w.AtTitle && !w.Presenting && !w.EndScreen && !w.Gifts && !w.J.BookOpen)Time.timeScale=8;
        bot.HoldEra=s.Day<3 || (s.Day==3 && s.Remaining>78) || saveAge!=s.AgeIndex;
        bot.TestKey=Key.None;
        bot.NoForge=w.WallsPlaced==0 || w.SnaresPlaced==0;
        if(!s.Dark && !w.Gifts && !w.Presenting && !w.EndScreen){
            if(w.WallsPlaced==0 && s.Food>=s.BuildCost(false))bot.TestKey=Key.Z;
            else if(w.SnaresPlaced==0 && s.Food>=s.BuildCost(true))bot.TestKey=Key.X;
        }
        if(s.Dark && !didDodge && s.Remaining<37 && !w.Calm){bot.TestKey=Key.LeftCtrl;didDodge=true;}
        if(s.Dark && !w.Calm && guards.Add(s.Day) &&
            (w.Parries==0 || !count.ContainsKey("guard.covered") || heard[13]==0)){
            // Walk toward the attacker, as in the Full pilot. A short, timed
            // press follows the held guard. Keep the same mouse sensitivity.
            bot.TestKey=Key.None;
            bot.Disconnect();bot.Connect("Idle",423);
            Time.captureDeltaTime=1f/60;Time.timeScale=3;
            double entered=Time.timeAsDouble;
            var swing=typeof(Raider).GetField("wind",BindingFlags.Instance|BindingFlags.NonPublic);
            var aimed=typeof(Raider).GetField("aimingAtPlayer",BindingFlags.Instance|BindingFlags.NonPublic);
            bool held=count.ContainsKey("guard.covered"),injured=heard[13]>0;
            Vector2 mouseDelta=Vector2.zero;
            void Aim(){
                if(InputState.currentUpdateType==InputUpdateType.Dynamic)
                    InputSystem.QueueDeltaStateEvent(FarmPilot.Pointer.delta,mouseDelta);
            }
            InputSystem.onBeforeUpdate+=Aim;
            try{
                while(s.Dark && Time.timeAsDouble-entered<17 && (!held || w.Parries==0 || !injured)){
                    Raider target=null;float best=float.MaxValue;
                    foreach(var a in w.Enemies){
                        if(!a || a.Dead || !a.gameObject.activeInHierarchy)continue;
                        var diff=a.transform.position-body.position;diff.y=0;
                        float cost=diff.magnitude;
                        if((bool)aimed.GetValue(a) && (float)swing.GetValue(a)>0)cost-=8;
                        if(cost>=best)continue;
                        target=a;best=cost;
                    }
                    mouseDelta=Vector2.zero;bot.TestKey=Key.None;bot.HoldBlock=false;
                    if(target){
                        var diff=target.transform.position-body.position;diff.y=0;
                        var wanted=Quaternion.LookRotation(target.Aim-w.Eye.position).eulerAngles;var now=w.Eye.eulerAngles;
                        var degrees=new Vector2(Mathf.DeltaAngle(now.y,wanted.y),Mathf.DeltaAngle(wanted.x,now.x));
                        mouseDelta=Vector2.ClampMagnitude(degrees,19.5f)/(.093f*w.J.Player.Sensitivity);
                        if(Mathf.Abs(degrees.x)<25)bot.TestKey=diff.magnitude>1.39f?Key.W:diff.magnitude<.77f?Key.S:Key.None;
                        float tell=(float)swing.GetValue(target);
                        bot.HoldBlock=!held || (w.Parries==0 && tell>0 && tell<=.135f);
                    }
                    int health=s.Health,parries=w.Parries;
                    await Frame();
                    if(s.Health==health-2 && w.Blocking){
                        held=true;Add("guard.covered");Log("block");
                    }
                    if(w.Parries>parries)Log("parry");
                    if(s.Health<health-2){injured=true;Log("hurt");}
                }
            }finally{
                InputSystem.onBeforeUpdate-=Aim;
                bot.HoldBlock=false;bot.TestKey=Key.None;
            }
            bot.Disconnect();bot.Connect("Full",423);
            Time.captureDeltaTime=1f/80;if(!w.Gifts && !w.EndScreen)Time.timeScale=8;
        }
        int before=0;var water=w.J.WaterLeft;
        if(s.Weather==FieldWeather.Drizzle && s.AgeIndex==0)
            for(int j=0;j<s.farm.Land;j++)if(s.farm.rows[j].Phase==Phase.Buried)before|=1<<j;
        await Frame();
        if(before!=0 && water==w.J.WaterLeft)
            for(int j=0;j<s.farm.Land;j++)if((before&(1<<j))!=0 && s.farm.rows[j].Phase==Phase.Wet)wet++;
        if(currentDay!=s.Day){
            currentDay=s.Day;daysFinished++;
            if(s.Endless && w.Best>=2 && s.Streak==0)break;
        }
        if(!panels && s.Day>=2 && !s.Dark && !w.Gifts && !w.Presenting && !w.EndScreen && !w.J.Player.Guided){
            bot.TestKey=Key.None;
            bot.Disconnect();bot.Connect("Idle",423);
            await Tap(Key.J);Demand(w.Page==FarmWatch.Sheet.Medals,"medals screen");await Tap(Key.J);
            await Tap(Key.K);Demand(w.Page==FarmWatch.Sheet.Ledger,"statistics");await Tap(Key.K);
            bot.Disconnect();bot.Connect("Full",423);panels=true;
        }
    }
    Log("stop");
    Add("audio.cuesWithPlayback",System.Array.FindAll(heard,n=>n>0).Length);
    Add("sky.rainWatered",wet);
    Add("yard.distinctMeshes",different.Count);
    Add("motion.enemyKinds",seen.Count);Add("achievement.earned",w.MedalCount);Add("achievement.toasts",notices);
    Add("combat.charges",w.Charges);Add("combat.parries",w.Parries);Add("combat.dodges",w.Dodges);Add("combat.kills",s.TotalDefeats);
    Add("combat.weakHits",w.WeakHits);Add("combat.shieldsBroken",w.Breaks);
    Add("defence.palisades",w.WallsPlaced);Add("defence.snares",w.SnaresPlaced);
    Add("farm.reaped",s.Reaped);Add("farm.grain",s.farm.Harvested);Add("farm.forge",s.Forge);
    Add("era.advances",s.AgeIndex);Add("gift.choices",w.Choices);Add("ending.siegeStages",maxStage);
    Add("endless.best",w.Best);Add("endless.nights",Mathf.Max(0,s.EndlessNight-1));Add("session.days",daysFinished);
    Add("session.samples",sampleFrames);Add("session.errors",errors);
    int nCue=0;foreach(var tag in new[]{"dig","seed","cover","water","harvest","chop","build","era","warning","night","attack","block","parry","hit","defeat","dodge","dawn","reward"})
        Add("audio.samples."+tag,heard[nCue++]);
    var totals=new System.Text.StringBuilder("counter,count\n");
    foreach(var kv in count)totals.AppendLine(kv.Key+","+kv.Value);
    File.WriteAllText(file,totals.ToString());
    return new{errors,s.Day,s.Total,s.AgeIndex,s.StoryWon,w.Choices,s.TotalDefeats,w.Best,s.farm.Land,w.Parries,wet,sampleFrames};
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
