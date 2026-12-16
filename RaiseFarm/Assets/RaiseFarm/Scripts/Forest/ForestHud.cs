using UnityEngine;
using UnityEngine.UI;
using static RaiseFarm.Forms;

namespace RaiseFarm.Forest
{
    [DefaultExecutionOrder(80)]
    public class ForestHud : MonoBehaviour
    {
        AxeLesson game;
        Text task,land,hint,heading,direction;
        Image prompt,dot,goal,progress,sign;
        Font font; Sprite rounded; Transform root;
        static readonly Color Milk=Ink(0xfff3d8), Amber=Ink(0xffce79);
        static readonly Color Fern=new(.046f,.076f,.064f,.84f);
        void Start()
        {
            game=GetComponent<AxeLesson>();
            font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic Bold","Malgun Gothic","맑은 고딕","Noto Sans CJK KR"},32);
            var go=new GameObject("Woodland overlay",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            go.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new(1920,1080); scaler.matchWidthOrHeight=.6f;
            root=go.transform;
            var disk=new Texture2D(64,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<64;i++) for(int j=0;j<64;j++)
                disk.SetPixel(i,j,new Color(1,1,1,Mathf.Clamp01(31.7f-Vector2.Distance(new(i,j),new(31.5f,31.5f)))));
            disk.Apply();
            rounded=Sprite.Create(disk,new(0,0,64,64),new(.5f,.5f),100,0,SpriteMeshType.FullRect,new(31,31,31,31));

            var box=Plate("Plan",root,new(244,-74),new(404,72),Fern);
            Anchor(box,0,1);
            task=Caption(box.transform,new(0,6),new(396,44),Milk,25);
            progress=Plate("Cuts",box.transform,new(-150,-22),new(1,4),Amber);
            progress.rectTransform.pivot=new(0,.5f);
            var acres=Plate("Clearing",root,new(-139,-74),new(198,62),Fern);
            Anchor(acres,1,1);
            land=Caption(acres.transform,new(0,1),new(192,52),Amber,26);
            Plate("Aim border",root,Vector2.zero,new(13,13),Fern);
            dot=Plate("Aim",root,Vector2.zero,new(8,8),Milk);
            prompt=Plate("Action",root,new(0,110),new(380,62),Fern);
            Anchor(prompt,.5f,0);
            hint=Caption(prompt.transform,new(0,1),new(1010,57),Milk,27);
            sign=Plate("Fall bearing",root,new(0,181),new(304,45),Fern);
            Anchor(sign,.5f,0);
            direction=Caption(sign.transform,Vector2.zero,new(300,45),Amber,23);
            goal=Plate("Objective",root,Vector2.zero,new(34,34),Fern);
            heading=Caption(goal.transform,Vector2.zero,new(75,47),Amber,27);
        }
        void Anchor(Image i,float x,float y)=>i.rectTransform.anchorMax=i.rectTransform.anchorMin=new Vector2(x,y);
        T Element<T>(string id,Transform parent,Vector2 offset,Vector2 size) where T:Graphic
        {
            var go=new GameObject(id,typeof(RectTransform));
            go.transform.SetParent(parent,false);
            var g=go.AddComponent<T>();
            g.raycastTarget=false;
            g.rectTransform.sizeDelta=size; g.rectTransform.anchoredPosition=offset;
            return g;
        }
        Image Plate(string id,Transform parent,Vector2 offset,Vector2 size,Color color)
        {
            var image=Element<Image>(id,parent,offset,size);
            image.sprite=rounded; image.type=Image.Type.Sliced; image.color=color;
            return image;
        }
        Text Caption(Transform parent,Vector2 offset,Vector2 size,Color color,int pt)
        {
            var text=Element<Text>("Caption",parent,offset,size);
            text.font=font; text.fontSize=pt; text.color=color;
            text.alignment=TextAnchor.MiddleCenter;
            return text;
        }

        string Message()
        {
            if(game.Grip.Held) return "E  내려놓기     왼쪽 클릭  던지기";
            if(game.Grip.Target) return game.Grip.Target.Type==Kind.Log?"E  통나무 들기":"E  나뭇가지 들기";
            if(game.TooLarge) return "이 큰 나무는 더 좋은 도끼가 필요해.";
            if(game.State.Open)
            {
                if(game.Elapsed<5) return "빛이 드네. 여기에도 심을 수 있겠어.";
                if(game.Elapsed<10 && game.Hints) return "통나무나 가지를 보고 E를 눌러 보세요.";
                if(game.HintUntil>Time.time) return "그루터기 옆에 땅이 한 칸 생겼어요.  E  통나무 들기";
                return "";
            }
            if(game.State.Fell) return "나무가 넘어간다!";
            if(game.HintUntil>Time.time || game.Elapsed>30)
                return "WASD로 다가가 줄기를 보고 왼쪽 버튼을 누르세요.";
            if(!game.Hints) return "";
            if(!game.InReach) return "WASD  빛나는 나무로 다가가기     H  도움말";
            if(!game.Aimed) return "줄기를 바라보세요";
            return "왼쪽 클릭  한 번 찍기     길게 눌러 계속 베기";
        }
        int lastCount=-1;
        void LateUpdate()
        {
            bool done=game.State.Open;
            bool strong=game.Hints || game.HintUntil>Time.time;
            bool preview=strong && !game.State.Fell && game.Aimed && game.InReach;
            sign.gameObject.SetActive(preview);
            if(preview)
            {
                Vector3 dir=game.transform.InverseTransformDirection(game.Direction);
                direction.text=dir.z<-.7f?"↓  내 쪽으로 넘어져요":dir.z>.7f?"↑  앞쪽으로 넘어져요":
                    dir.x<0?"←  왼쪽으로 넘어져요":"→  오른쪽으로 넘어져요";
            }
            string info=Message();
            if(hint.text!=info){ hint.text=info;prompt.rectTransform.sizeDelta=new(hint.preferredWidth+61,62); }
            prompt.gameObject.SetActive(info.Length!=0);
            land.text=done?"내 땅  4칸":"내 땅  3칸";
            if(done || lastCount!=game.State.Cuts) task.text=done?"첫 나무를 베었어요   +1칸":$"첫 나무 베기     {game.State.Cuts} / {game.tool.cuts}";
            lastCount=game.State.Cuts;
            progress.rectTransform.sizeDelta=new(300f*game.State.Cuts/game.tool.cuts,5);
            dot.color=game.Aimed&&game.InReach?Amber:Milk;
            bool show=strong && ((!game.State.Fell && (!game.Aimed || !game.InReach)) || (done && game.Elapsed>1.26f && game.Elapsed<6.5f));
            goal.gameObject.SetActive(show);
            if(!show) return;
            var cam=game.Player.Eye;
            Vector3 q=cam.WorldToViewportPoint(game.tree.Hinge+Vector3.up*.74f);
            if(done)
            {
                q=cam.WorldToViewportPoint(game.PlotPoint+Vector3.up*.155f);
                if(q.z<0 || q.x<.03f || q.x>.97f || q.y<.14f || q.y>.94f)
                {
                    goal.gameObject.SetActive(false);return;
                }
            }
            bool side=q.z<0 || q.x<.04f || q.x>.96f;
            bool left=Vector3.Dot(cam.transform.right,game.tree.Hinge-cam.transform.position)<0;
            heading.text=done?"+1":side?(left?"◀":"▶"):"◆";
            goal.rectTransform.anchorMin=goal.rectTransform.anchorMax=new(side?(left?.04f:.96f):q.x,side?.5f:Mathf.Clamp(q.y,.15f,.8f));
            goal.rectTransform.localScale=Vector3.one*((done?1.52f:1f)+.095f*Mathf.Sin(Time.time*3));
        }
    }
}