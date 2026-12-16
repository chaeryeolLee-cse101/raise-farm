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
        static void Append(Journey j,params Goal[] goals)
        {
            var tasks=new System.Collections.Generic.List<Goal>(j.plan.steps);
            tasks.RemoveAt(tasks.Count-1);
            tasks.AddRange(goals);
            j.plan.steps=tasks.ToArray();
        }
        static void Supplies(Journey j,int start)
        {
            var stone=new Forms();stone.Oval(default,new(.25f,.082f,.156f),Ink(0xa3a39b),6,4);
            stone.Tube(new(-.145f,.028f,0),new(.25f,.02f,0),.084f,.01f,Ink(0xcac5ac),5);
            var stick=new Forms();stick.Tube(new(-.39f,0,.08f),new(.39f,.05f,-.08f),.055f,.041f,Ink(0xa47847),9);
            var vine=new Forms();
            for(int i=0;i<54;i++)
            {
                Vector3 At(int k)=>Rad(k*.37f)*.19f+Up(k*.0018f);
                vine.Tube(At(i),At(i+1),.023f,.022f,Tone(0x859d3e),6);
            }
            string id=start==0?"Axe ":"Hoe ";
            void Place(int n,string name,Forms m,Material mat,Vector3 pos)
            {
                var go=Shape(id+name,m,mat);Pack(go);
                go.transform.position=pos;j.supplies[start+n]=go.transform;
                if(start>0)go.SetActive(false);
            }
            Place(0,"flake",stone,rock,new(2.53f,.104f,-.62f));
            Place(1,"haft",stick,plain,new(-3.77f,.088f,-2.36f));
            Place(2,"binding",vine,plain,new(-.61f,.108f,.12f));
        }
        public static string Clearing()
        {
            var j=Current();
            if(j.grove!=null && j.grove.Length!=0)return "Already built";
            var a=j.GetComponent<AxeLesson>();
            j.grove=new ForestTree[7];j.supplies=new Transform[6];
            Supplies(j,0);
            var stock=new Forms();
            for(int i=0;i<12;i++)
            {
                var p=Up(.125f+i/4*.229f)+new Vector3(i%4*.24f,0,0);
                stock.Tube(p,p+Vector3.forward*1.48f,.13f,.12f,Tone(0x695038),10);
                stock.Tube(p-Vector3.forward*.004f,p,.103f,.099f,Tone(0xc08d5a),10);
            }
            var pile=Shape("Winter wood",stock,plain);Pack(pile);j.stack=pile.transform;
            j.stack.position=new(-4.73f,0,-2.67f);pile.SetActive(false);
            var t=Node("The next six plots").transform;
            var beams=Node("Falling light").transform;
            foreach(var b in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if(b.name.StartsWith("Sunbreak "))b.transform.SetParent(beams,true);
            j.beams=new[]{beams};
            for(int i=0;i<6;i++)
            {
                float x=i==0?0:i==1?-1.64f:i==2?1.64f:(i-4)*1.64f;
                float z=i<3?.64f:3.11f;
                var tree=i==0?a.tree:Instance(Model("First elm"),t,new(x,0,z)).GetComponent<ForestTree>();
                tree.transform.position=new(x,0,z);
                tree.crown.localScale=Vector3.one*.7f;
                tree.crown.localRotation=Quaternion.Euler(0,i*104,0);
                PrefabUtility.RecordPrefabInstancePropertyModifications(tree.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(tree.crown);
                j.grove[i]=tree;
                var soil=Node("Future earth "+(i+4),t,new(x,.012f,z-.986f));
                var source=GameObject.Find("Earth "+(i%3+1));
                soil.AddComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;
                soil.AddComponent<MeshRenderer>().sharedMaterial=source.GetComponent<MeshRenderer>().sharedMaterial;
                j.beds[i+3]=Instance(Model("Seed bed"),soil.transform,default).GetComponent<FieldBed>();
                soil.SetActive(false);
            }
            Append(j,new(Collect,"돌도끼 재료 찾기",3),new(Craft,"모닥불 곁에서 돌도끼 만들기"),
                 new(Fell,"표시된 나무 베기",6,Implement.Axe),new(Complete,"아홉 칸을 열었어요"));
            return Keep(j);
        }
    }
}