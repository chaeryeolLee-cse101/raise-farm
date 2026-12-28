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
        void Update()
        {
            foreach(var item in shots){
                try{
                    string result=Snap(item.watch,item.path,item.size);
                    if(result.Contains("CLIPPED"))Error=item.path+" UI clipped";
                }catch(Exception e){Error=e.ToString();}
            }
            shots.Clear();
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
                var icon=ui.GetComponentInChildren<BenchIcon>();
                if(watch.Hammering && watch.J.liveHands){
                    float gap=watch.J.liveHands.ContactGap(watch.mallet,.033f);
                    report.AppendLine($"Grip gap (m) {gap:F4}");
                }
                if(icon)report.AppendLine("Icon "+icon.canvasRenderer.cull+" verts="+icon.canvasRenderer.GetMesh()?.vertexCount);
                var request=new RenderPipeline.StandardRequest{destination=rt};
                if(RenderPipeline.SupportsRenderRequest(cam,request))RenderPipeline.SubmitRenderRequest(cam,request);
                else cam.Render();
                RenderTexture.active=rt;
                pic.ReadPixels(new Rect(0,0,width,height),0,0,false);pic.Apply(false);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path+".png",pic.EncodeToPNG());
                File.WriteAllText(path+".txt",report.ToString());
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
