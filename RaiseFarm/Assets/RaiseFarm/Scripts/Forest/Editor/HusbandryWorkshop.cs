using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;
using static RaiseFarm.Forest.TaskId;

namespace RaiseFarm.Forest
{
    public static partial class ForestWorkshop
    {
        static void Cycle(Journey j,int n)
        {
            Append(j,new(Sow,"고른 씨 심기",n),new(Cover,"씨앗 덮기",n),new(Fetch,"개울에서 물 뜨기"),
                new(Water,"밭에 물 주기",n),new(Ripen,"기다리거나 모닥불에서 자기"),new(Reap,"잘 여문 이삭 거두기",n),
                new(Complete,"수확을 마쳤어요"));
        }
        static GameObject HandTool(string title,Forms shape,Journey j)
        {
            var o=Shape(title,shape,gear,j.transform.Find("Gaze"),false);
            Pack(o);o.SetActive(false);return o;
        }
        static void Binding(Forms m,Vector3 from,Vector3 axis,float radius,int count)
        {
            for(int k=0;k<count;k++)
                m.Tube(from+axis*k*.014f,from+axis*(k+1)*.014f,radius,radius-.0018f,Tone(0xad8850),11);
        }
        public static string Husbandry()
        {
            var j=Current();
            if(j.dibble)return "Already set";
            var pole=new Forms();
            pole.Tube(new(0,0,-.21f),new(0,0,.424f),.025f,.018f,Ink(0x995321),11);
            pole.Tube(new(0,0,.423f),new(0,0,.57f),.018f,.001f,Ink(0x402317),11);
            Binding(pole,Vector3.forward*-.058f,Vector3.forward,.029f,9);
            j.dibble=HandTool("Fire hardened dibble",pole,j).transform;
            var wood=new Forms();wood.Tube(new(-.49f,.018f,0),new(.46f,.02f,0),.051f,.04f,Ink(0x916039),10);
            var twig=Shape("Straight branch",wood,bark);Pack(twig);twig.transform.position=new(-3.72f,.072f,-2.53f);
            j.rod=twig.transform;
            var flat=new Forms();flat.Oval(default,new(.399f,.27f,.335f),Ink(0x7f8174),9,5);
            var stone=Shape("Honing slab",flat,rock);Pack(stone);stone.transform.position=new(-2.87f,.097f,-2.32f);
            j.honing=stone.transform;
            var tray=new Forms();tray.Oval(default,new(.434f,.064f,.26f),Ink(0xad7640),16,5);
            for(int i=0;i<58;i++)
            {
                bool big=i>28;
                var p=new Vector3((big?.168f:-.168f)+R(-.099f,.099f),R(.066f,.1f),R(-.116f,.116f));
                tray.Oval(p,new Vector3(.017f,.014f,.024f)*(big?1.69f:1),Tone(big?0xffc537:0x8a6a44),6,4);
            }
            j.seedTray=Shape("Seed sorting tray",tray,gear).transform;
            j.wildSample=Instance(Model("Wild foxtail"),j.seedTray,new(-.36f,0,.36f)).transform;
            j.wildSample.localScale=Vector3.one*.56f;
            j.selectedSample=GrainClump("Chosen stock",6,j.seedTray).transform;
            j.selectedSample.localPosition=new(.36f,0,.36f);
            j.selectedSample.localScale=Vector3.one*.75f;
            Pack(j.seedTray.gameObject);
            j.seedTray.position=new(-3.27f,.09f,1.28f);
            j.seedTray.rotation=Quaternion.Euler(0,-56,0);
            j.seedTray.gameObject.SetActive(false);
            Append(j,new(Dig,"새 땅을 손으로 파기",3),new(Branch,"장작 더미에서 곧은 가지 찾기"),
                new(Sharpen,"바위에 나뭇가지 갈기"),new(Temper,"모닥불에 끝 그을리기"),
                new(Dig,"뒤지개로 남은 땅 파기",6,Implement.Stick),new(Select,"첫 번째 굵은 씨 고르기"),new(Complete,""));
            Cycle(j,9);
            Append(j,new(Select,"두 번째 굵은 씨 고르기"),new(Dig,"뒤지개로 세 칸 파기",3,Implement.Stick),new(Complete,""));
            Cycle(j,3);
            Append(j,new(Select,"세 번째 굵은 씨 고르기"),new(Complete,"세 번 고른 씨를 얻었어요"));
            return Keep(j);
        }
    }
}