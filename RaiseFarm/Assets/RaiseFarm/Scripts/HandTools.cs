using UnityEngine;
using UnityEngine.Rendering;
using static RaiseFarm.Forms;
using static UnityEngine.Mathf;

namespace RaiseFarm
{
    public sealed class HandTools
    {
        readonly Transform[] models=new Transform[3];
        public Vector3 Spout => models[2].TransformPoint(new(-.26f,.155f,.43f));
        public HandTools(Transform eye)
        {
            Color wood=Ink(0xc58143),metal=Ink(0x516775), edge=Ink(0xc6ded7), gold=Ink(0xffbe4b);
            var hoe=new Forms();
            hoe.Tube(new(0,-.23f,0),new(0,.43f,.51f),.031f,.025f,wood,10);
            hoe.Tube(new(0,.34f,.44f),new(0,.445f,.523f),.042f,.036f,metal);
            hoe.Tube(new(0,.295f,.405f),new(0,.34f,.44f),.036f,.036f,gold);
            hoe.Box(new(0,.348f,.567f),new(.237f,.031f,.211f),metal,Quaternion.Euler(42,0,0));
            hoe.Box(new(0,.267f,.658f),new(.25f,.026f,.045f),edge,Quaternion.Euler(42,0,0));
            for(int i=0;i<6;i++)
            {
                Vector3 a=new(0,-.23f,0),b=new(0,.43f,.51f);
                float t=.255f+i*.028f;
                hoe.Tube(Vector3.Lerp(a,b,t),Vector3.Lerp(a,b,t+.026f),.034f,.034f,Ink(i%2==0?0x794033:0x994e31));
            }
            var sack=new Forms();
            sack.Box(new(0,.035f,0),new(.335f,.42f,.105f),Ink(0xf9d9a2));
            sack.Box(new(0,.201f,0),new(.345f,.083f,.117f),Ink(0x6a994a));
            sack.Box(new(0,-.12f,0),new(.34f,.08f,.108f),Ink(0xe69045));
            Produce.Root(sack,new(0,.007f,-.06f),.49f);
            var can=new Forms();
            Color teal=Ink(0x40979b);
            can.Tube(Vector3.down*.18f,Vector3.up*.16f,.196f,.184f,teal,16);
            can.Tube(Vector3.up*.15f,Vector3.up*.18f,.201f,.201f,edge,16);
            can.Tube(Vector3.up*.18f,Vector3.up*.183f,.155f,.155f,metal,16);
            can.Tube(new(-.06f,-.09f,.055f),new(-.24f,.135f,.4f),.069f,.028f,teal);
            can.Tube(new(-.231f,.113f,.37f),new(-.26f,.155f,.43f),.031f,.076f,gold);
            can.Tube(Vector3.down*.185f,Vector3.down*.162f,.202f,.202f,edge,16);
            can.Tube(Vector3.down*.052f,Vector3.down*.03f,.199f,.199f,Ink(0x8cd8cb),16);
            Vector3 Loop(int i)=>new(.015f,.14f+Sin(i*PI/12)*.196f,.168f*Cos(i*PI/12));
            for(int i=0;i<12;i++) can.Tube(Loop(i),Loop(i+1),.02f,.02f,teal);
            Transform Model(Forms m,string name)
            {
                var go=m.Build(name,eye);
                var renderer=go.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                go.layer=LayerMask.NameToLayer("Ignore Raycast");
                go.transform.localScale=Vector3.one*.23f;
                return go.transform;
            }
            models[0]=Model(hoe,"Garden hoe"); models[1]=Model(sack,"Turnip seeds"); models[2]=Model(can,"Sprinkler");
        }
        public void Pose(Tool tool,Walker p,bool visible,float phase,float equip)
        {
            for(int i=0;i<3;i++)
            {
                bool show=i==(int)tool && visible;
                if(models[i].gameObject.activeSelf!=show) models[i].gameObject.SetActive(show);
            }
            float action=Sin(PI*phase);
            float sway=Sin(p.Phase)*p.Pace;
            var pos=new Vector3(.141f+.005f*sway,-.119f+.004f*Cos(p.Phase*2)*p.Pace-.115f*equip,.222f);
            Vector3 angles;
            if(tool==Tool.Hoe)
            {
                float hit=Sin(PI*phase)*(-Sin(phase*PI*2)*35+20);
                angles=new(hit,-25,14+action*24);
                pos+=new Vector3(-.103f,.094f,.025f)*action;
            }
            else if(tool==Tool.Seed)
            {
                angles=new(7+action*50,-16,12+action*103);
                pos+=new Vector3(-.015f,.026f,0);
                pos+=new Vector3(-.073f,.065f,.028f)*action;
            }
            else
            {
                angles=new(4+action*17,1,action*4);
                pos.y+=.014f;
                pos+=new Vector3(-.019f,.17f,.072f)*action;
            }
            models[(int)tool].SetLocalPositionAndRotation(pos,Quaternion.Euler(angles));
        }
    }
}