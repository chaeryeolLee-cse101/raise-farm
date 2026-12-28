using UnityEngine;
using UnityEngine.UI;
using static RaiseFarm.Forms;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public partial class ForestHud
    {
        UnityEngine.UI.Image workMenu,workSteps;
        UnityEngine.UI.Image[] recipes;
        Text[] itemNames,itemStates;
        Text stationName,nightPlan,workDetails,comparisonLine,needCurrent,needPrevious,traitLeft,traitRight,actionLabel,actionSub,makeKeys;
        Text hitLabel,hitKeys;
        UnityEngine.UI.Image[] malletPips;
        BenchIcon silhouette;
        int lastPattern=-1;
        float selectAt;
        static readonly Color Bark=Ink(0x251f1a),PanelWood=Ink(0x372e24),Ochre=Ink(0xffc477),Linen=Ink(0xf7ecd5),Ash=Ink(0xcbbaa4);
        UnityEngine.UI.Image Board(Transform parent,string name,float x,float y,float width,float height,Color color)
        {
            var rect=Element<UnityEngine.UI.Image>(name,parent,new(x,y),new(width,height));rect.color=color;
            return rect;
        }
        Text Line(Transform parent,string id,float x,float y,float width,int points,Color tint,TextAnchor alignment=TextAnchor.MiddleLeft)
        {
            var copy=Caption(parent,new(x,y),new(width,points*1.75f),tint,points);
            copy.name=id;copy.alignment=alignment;return copy;
        }
        void PrepareWorkshop()
        {
            workMenu=Board(root,"Knapping",0,0,4600,2600,new Color(.023f,.021f,.016f,.63f));
            var card=Board(workMenu.transform,"Workshop",0,0,1368,736,Bark).transform;
            Board(card,"Firelight",0,366,1368,4,Ochre);
            Board(card,"Edge",0,-367,1368,2,Ink(0x77583b));
            Line(card,"Heading",-392,297,470,46,Linen).text="제작대";
            nightPlan=Line(card,"Raid",187,298,868,24,Ochre,TextAnchor.MiddleRight);
            nightPlan.rectTransform.sizeDelta=new(868,84);
            Board(card,"Rule",0,241,1250,2,Ink(0x69523c));
            recipes=new UnityEngine.UI.Image[6];itemNames=new Text[6];itemStates=new Text[6];
            for(int n=0;n<recipes.Length;n++){
                var row=recipes[n]=Board(card,"Pattern "+(n+1),-404,170-n*75,448,65,PanelWood);
                itemNames[n]=Line(row.transform,"Arm", -57,0,272,29,Linen);
                itemStates[n]=Line(row.transform,"Upgrade",141,0,119,22,Ochre,TextAnchor.MiddleRight);
            }
            Board(card,"Binding",-135,-3,2,448,Ink(0x69523c));
            stationName=Line(card,"Weapon",192,175,552,43,Ochre);
            actionSub=Line(card,"Order",498,175,244,24,Linen,TextAnchor.MiddleRight);
            workDetails=Line(card,"Counter",268,107,704,26,Linen);
            comparisonLine=Line(card,"Comparison",268,44,704,25,Ochre);
            needCurrent=Line(card,"Main crop",268,-34,704,25,Linen);
            needPrevious=Line(card,"Old crop",268,-84,704,25,Linen);
            traitLeft=Line(card,"Fast",85,-168,334,23,Ash);
            traitRight=Line(card,"Heavy",444,-168,356,23,Ash,TextAnchor.MiddleRight);
            Plate("Brand",card,new(512,0),new(198,198),Ink(0x473729));
            Plate("Carved ground",card,new(512,0),new(189,189),Ink(0x30251d));
            silhouette=Element<BenchIcon>("Weapon carving",card,new(512,0),new(204,176));
            Board(card,"Foot",0,-259,1250,2,Ink(0x69523c));
            makeKeys=Line(card,"Navigation",-302,-309,650,23,Ash);
            actionLabel=Line(card,"Next",282,-309,688,24,Ochre,TextAnchor.MiddleRight);

            workSteps=Board(root,"Three contacts",0,116,640,145,new Color(.082f,.058f,.037f,.93f));
            Anchor(workSteps,.5f,0);
            hitLabel=Line(workSteps.transform,"Progress",0,37,590,28,Linen,TextAnchor.MiddleCenter);
            malletPips=new UnityEngine.UI.Image[3];
            for(int i=0;i<3;i++)malletPips[i]=Board(workSteps.transform,"Contact",153*(i-1),-1,142,6,PanelWood);
            hitKeys=Line(workSteps.transform,"Controls",0,-37,606,22,Ochre,TextAnchor.MiddleCenter);
        }

        void ShowRoster(string enemies)
        {
            var row="오늘 밤    "+enemies;
            nightPlan.text=row;
            if(nightPlan.preferredWidth<=nightPlan.rectTransform.rect.width)return;
            // Break only between complete names, leaving two balanced lines in the header.
            int middle=row.Length/2,split=-1;
            for(int j=0;j<row.Length;j++)
                if(row[j]=='·' && (split<0 || Abs(j-middle)<Abs(split-middle)))split=j;
            if(split>=0)nightPlan.text=row.Substring(0,split).TrimEnd()+"\n"+row.Substring(split+1).TrimStart();
        }

        bool DrawBench(FarmWatch w)
        {
            if(!w.AtBench){
                if(workMenu && workMenu.gameObject.activeSelf)workMenu.gameObject.SetActive(false);
                if(workSteps && workSteps.gameObject.activeSelf)workSteps.gameObject.SetActive(false);
                lastPattern=-1;return false;
            }
            if(!workMenu)PrepareWorkshop();
            bool choosing=w.Bench==FarmWatch.BenchMode.Menu;
            workMenu.gameObject.SetActive(choosing);workSteps.gameObject.SetActive(!choosing);
            bool pad=FarmInput.UsingPad;
            var s=w.State;var box=s.Goods;int id=w.Pattern;var g=box.Tool(id);var order=w.Offer;
            string verb=order.Making?"만들기":"강화";
            if(!choosing){
                bool inspecting=w.Bench==FarmWatch.BenchMode.Inspect;
                hitLabel.text=w.Away?"잠시 멈춤":inspecting?g.label+"  +"+box.Grade(id)+"    완성":g.label+"    두드리기    "+w.Blows+" / 3";
                hitKeys.text=w.Away?"화면을 클릭해 계속하세요":inspecting?"손에 들었어요":w.Blows==3?"완성한 무기를 확인하세요":
                    (pad?"RT   두드리기       B   취소":"왼쪽 클릭   두드리기       Esc   취소")+(s.Due?"      밤 대기 중":"");
                for(int i=0;i<3;i++)malletPips[i].color=i<w.Blows?Ochre:i==w.Blows?Color.Lerp(Ash,Ochre,w.BlowPhase):PanelWood;
                return true;
            }
            if(lastPattern<0)ShowRoster(w.BenchRaid);
            if(id!=lastPattern){selectAt=Time.unscaledTime;lastPattern=id;silhouette.Draw(g.kind);}
            float pulse=SmoothStep(0,1,(Time.unscaledTime-selectAt)/.14f);
            int items=Min(recipes.Length,(s.AgeIndex+1)*Workshop.Slots);
            for(int n=0;n<recipes.Length;n++){
                recipes[n].gameObject.SetActive(n<items);
                if(n>=items)continue;
                bool selected=n==id;
                recipes[n].rectTransform.anchoredPosition=new(-404+(selected?6*pulse:0),items==3?127-n*127:178-n*73);
                recipes[n].rectTransform.sizeDelta=new(448,items==3?110:63);
                recipes[n].color=selected?Ink(0x70451f):PanelWood;
                int level=box.Grade(n);
                itemNames[n].text=(selected?"▶   ":"      ")+box.Tool(n).label;
                itemNames[n].color=selected?Ochre:Linen;
                itemStates[n].text=level<0?"미제작":level==box.MaxGrade(n)?"최대  +"+level:"보유  +"+level;
                itemStates[n].color=level>=0?Moss:Ash;
            }
            stationName.text=g.label;
            actionSub.text=order.Making?"새 무기":order.cost==0?"최대 강화":"+"+order.grade+"   →   +"+(order.grade+1);
            workDetails.text=g.counter;
            var passive=1+Max(0,order.grade+(order.cost>0?1:0))*w.data.improvement;
            var effect=g.kind==ActionKind.Shield?"방어 "+CeilToInt(g.guardHits*passive)+"회":
                g.Utility?(g.kind==ActionKind.Torch?"쫓기 ":"폭발 ")+(g.effectiveRadius*passive).ToString("0.0")+" m":"공격력 "+box.PreviewPower(order);
            comparisonLine.text="현재 "+box.Held.label+"  "+box.Power(box.Selected)+"    →    "+effect;
            void Cost(Text label,int crop,int price){
                if(price<=0){label.text="";return;}
                int have=box.Amount(crop);
                label.text=w.data.crops[crop].name+"     필요 "+price+"    보유 "+have+(have<price?"    "+(price-have)+" 부족":"");
                label.color=have<price?Cinder:Moss;
            }
            Cost(needCurrent,order.Crop,order.cost);Cost(needPrevious,order.Crop-1,order.olderCost);
            bool trait=box.NeedsTrait(id);
            traitLeft.text=trait?"←  빠르게    간격 −15%":box.Trait(id)==WeaponTrait.Swift?"빠르게    공격 간격 −15%":
                box.Trait(id)==WeaponTrait.Weight?"묵직하게    피해 +20%":g.Utility?"강화하면 효과가 커져요.":"+3에서 성격 선택";
            traitRight.text=trait?"묵직하게    피해 +20%   →":order.Making?(id%3+3)+"번 칸에 장착":"강화    "+order.grade+" / "+box.MaxGrade(id);
            traitLeft.color=w.Approach==WeaponTrait.Swift?Ochre:Ash;
            traitRight.color=w.Approach==WeaponTrait.Weight?Ochre:Ash;
            makeKeys.text=(pad?"방향 패드    무기 선택       B    닫기":"↑ ↓    무기 선택       Esc    닫기")+"         시간 멈춤";
            actionLabel.text=!string.IsNullOrEmpty(w.WorkshopNote)?w.WorkshopNote:order.cost==0?"끝까지 강화했어요":
                !box.Affordable(order)?"재료가 부족해요":trait && w.Approach==WeaponTrait.Plain?"좌우로 성격을 고르세요":
                (pad?"A":"Enter")+"    "+verb+"      ·      세 번 두드리면 작물 사용";
            return true;
        }
    }
}
