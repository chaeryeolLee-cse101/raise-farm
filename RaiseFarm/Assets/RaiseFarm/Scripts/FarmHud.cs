using UnityEngine;
using UnityEngine.UI;
using static RaiseFarm.Forms;

namespace RaiseFarm
{
    // A passive overlay. All input belongs to the first-person controls.
    [DefaultExecutionOrder(60)]
    public sealed class FarmHud : MonoBehaviour
    {
        Garden garden;
        Grip grip;
        Text label,action,key;
        Image prompt,center,shortcut;
        Font font;
        Sprite rounded;
        Transform root;
        static readonly Color Milk=Ink(0xfff6db), Amber=Ink(0xffcd65);
        static readonly Color Fern=new(.074f,.174f,.156f,.91f);

        void Start()
        {
            garden=GetComponent<Garden>(); grip=GetComponent<Grip>();
            font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic Bold","Malgun Gothic","맑은 고딕","Noto Sans CJK KR"},32);
            var go=new GameObject("Farm overlay",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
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
            Plate("Aim border",root,Vector2.zero,new(16,16),Fern);
            center=Plate("Aim",root,Vector2.zero,new(10,10),Milk);
            prompt=Plate("Available",root,new(0,151),new(240,58),Fern);
            prompt.rectTransform.anchorMin=prompt.rectTransform.anchorMax=new Vector2(.5f,0);
            action=Caption(prompt.transform,new(0,1),new(510,54),Milk,28);
            var badge=Plate("In hand",root,new(0,72),new(200,64),Fern);
            badge.rectTransform.anchorMin=badge.rectTransform.anchorMax=new Vector2(.5f,0);
            shortcut=Plate("Shortcut",badge.transform,new(-66,0),new(44,44),Amber);
            key=Caption(shortcut.transform,new(0,1),new(44,44),Fern,24);
            label=Caption(badge.transform,new(21,1),new(142,54),Milk,28);
        }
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
        static string NameOf(Kind k)=>k switch { Kind.Crate=>"상자", Kind.Bucket=>"양동이", _=>"순무" };
        string Hint()
        {
            if(grip.Held) return "E  내려놓기     왼쪽 클릭  던지기";
            if(grip.Target) return grip.Target.Type switch
            {
                Kind.Crate=>"E  상자 들기", Kind.Bucket=>"E  양동이 들기", _=>"E  순무 들기"
            };
            if(garden.Busy || garden.Aim==null) return "";
            if(garden.Ripe) return "E  순무 뽑기";
            return garden.Aim.plot.State switch
            {
                Soil.Bare => garden.Current==Tool.Hoe?"왼쪽 클릭  밭 갈기":"1  괭이 꺼내기",
                Soil.Furrow => garden.Current==Tool.Seed?"왼쪽 클릭  씨앗 심기":"2  씨앗 꺼내기",
                Soil.Seeded => garden.Current==Tool.Water?"왼쪽 클릭  물 주기":"3  물뿌리개 꺼내기",
                _=>""
            };
        }
        void LateUpdate()
        {
            var tool=garden.Current;
            label.text=grip.Held?NameOf(grip.Held.Type):tool switch {Tool.Hoe=>"괭이",Tool.Seed=>"순무 씨앗",_=>"물뿌리개"};
            if(shortcut.gameObject.activeSelf==(bool)grip.Held) shortcut.gameObject.SetActive(!grip.Held);
            label.rectTransform.anchoredPosition=new(grip.Held?0:21,1);
            key.text=tool==Tool.Hoe?"1":tool==Tool.Seed?"2":"3";
            string hint=Hint();
            center.color=hint.Length==0?Milk:Amber;
            if(action.text!=hint)
            {
                action.text=hint;
                prompt.rectTransform.sizeDelta=new(action.preferredWidth+54,58);
            }
            if(prompt.gameObject.activeSelf!=(hint.Length!=0)) prompt.gameObject.SetActive(hint.Length!=0);
        }
    }
}