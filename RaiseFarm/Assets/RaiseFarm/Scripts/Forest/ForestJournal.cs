using UnityEngine;
using UnityEngine.UI;
using static RaiseFarm.Forms;

namespace RaiseFarm.Forest
{
    public partial class ForestHud
    {
        sealed class Card
        {
            public Image paper;
            public Text title;
            public FieldSketch icon;
        }
        readonly Color page=Ink(0xeee0bb), ink=Ink(0x253d31), muted=Ink(0x73613d);
        Image book,notice,badge;
        Text counter,era,noticePart,noticeTitle,headline,purpose,ingredients,method,state,tabKey,bookClose;
        FieldSketch illustration;
        Card[] cards;
        int lastPage=-1;
        bool openLast;

        Text Label(Transform parent,string value,float x,float y,float width,float height,int size,Color tint)
        {
            var t=Caption(parent,new(x,y),new(width,height),tint,size);
            t.text=value;
            t.resizeTextForBestFit=true;
            t.resizeTextMinSize=Mathf.Max(16,size-6);t.resizeTextMaxSize=size;
            return t;
        }
        void CreateJournal()
        {
            badge=Plate("Field journal key",root,new(-187,-147),new(314,52),Fern);
            Anchor(badge,1,1);
            tabKey=Label(badge.transform,"",0,0,304,50,22,Milk);
            notice=Plate("Discovery",root,new(-287,-266),new(509,134),new Color(.064f,.133f,.108f,.96f));
            Anchor(notice,1,1);
            noticePart=Label(notice.transform,"",0,32,480,48,23,Amber);
            noticeTitle=Label(notice.transform,"",0,-19,482,55,31,Milk);

            book=Element<Image>("Recipe journal",root,Vector2.zero,new(5600,3800));
            book.color=new Color(.018f,.036f,.029f,.87f);
            var cover=Plate("Book cover",book.transform,new(0,4),new(1404,866),Ink(0x162d25)).transform;
            var left=Plate("Index",cover,new(-310,0),new(750,836),Ink(0x213f33)).transform;
            var right=Plate("Field page",cover,new(386,0),new(598,836),page).transform;
            Label(left,"제작 수첩",-220,351,238,70,45,Milk);
            counter=Label(left,"",206,348,294,50,25,Amber);
            Plate("Rule",left,new(0,298),new(658,2),new Color(.92f,.79f,.52f,.38f));
            var catalog=path.catalog;
            cards=new Card[catalog.entries.Length];
            for(int i=0;i<cards.Length;i++)
            {
                var panel=Plate("Note "+i,left,Vector2.zero,new(208,140),Fern);
                cards[i]=new Card{
                    paper=panel,
                    title=Label(panel.transform,"",0,-40,194,50,23,Milk),
                    icon=Element<FieldSketch>("Etching",panel.transform,new(0,21),new(78,78))
                };
            }
            bookClose=Label(left,"",0,-364,658,48,23,Milk);
            era=Label(right,"",0,351,505,58,23,muted);
            Plate("Rule",right,new(0,298),new(486,2),Ink(0xbba67a));
            illustration=Element<FieldSketch>("Study",right,new(0,178),new(215,215));
            headline=Label(right,"",0,36,508,78,46,ink);
            purpose=Label(right,"",0,-41,514,75,26,ink);
            ingredients=Label(right,"",0,-129,540,80,23,muted);
            method=Label(right,"",0,-224,500,114,24,ink);
            var ribbon=Plate("Knowledge",right,new(0,-337),new(368,60),Ink(0x305640));
            state=Label(ribbon.transform,"",0,0,355,55,24,Milk);
            book.gameObject.SetActive(false);
        }
        void ShowJournal()
        {
            var j=path;
            var data=j.catalog;
            var found=j.Book;
            int n=found.AvailableCount;
            bookClose.text=FarmInput.UsingPad?"방향 패드    넘기기       B    닫기":FarmInput.Hints("방향키 또는 휠  넘기기       Tab  닫기");
            tabKey.text=FarmInput.Hints("Tab   제작 수첩      ")+found.Count+" / "+n;
            badge.gameObject.SetActive(!j.BookOpen && (game.Hints || j.Detailed || j.Ending));
            float remaining=j.NoticeUntil-Time.time;
            bool pop=remaining>0 && !j.BookOpen;
            notice.gameObject.SetActive(pop);
            if(pop)
            {
                noticePart.text=j.NoticeCaption;
                noticeTitle.text="제작법 발견   "+j.NoticeLine;
                float t=Mathf.Clamp01(Mathf.Min(3.5f-remaining,remaining)*5);
                notice.rectTransform.anchoredPosition=new(-287+590*Mathf.Pow(1-t,3),-266);
            }
            if(openLast!=j.BookOpen)
            {
                openLast=j.BookOpen;
                book.gameObject.SetActive(openLast);
                lastPage=-1;
            }
            if(!j.BookOpen || lastPage==j.Page)return;
            lastPage=j.Page;
            counter.text="발견한 제작법   "+found.Count+" / "+n;
            era.text=data.eraNames[found.Era];
            int rows=(n+2)/3;
            for(int i=0;i<cards.Length;i++)
            {
                var card=cards[i];
                card.paper.gameObject.SetActive(i<n);
                if(i>=n)continue;
                var record=data.entries[i];
                bool known=found.Knows(record.key), selected=i==lastPage;
                card.paper.rectTransform.anchoredPosition=new(222*(i%3-1),-20+155*((rows-1)*.5f-i/3));
                card.paper.color=selected?Amber:known?Ink(0x3b5c48):Ink(0x1b342b);
                card.icon.gameObject.SetActive(known);
                if(known)card.icon.Draw(record.key,selected?ink:Amber);
                card.title.text=known?record.title:"?";
                card.title.rectTransform.anchoredPosition=new(0,known?-40:0);
                card.title.color=selected?ink:known?Milk:Ink(0x90a693);
            }
            var current=data.entries[lastPage];
            bool visible=found.Knows(current.key);
            illustration.gameObject.SetActive(visible);
            if(visible)illustration.Draw(current.key,ink);
            headline.text=visible?current.title:"아직 빈 기록";
            purpose.text=visible?current.purpose:"새로운 재료를 찾아보세요.";
            ingredients.text=visible?j.Materials(current):"";
            method.text=visible?current.method:"처음 주운 재료에서 알게 된 제작법은\n이 수첩에 남습니다.";
            state.text=!visible?"미발견":found.Made(current.key)?"완성한 도구":!current.usableTool?"생활 지식":
                found.Collected(current.key)<=current.extras.Length?"재료를 모으는 중":"재료 준비 완료";
        }
    }
}