#if UNITY_EDITOR
using System;
using UnityEngine;
using System.IO;
namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        // Unit and animation fixtures have a separate purse. The input replay never calls this helper.
        public void PrepareTestWeapon(int id)
        {
            var box=State.Goods;
            if(box.Owns(id))return;
            var order=box.Quote(id);
            box.Add(order.Crop,order.cost);
            if(order.olderCost>0)box.Add(order.Crop-1,order.olderCost);
            if(!box.Finish(order,State.AgeIndex))throw new InvalidOperationException("Weapon fixture failed "+id);
        }
        public void CheckWorkshop()
        {
            void Check(bool b,string why){if(!b)throw new InvalidOperationException(why);}
            var box=State.Goods;
            string Before()=>JsonUtility.ToJson(box.Capture());
            Check(box.Selected==0 && box.Slot==0 && box.Owns(0),"initial axe");
            for(int i=1;i<box.Count;i++)Check(!box.Owns(i) && !box.Select(i),"free weapon "+i);
            SelectArm(1);Check(!Armed && Message.Contains("아직") && HandArm.kind==ActionKind.Axe,"empty slot");
            var spear=box.Quote(1);
            string start=Before();
            Check(!box.Finish(spear,0) && start==Before(),"insufficient");
            box.Add(0,spear.cost-box.Amount(0));
            Check(box.Finish(spear,0) && box.Amount(0)==0 && box.Owns(1),"once");
            box.Add(0,spear.cost);
            Check(!box.Finish(spear,0) && box.Amount(0)==spear.cost,"duplicate");
            var bronze=box.Quote(3);
            box.Add(1,bronze.cost-1);start=Before();
            Check(!box.Finish(bronze,1) && Before()==start,"not enough beans");
            box.Add(1,1);
            Check(!box.Finish(bronze,0) && box.Amount(1)==bronze.cost,"future");
            Check(box.SpendOldest(spear.cost) && box.Amount(0)==0,"oldest");
            start=Before();
            Check(!box.Finish(bronze,1) && Before()==start,"missing millet");
            box.Add(0,bronze.olderCost);
            Check(box.Finish(bronze,1) && box.Total==0,"mixed");
            Check(box.Next(0,false)==3 && box.Select(3) && box.Next(0,true)==0 && box.Select(0) && box.Next(0,true)==3,"cycle");
            for(int id=0;id<box.Count;id++){
                var test=new Workshop(data);
                var g=test.Tool(id);
                int age=id/Workshop.Slots;
                if(id>0){
                    var price=test.Quote(id);
                    test.Add(age,price.cost);
                    if(price.olderCost>0)test.Add(age-1,price.olderCost);
                    Check(test.Finish(price,age),"unlock "+id);
                }
                Check(test.Select(id),"select "+id);
                var choice=(id%2==0)?WeaponTrait.Weight:WeaponTrait.Swift;
                for(int n=1;n<=5;n++){
                    bool branch=n==3 && !g.Utility;
                    var step=test.Quote(id,branch?choice:WeaponTrait.Plain);
                    Check(step.cost==data.inventions[age].temperPrices[n-1] && step.cost>0,"cost");
                    test.Add(age,step.cost);int have=test.Total;
                    Check(!test.Finish(test.Quote(id,branch?WeaponTrait.Plain:choice),age) && test.Total==have,"branch required or prohibited");
                    Check(test.Finish(step,age) && !test.Finish(step,age) && test.Grade(id)==n && test.Total==have-step.cost,"paid "+id+" "+n);
                    bool chose=n>=3 && !g.Utility;
                    float gain=1+.10f*n;
                    Check(test.Trait(id)==(chose?choice:WeaponTrait.Plain),"permanent");
                    Check(test.Power(id)==Mathf.RoundToInt(g.power*(g.Utility?1:gain*(chose && choice==WeaponTrait.Weight?1.2f:1))),"power "+id);
                    Check(Mathf.Abs(test.Interval(id)-g.period*(chose && choice==WeaponTrait.Swift?.85f:1))<.001,"speed");
                    if(g.kind==ActionKind.Shield)Check(test.GuardCount(id)==Mathf.CeilToInt(g.guardHits*gain),"block");
                    if(g.kind==ActionKind.Torch || g.kind==ActionKind.Keg)
                        Check(Mathf.Abs(test.SpecialRadius(id)-g.effectiveRadius*gain)<.001,"radius");
                    if(id>0)Check(test.Grade(0)==0,"shared upgrade");
                }
                test.Add(age,9999);
                Check(!test.Finish(test.Quote(id),age) && test.Grade(id)==5,"cap");
            }
        }

        public string HoldWorkshopGoods(bool restore)
        {
            void Check(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
            if(restore)ContinueFarm();
            var s=State;
            var box=s.Goods;
            var file=FarmArchive.SlotPath(data);
            Check(Path.GetFileName(file)=="round-survival.json","name");
            if(!restore){
                PrepareTestWeapon(1);SelectArm(1);
                foreach(int price in s.Craft.temperPrices){
                    var bill=box.Quote(1,box.NeedsTrait(1)?WeaponTrait.Swift:WeaponTrait.Plain);
                    box.Add(0,price);
                    Check(box.Finish(bill,0),"buy");
                }
                var r=CaptureFarm();
                r.points=s.Age.target;r.previewSeen=true;
                if(s.Round){r.survived=data.rounds.days;r.day=r.survived+1;}
                s.Restore(r);
                Check(AdvanceEra() && s.AgeIndex==1,"advance");
                box=s.Goods;
                Check(HandArm.kind==ActionKind.StoneSpear && box.Grade(1)==5,"lost spear");
                Check(!box.Owns(3) && !box.Owns(4) && !box.Owns(5),"free kit");
                PrepareTestWeapon(4);
                SelectArm(1);Check(HandArm.kind==ActionKind.Bow,"newest first");
                SelectArm(1);Check(HandArm.kind==ActionKind.StoneSpear,"old spear");
                box.Add(1,39);box.Add(0,7);
                Check(s.Spend(6) && box.Amount(1)==39,"spending");
                Check(SaveNow(),"write");
            }else{
                Check(!AtTitle && s.AgeIndex==1 && HandArm.kind==ActionKind.StoneSpear && s.Forge==5,"selection");
                Check(box.Trait(1)==WeaponTrait.Swift && box.Owns(4) && box.Amount(1)==39,"goods");
            }
            return JsonUtility.ToJson(box.Capture());
        }
    }
}
#endif
