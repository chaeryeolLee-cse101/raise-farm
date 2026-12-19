using UnityEngine;
using UnityEngine.UI;
using static RaiseFarm.Forms;

namespace RaiseFarm.Forest
{
    [DefaultExecutionOrder(80)]
    public partial class ForestHud : MonoBehaviour
    {
        AxeLesson game;
        Journey path;
        Image night,border;
        Text comparison,recipe,task,land,hint,heading,direction;
        Image prompt,dot,goal,progress,sign;
        Font font; Sprite rounded; Transform root;
        static readonly Color Milk=Ink(0xfff3d8), Amber=Ink(0xffce79);
        static readonly Color Fern=new(.026f,.040f,.035f,.56f);
        void Start()
        {
            game=GetComponent<AxeLesson>();path=GetComponent<Journey>();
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

            var box=Plate("Plan",root,new(265,-59),new(452,59),Fern);
            Anchor(box,0,1);
            task=Caption(box.transform,new(0,4),new(452,44),Milk,23);
            progress=Plate("Cuts",box.transform,new(-190,-20),new(1,4),Amber);
            progress.rectTransform.pivot=new(0,.5f);
            var panel=Plate("Before and after",root,new(0,-77),new(632,58),Fern);
            Anchor(panel,.5f,1);comparison=Caption(panel.transform,Vector2.zero,new(620,58),Amber,25);
            var supplies=Plate("Materials",root,new(0,-77),new(581,50),Fern);
            Anchor(supplies,.5f,1);recipe=Caption(supplies.transform,Vector2.zero,new(570,49),Milk,23);
            var acres=Plate("Clearing",root,new(-212,-59),new(361,54),Fern);
            Anchor(acres,1,1);
            land=Caption(acres.transform,new(0,1),new(364,52),Amber,23);
            border=Plate("Aim border",root,Vector2.zero,new(13,13),Fern);
            dot=Plate("Aim",root,Vector2.zero,new(8,8),Milk);
            prompt=Plate("Action",root,new(0,79),new(380,55),Fern);
            Anchor(prompt,.5f,0);
            hint=Caption(prompt.transform,new(0,1),new(1010,55),Milk,24);
            sign=Plate("Fall bearing",root,new(0,142),new(766,51),Fern);
            Anchor(sign,.5f,0);
            direction=Caption(sign.transform,Vector2.zero,new(760,50),Amber,23);
            goal=Plate("Objective",root,Vector2.zero,new(34,34),Fern);
            heading=Caption(goal.transform,Vector2.zero,new(75,47),Amber,27);
            CreateJournal();
            night=Element<Image>("Daybreak",root,Vector2.zero,new(6000,4000));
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
            var shadow=text.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color(0,0,0,.83f);
            shadow.effectDistance=new Vector2(1.3f,-1.65f);
            text.alignment=TextAnchor.MiddleCenter;
            return text;
        }

        void OnDestroy()
        {
            if(rounded){Destroy(rounded.texture);Destroy(rounded);}
            if(font)Destroy(font);
        }
        void LateUpdate()
        {
            var j=path;
            if(!j)return;
            if(j.watch){WatchOverlay(j.watch);return;}
            ShowJournal();
            night.color=new Color(.046f,.058f,.06f,j.Dawn);
            night.enabled=j.Dawn>0;
            bool strong=game.Hints || j.Detailed;
            comparison.text=j.Comparison;
            comparison.transform.parent.gameObject.SetActive(j.Ending || j.Task==TaskId.Reveal);
            border.gameObject.SetActive(!j.Ending);
            bool focused=j.contactWeight>.04f;
            dot.gameObject.SetActive(!j.Ending && !focused);
            recipe.text=j.Recipe;recipe.transform.parent.gameObject.SetActive(recipe.text.Length>0);
            string detail=j.ThoughtNow;
            if(j.Detailed && !j.Ending && detail.Length==0)detail="사용 중  "+j.plan.tools[(int)j.Equipped]+"     휠  도구 변경     F1  안내 켜기 / 끄기";
            string info=strong?j.Action:"";
            if(j.Chopping && game.State.Fell) info="";
            if(j.Chopping && !game.State.Fell && game.Aimed && game.InReach)
            {
                Vector3 dir=game.transform.InverseTransformDirection(game.Direction);
                detail=dir.z<-.7f?"↓  내 쪽으로 넘어져요":dir.z>.7f?"↑  앞쪽으로 넘어져요":
                    dir.x<0?"←  왼쪽으로 넘어져요":"→  오른쪽으로 넘어져요";
            }
            if(j.Ending || focused)info="";
            if(focused)detail="";
            if(j.Refill)detail="물이 비었어요. 개울에서 다시 떠 오세요.";
            sign.gameObject.SetActive(detail.Length>0);
            direction.text=detail;
            sign.rectTransform.sizeDelta=new(direction.preferredWidth+62,53);
            if(hint.text!=info){hint.text=info;prompt.rectTransform.sizeDelta=new(hint.preferredWidth+51,56);}
            prompt.gameObject.SetActive(info.Length!=0);
            land.text=j.Status;
            task.text=j.Objective+(j.Goal.amount>1?$"     {j.Done} / {j.Goal.amount}":"");
            float p=j.Chopping?game.State.Cuts/(float)game.tool.cuts:j.Progress;
            progress.rectTransform.sizeDelta=new(380f*p,3);
            dot.color=j.Facing&&j.Near?Amber:Milk;
            bool show=strong && !focused && !(j.Near && j.Facing && j.Progress>0) && j.RevealDirection && !j.Ending && !(j.Chopping && game.State.Fell);
            goal.gameObject.SetActive(show);
            if(!show)return;
            var cam=game.Player.Eye;
            Vector3 q=cam.WorldToViewportPoint(j.Target+Vector3.up*.19f);
            bool side=q.z<0 || q.x<.04f || q.x>.96f;
            bool left=Vector3.Dot(cam.transform.right,j.Target-cam.transform.position)<0;
            heading.text=side?(left?"◀":"▶"):q.y<.14f?"▼":q.y>.84f?"▲":"◆";
            goal.rectTransform.anchorMin=goal.rectTransform.anchorMax=new(side?(left?.04f:.96f):q.x,side?.5f:Mathf.Clamp(q.y,.19f,.83f));
            goal.rectTransform.localScale=Vector3.one*((j.Detailed?1.54f:j.Near?.81f:1.1f)+.11f*Mathf.Sin(Time.time*3));
        }
    }
}
