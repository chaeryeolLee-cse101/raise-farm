#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

namespace RaiseFarm.Forest
{
    // Batch-mode has no screen backbuffer. Draw the live Game camera and real HUD into one frame.
    [DefaultExecutionOrder(-9900)]
    public sealed class RoundCamera:MonoBehaviour
    {
        public string Error {get;private set;}
        readonly System.Collections.Generic.List<(FarmWatch watch,string path,int size)> shots=new();
        public void Queue(FarmWatch watch,string path,int width=1920)=>shots.Add((watch,path,width));
        // Read the previous complete frame before input changes the next pose. Skinning finishes after LateUpdate.
        internal System.Action AfterPose;
        void Update()
        {
            try{AfterPose?.Invoke();}catch(Exception e){Error=e.ToString();}
            AfterPose=null;
            foreach(var item in shots){
                try{
                    string result=Snap(item.watch,item.path,item.size);
                    if(item.watch.Hammering)HammerContact(item.watch,item.path);
                    MeasureCup(item.watch,item.path);
                    if(result.Contains("CLIPPED"))Error=item.path+" UI clipped";
                }catch(Exception e){Error=e.ToString();}
            }
            shots.Clear();
        }
        // Check the centre seam of the two posed hands as well as their bones.
        static void MeasureCup(FarmWatch w,string path)
        {
            string name=Path.GetFileName(path);
            if(name is not ("scoop" or "bank" or "carry" or "pour" or "free"))return;
            var j=w.J;
            var eye=j.Player.Eye.transform;
            var skin=j.liveHands.skin;
            var bones=skin.bones;
            string folder=Path.GetDirectoryName(path);
            string csv=Path.Combine(folder,"palm.csv");
            string seam=Path.Combine(folder,"seam.csv");
            if(!File.Exists(csv))File.WriteAllText(csv,"pose,finger,point,x,y,z,otherX,otherY,otherZ,apart,spacing\n");
            if(!File.Exists(seam))File.WriteAllText(seam,"pose,shown,held,water,fill,handX,handY,handZ,intersect,farSide,nearCentre,frontWater,wetSamples\n");
            bool visible=j.secondHand.gameObject.activeInHierarchy;
            Vector3 center=eye.InverseTransformPoint(j.water.position);
            int across=0,near=0,wet=0;float excursion=0,front=-1;
            if(visible){
                var rows=new StringBuilder();
                var last=new Vector3[4];
                foreach(string finger in new[]{"f_index","f_middle","f_ring","f_pinky","thumb"}){
                    for(int i=0;i<=3;i++){
                        Vector3 Tip(string side){
                            Transform b=Array.Find(bones,t=>t && t.name==finger+".0"+Mathf.Min(3,i+1)+"."+side);
                            return eye.InverseTransformPoint((i==3?b.GetChild(0):b).position);
                        }
                        var l=Tip("L");var r=Tip("R");
                        float gap=finger=="f_index"?0:Vector3.Distance(last[i],r);
                        last[i]=r;
                        rows.AppendLine(FormattableString.Invariant($"{name},{finger},{i},{r.x:F6},{r.y:F6},{r.z:F6},{l.x:F6},{l.y:F6},{l.z:F6},{Vector3.Distance(r,l):F6},{gap:F6}"));
                    }
                }
                File.AppendAllText(csv,rows.ToString());
                var mesh=new Mesh();
                try{
                    skin.BakeMesh(mesh);
                    var xf=eye.worldToLocalMatrix*Matrix4x4.TRS(skin.transform.position,skin.transform.rotation,Vector3.one);
                    var weights=skin.sharedMesh.boneWeights;
                    var vertices=mesh.vertices;
                    for(int i=0;i<vertices.Length;i++){
                        var bone=bones[weights[i].boneIndex0];
                        int side=bone.name.EndsWith(".L")?-1:bone.name.EndsWith(".R")?1:0;
                        if(side==0)continue;
                        var pt=xf.MultiplyPoint3x4(vertices[i]);
                        float d=side*pt.x;
                        if(pt.z<.26f || Mathf.Abs(d)>.14f)continue;
                        if(d<-.001f)across++;
                        excursion=Mathf.Max(excursion,-d);
                        if(Mathf.Abs(d)<.0035f)near++;
                        if(j.water.gameObject.activeInHierarchy){
                            Vector3 q=j.water.InverseTransformPoint(eye.TransformPoint(pt));
                            if(q.x*q.x/(.042f*.042f)+q.z*q.z/(.049f*.049f)<1 && Mathf.Abs(q.y)<.010f){
                                wet++;front=Mathf.Max(front,q.z);
                            }
                        }
                    }
                }finally{Destroy(mesh);}
            }
            File.AppendAllText(seam,FormattableString.Invariant($"{name},{visible},{j.WaterInHands},{j.water.gameObject.activeInHierarchy},{j.WaterLeft},{center.x:F6},{center.y:F6},{center.z:F6},{across},{excursion:F6},{near},{front:F5},{wet}\n"));
        }

        // Read the final pose, after the arm rig and the mallet have both moved.
        // The wooden core tapers from 26 to 21 mm over the length of the handle.
        static void HammerContact(FarmWatch w,string path)
        {
            var shaft=w.mallet;
            var rig=w.J.liveHands;
            var skin=rig.skin;
            var posed=new Mesh();
            try{
                skin.BakeMesh(posed);
                // BakeMesh has included the hierarchy scale. Only apply the pose.
                var inv=shaft.worldToLocalMatrix*Matrix4x4.TRS(skin.transform.position,skin.transform.rotation,Vector3.one);
                float nearest=1;
                int inside=0,wrap=0,touch=0,band=0;
                foreach(Vector3 v in posed.vertices){
                    Vector3 p=inv.MultiplyPoint3x4(v);
                    if(Mathf.Abs(p.y)>.067f)continue;
                    float radius=Mathf.Sqrt(p.x*p.x+p.z*p.z);
                    if(radius>.080f)continue;
                    band++;
                    nearest=Mathf.Min(nearest,radius);
                    if(radius<.026f-.005f*Mathf.InverseLerp(-.132f,.354f,p.y))inside++;
                    if(radius<.0335f)wrap++;
                    if(radius>=.031f && radius<.035f)touch++;
                }
                if(band<100)throw new InvalidOperationException("Cannot locate grip on baked hands");
                string dir=Path.GetDirectoryName(path);
                string shot=Path.GetFileName(path);
                const string csv="shot,phase,blows,padGap,minSkinRadius,core,wrapping,contact,samples\n";
                string details=FormattableString.Invariant($"{shot},{w.BlowPhase:F4},{w.Blows},{rig.ContactGap(shaft,.0335f):F5},{nearest:F5},{inside},{wrap},{touch},{band}\n");
                string data=Path.Combine(dir,"hammer.csv");
                if(!File.Exists(data))File.WriteAllText(data,csv);
                File.AppendAllText(data,details);
                var text=new StringBuilder("finger,point,x,y,z,radius\n");
                var all=skin.bones;
                foreach(string name in new[]{"f_index","f_middle","f_ring","f_pinky","thumb"}){
                    for(int i=0;i<4;i++){
                        Transform b=Array.Find(all,t=>t && t.name==name+".0"+Mathf.Min(3,i+1)+".R");
                        if(!b)continue;
                        if(i==3)b=b.GetChild(0);
                        var v=shaft.InverseTransformPoint(b.position);
                        text.AppendLine(FormattableString.Invariant($"{name},{i},{v.x:F6},{v.y:F6},{v.z:F6},{Mathf.Sqrt(v.x*v.x+v.z*v.z):F6}"));
                    }
                }
                File.WriteAllText(path+"-grip.csv",text.ToString());
            }finally{Destroy(posed);}
        }

        // Pixel bounds from the rendered HUD, not the unscaled editor Game view.
        static void MeasureLabels(FarmWatch w,Canvas ui,Camera cam,StringBuilder log)
        {
            if(!w.State.Round || !w.State.Dark)return;
            var marks=new System.Collections.Generic.List<Rect>();
            var heads=new System.Collections.Generic.List<Rect>();
            int alive=0,pairs=0,blocked=0,off=0;
            int width=cam.pixelWidth,height=cam.pixelHeight;
            foreach(var e in w.Enemies){
                if(!e || e.Dead || !e.gameObject.activeInHierarchy)continue;
                alive++;
                var draw=e.head.GetComponent<MeshRenderer>();
                Vector3 mid=draw?draw.bounds.center:e.head.position;
                var v=cam.WorldToScreenPoint(mid);
                if(v.z<.02f)continue;
                Vector3 r=draw?draw.bounds.extents:Vector3.one*.16f;
                float half=Mathf.Max(r.x,r.z)*.8f;
                var hi=cam.WorldToScreenPoint(mid+cam.transform.up*(r.y*.86f)+cam.transform.right*half);
                var box=Rect.MinMaxRect(2*v.x-hi.x,2*v.y-hi.y,hi.x,hi.y);
                heads.Add(box);
                log.AppendLine($"head {e.role.title} {box} {r:F3}");
            }
            Vector3[] corners=new Vector3[4];
            foreach(var label in ui.GetComponentsInChildren<Text>()){
                if(label.transform.parent.name!="Raid bearing")continue;
                var rect=(RectTransform)label.transform.parent;
                rect.GetWorldCorners(corners);
                var a=cam.WorldToScreenPoint(corners[0]);var b=cam.WorldToScreenPoint(corners[2]);
                var bounds=Rect.MinMaxRect(a.x,a.y,b.x,b.y);
                if(a.x<-.1f || b.x>width+.1f || a.y<-.1f || b.y>height+.1f)off++;
                foreach(var old in marks)if(old.Overlaps(bounds))pairs++;
                foreach(var head in heads)if(head.Overlaps(bounds))blocked++;
                marks.Add(bounds);
                log.AppendLine($"tag {label.text} {bounds} glyphs {label.preferredWidth:F1}/{label.rectTransform.rect.width:F1}");
            }
            log.AppendLine($"labels={marks.Count} living={alive} overlap={pairs} face={blocked} edge={off}");
        }

        // Same instant, three views. First draw the real frame. A false colour
        // identifies visible body pixels, then the uncovered ground is measured.
        // The comparison cannot include pixels hidden by plants, hands or the HUD.
        // Render the same HUD without type, then with black and white type.
        // Restrict measurements to ink, excluding anti-aliased edges and shadow.
        static void HintContrast(Canvas ui,Camera cam,string path,Texture2D buffer,Action draw)
        {
            string shot=Path.GetFileName(path);
            if(shot is not ("bank" or "shore" or "carry" or "pour" or "stickReady" or "stickSoil2" or "hoeReady" or "hoeSoil1" or
                "axeHit" or "pikeReady" or "wolf8" or "raider8" or "mass10" or "mass28" or "mass62" or "small10" or "small28" or "small62"))return;
            var items=new System.Collections.Generic.List<(Text copy,Color color,Image plate,RectInt area)>();
            int width=buffer.width,height=buffer.height;
            var corners=new Vector3[4];
            foreach(var copy in ui.GetComponentsInChildren<Text>()){
                if(!copy.transform.parent || copy.text.Length==0 || copy.transform.parent.name is not ("Action" or "Fall bearing" or "Guard"))continue;
                var plate=copy.transform.parent.GetComponent<Image>();
                if(!plate)continue;
                plate.rectTransform.GetWorldCorners(corners);
                var a=cam.WorldToScreenPoint(corners[0]);var b=cam.WorldToScreenPoint(corners[2]);
                int x=Mathf.Clamp(Mathf.FloorToInt(a.x),0,width),y=Mathf.Clamp(Mathf.FloorToInt(a.y),0,height);
                var area=new RectInt(x,y,Mathf.Clamp(Mathf.CeilToInt(b.x),x,width)-x,Mathf.Clamp(Mathf.CeilToInt(b.y),y,height)-y);
                items.Add((copy,copy.color,plate,area));
            }
            if(items.Count==0)return;
            var full=buffer.GetPixels32();
            var linear=new float[256];
            for(int i=0;i<256;i++)linear[i]=Mathf.GammaToLinearSpace(i/255f);
            float Y(Color32 c)=>.2126f*linear[c.r]+.7152f*linear[c.g]+.0722f*linear[c.b];
            Color32[] Isolate(Color color){
                foreach(var e in items)e.copy.color=color;
                Canvas.ForceUpdateCanvases();draw();return buffer.GetPixels32();
            }
            string file=Path.Combine(Path.GetDirectoryName(path),"type.csv");
            var log=new StringBuilder();
            if(!File.Exists(file))log.AppendLine("shot,pixels,plate,span,alpha,font,characters,width,available,points,below45,below3,minRatio,meanRatio");
            try{
                var backdrop=Isolate(Color.clear);var black=Isolate(Color.black);var white=Isolate(Color.white);
                foreach(var (copy,color,plate,area) in items){
                    int total=0,miss=0,low=0;
                    float sum=0,worst=100;
                    for(int y=area.yMin;y<area.yMax;y++)for(int x=area.xMin;x<area.xMax;x++){
                        int index=y*width+x;
                        if(Y(white[index])-Y(black[index])<.78f)continue;
                        float ratio=(Y(full[index])+.05f)/(Y(backdrop[index])+.05f);
                        total++;sum+=ratio;worst=Mathf.Min(worst,ratio);
                        if(ratio<4.5f)miss++;
                        if(ratio<3f)low++;
                    }
                    log.AppendLine(FormattableString.Invariant($"{shot},{width},{plate.name},{area.width*area.height},{plate.color.a:F3},{copy.fontSize},{copy.text.Length},{copy.preferredWidth:F2},{plate.rectTransform.rect.width:F2},{total},{miss},{low},{worst:F3},{sum/Mathf.Max(total,1):F3}"));
                }
                File.AppendAllText(file,log.ToString());
            }finally{
                foreach(var e in items)e.copy.color=e.color;
                Canvas.ForceUpdateCanvases();
                buffer.SetPixels32(full);buffer.Apply(false);
            }
        }

        static void LeafCoverage(FarmWatch w,string path,Texture2D photo,System.Action draw)
        {
            string name=Path.GetFileName(path);
            if(name is not ("yardSun" or "canopySun" or "creekSun" or "yardDusk" or "canopyDusk" or "creekDusk"))return;
            var visible=photo.GetPixels32();
            var list=new System.Collections.Generic.List<(Renderer part,ShadowCastingMode old)>();
            try{
                for(int i=0;i<6;i++){
                    var r=w.J.grove[i].crown.Find("Olive sprays "+i).GetComponent<MeshRenderer>();
                    list.Add((r,r.shadowCastingMode));
                    r.shadowCastingMode=ShadowCastingMode.ShadowsOnly;
                }
                draw();
                var sky=photo.GetPixels32();
                int count=0,dark=0,high=0,edges=0;
                bool previous=false;
                double value=0,second=0;
                for(int i=0;i<sky.Length;i++){
                    var c=visible[i];var b=sky[i];
                    bool covered=Math.Abs(c.r-b.r)+Math.Abs(c.g-b.g)+Math.Abs(c.b-b.b)>12;
                    if(covered!=previous && i%photo.width!=0)edges++;
                    previous=covered;
                    if(!covered)continue;
                    count++;
                    int y=(54*c.r+183*c.g+19*c.b+128)>>8;
                    if(y<36)dark++;
                    if(y>180)high++;
                    value+=y;second+=y*y;
                }
                if(count<500)throw new InvalidOperationException("No crown "+name);
                var mean=value/count;
                string file=Path.Combine(Path.GetDirectoryName(path),"leaves.csv");
                if(!File.Exists(file))File.WriteAllText(file,"shot,area,changes,luma,spread,deep,high\n");
                File.AppendAllText(file,FormattableString.Invariant($"{name},{count},{edges},{mean:F3},{Math.Sqrt(second/count-mean*mean):F3},{dark},{high}\n"));
            }finally{
                foreach(var item in list)item.part.shadowCastingMode=item.old;
            }
        }

        static void NightContrast(FarmWatch w,string path,Texture2D photo,System.Action draw)
        {
            string name=Path.GetFileName(path);
            if(!w.State.Dark || !(name.StartsWith("front") || name.StartsWith("side") ||
                name is "wolf1" or "wolf8" or "wolf16" or "wolf24" or "raider1" or "raider8" or "raider16" or "raider24"))return;
            // Fog can completely hide the marker at a distance. Keep the picture
            // and the empty lane unmodified. Only the separate coverage pass
            // uses flat magenta, with ordinary depth testing through foliage.
            bool measureWeather=name.StartsWith("frontMist") || name.StartsWith("frontClear");
            Material marker=null;
            var parts=new System.Collections.Generic.List<(MeshRenderer part,MaterialPropertyBlock old,Material surface)>();
            var dye=Shader.PropertyToID("_RaidDye");
            var screen=photo.GetPixels32();
            var pad=GameObject.Find("Foot contact")?.GetComponent<MeshRenderer>();
            Color32[] unshaded=screen;
            try{
                if(pad && pad.enabled){
                    pad.forceRenderingOff=true;
                    draw();
                    unshaded=photo.GetPixels32();
                    pad.forceRenderingOff=false;
                }
                if(measureWeather){
                    marker=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    marker.SetColor("_BaseColor",Color.magenta);
                }
                foreach(var foe in w.Enemies){
                    if(!foe || foe.Dead || !foe.gameObject.activeInHierarchy)continue;
                    foreach(var r in foe.GetComponentsInChildren<MeshRenderer>()){
                        if(!r.enabled || r.forceRenderingOff || !r.sharedMaterial || !r.sharedMaterial.HasProperty(dye))continue;
                        var saved=new MaterialPropertyBlock();r.GetPropertyBlock(saved);
                        parts.Add((r,saved,r.sharedMaterial));
                        if(marker){r.sharedMaterial=marker;r.SetPropertyBlock(null);continue;}
                        var guide=new MaterialPropertyBlock();
                        guide.SetVector(dye,new Vector4(40,0,40,1));
                        r.SetPropertyBlock(guide);
                    }
                }
                draw();
                var colour=photo.GetPixels32();
                foreach(var item in parts)item.part.forceRenderingOff=true;
                if(pad)pad.forceRenderingOff=true;
                draw();
                var bare=photo.GetPixels32();
                int width=photo.width,height=photo.height;
                var body=new bool[screen.Length];
                int low=height,high=0;
                for(int i=0;i<body.Length;i++){
                    Color32 c=colour[i],b=bare[i];
                    if(c.r+c.b-c.g*2<80 || c.r+c.b-b.r-b.b<40)continue;
                    body[i]=true;
                    int y=i/width;
                    if(y<low)low=y;
                    if(y>high)high=y;
                }
                void Compare(Color32[] frame,string table){
                    int Y(Color32 p)=>(54*p.r+183*p.g+19*p.b+128)>>8;
                    int n=0,edge=0,weak=0,limb=0,pale=0,bright=0;
                    double ground=0,subject=0,contrast=0,outline=0,feet=0;
                    for(int i=width+1;i<body.Length-width-1;i++){
                        if(!body[i])continue;
                        int a=Y(frame[i]),b=Y(bare[i]);
                        int gap=Math.Abs(a-b);
                        n++;subject+=a;ground+=b;contrast+=gap;
                        if(gap<12)weak++;
                        if(a>190)bright++;
                        if(!body[i-1] || !body[i+1] || !body[i-width] || !body[i+width]){
                            edge++;outline+=gap;
                        }
                        if(i/width<low+(high-low)*.35f){
                            limb++;feet+=gap;
                            if(gap<12)pale++;
                        }
                    }
                    if(n<120 || edge<12 || limb<12)throw new InvalidOperationException("Incomplete mask "+name+"/"+n);
                    string file=Path.Combine(Path.GetDirectoryName(path),table);
                    if(!File.Exists(file))File.WriteAllText(file,"shot,pixels,ground,luma,contrast,below12,over190,edge,margin,lower,lowerGap,lowerWeak\n");
                    File.AppendAllText(file,FormattableString.Invariant($"{name},{n},{ground/n:F3},{subject/n:F3},{contrast/n:F3},{weak},{bright},{edge},{outline/edge:F3},{limb},{feet/limb:F3},{pale}\n"));
                }
                // The first narrow band of visible ground below each foot.
                // Also measure changes away from the feet, to catch projection on walls.
                int grey(Color32 c)=>(54*c.r+183*c.g+19*c.b+128)>>8;
                void Ground(Color32[] layer,string table){
                    int band=0,under=0,shaded=0,sum=0,peak=0,changed=0,far=0,sideways=0;
                    int depth=Mathf.Clamp((high-low)/25,3,16);
                    int left=width,right=0;
                    for(int x=0;x<width;x++){
                        int y=low;
                        while(y<=high && !body[y*width+x])y++;
                        if(y>high)continue;
                        left=Math.Min(left,x);right=Math.Max(right,x);
                        if(y>low+(high-low)*.10f || y<depth)continue;
                        for(int i=1;i<=depth;i++){
                            int at=(y-i)*width+x;
                            int diff=grey(layer[at])-grey(screen[at]);
                            under+=grey(layer[at]);sum+=diff;peak=Math.Max(peak,diff);
                            if(diff>=6)shaded++;
                            band++;
                        }
                    }
                    for(int i=0;i<body.Length;i++){
                        if(body[i] || grey(layer[i])-grey(screen[i])<6)continue;
                        changed++;
                        if(i/width>low+(high-low)*.42f)far++;
                        if(i%width<left-(high-low)*.7f || i%width>right+(high-low)*.7f)sideways++;
                    }
                    string footprint=Path.Combine(Path.GetDirectoryName(path),table);
                    if(!File.Exists(footprint))File.WriteAllText(footprint,"shot,area,source,darkening,dim,peak,changed,high,wide,pixelsHigh,strip\n");
                    File.AppendAllText(footprint,FormattableString.Invariant($"{name},{band},{under},{sum},{shaded},{peak},{changed},{far},{sideways},{high-low},{depth}\n"));
                }
                Ground(bare,"footprint.csv");
                Ground(unshaded,"contact.csv");
                Compare(screen,"contrast.csv");
                // Optional unmodified PNG from the same camera pose. Reuse exactly
                // the same coverage and background for both measurements.
                string folder=Path.GetDirectoryName(path);
                string before=Path.Combine(folder,"Compare",name+".png");
                if(File.Exists(before)){
                    if(!photo.LoadImage(File.ReadAllBytes(before)) || photo.width!=width || photo.height!=height)
                        throw new InvalidOperationException("Mismatched baseline "+before);
                    Compare(photo.GetPixels32(),"compare.csv");
                }
            }finally{
                if(pad)pad.forceRenderingOff=false;
                foreach(var item in parts){
                    if(marker)item.part.sharedMaterial=item.surface;
                    item.part.SetPropertyBlock(item.old.isEmpty?null:item.old);
                    item.part.forceRenderingOff=false;
                }
                if(marker)Destroy(marker);
            }
        }

        public static string Snap(FarmWatch watch,string path,int width=1920)
        {
            var cam=watch.J.Player.Eye;
            var ui=GameObject.Find("Woodland overlay").GetComponent<Canvas>();
            int height=width*9/16;
            var scaler=ui.GetComponent<CanvasScaler>();
            var oldTarget=cam.targetTexture;var original=RenderTexture.active;
            var oldAspect=cam.aspect;var oldMode=ui.renderMode;var oldCamera=ui.worldCamera;
            float oldPlane=ui.planeDistance,oldScale=ui.scaleFactor;
            var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var pic=new Texture2D(width,height,TextureFormat.RGB24,false);
            try{
                cam.targetTexture=rt;cam.aspect=width/(float)height;
                ui.renderMode=RenderMode.ScreenSpaceCamera;ui.worldCamera=cam;ui.planeDistance=cam.nearClipPlane+.004f;
                scaler.enabled=false;ui.scaleFactor=width/1920f;
                Canvas.ForceUpdateCanvases();
                var report=new StringBuilder();
                report.AppendLine("pixels="+width+"x"+height+" canvas="+((RectTransform)ui.transform).rect.size);
                foreach(Text t in ui.GetComponentsInChildren<Text>()){
                    if(t.text.Length==0 || !(t.transform.root==ui.transform))continue;
                    if(!t.transform.parent || !t.transform.parent.name.StartsWith("Pattern") &&
                       t.transform.parent.name!="Workshop" && t.transform.parent.name!="Three contacts")continue;
                    var size=t.rectTransform.rect.size;
                    report.AppendLine($"{t.name} {size} {t.preferredWidth:F1} x {t.preferredHeight:F1}  {t.text}");
                    if(t.preferredWidth>size.x+1 || t.preferredHeight>size.y+1 || size.x<=0 || size.y<=0)
                        report.AppendLine("CLIPPED "+t.name);
                }
                MeasureLabels(watch,ui,cam,report);
                var icon=ui.GetComponentInChildren<BenchIcon>();
                if(watch.Hammering && watch.J.liveHands){
                    float gap=watch.J.liveHands.ContactGap(watch.mallet,.033f);
                    report.AppendLine($"Grip gap (m) {gap:F4}");
                }
                if(icon)report.AppendLine("Icon "+icon.canvasRenderer.cull+" verts="+icon.canvasRenderer.GetMesh()?.vertexCount);
                var request=new RenderPipeline.StandardRequest{destination=rt};
                void Draw(){
                    if(RenderPipeline.SupportsRenderRequest(cam,request))RenderPipeline.SubmitRenderRequest(cam,request);
                    else cam.Render();
                    RenderTexture.active=rt;
                    pic.ReadPixels(new Rect(0,0,width,height),0,0,false);pic.Apply(false);
                }
                Draw();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path+".png",pic.EncodeToPNG());
                File.WriteAllText(path+".txt",report.ToString());
                HintContrast(ui,cam,path,pic,Draw);
                NightContrast(watch,path,pic,Draw);
                LeafCoverage(watch,path,pic,Draw);
                return report.ToString();
            }finally{
                ui.renderMode=oldMode;ui.worldCamera=oldCamera;ui.planeDistance=oldPlane;
                cam.targetTexture=oldTarget;cam.aspect=oldAspect;
                ui.scaleFactor=oldScale;scaler.enabled=true;Canvas.ForceUpdateCanvases();
                RenderTexture.active=original;RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.Destroy(pic);
            }
        }
    }
}
#endif
