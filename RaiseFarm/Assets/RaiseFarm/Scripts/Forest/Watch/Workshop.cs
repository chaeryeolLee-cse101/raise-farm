using System;
using UnityEngine;

namespace RaiseFarm.Forest
{
    public enum WeaponTrait { Plain, Swift, Weight }

    // Only serializable values travel with the player. Meshes and prices stay on the plan.
    [Serializable] public sealed class FarmGoods
    {
        public int[] bins,grades,uses;
        public WeaponTrait[] traits;
        public int equipped;
        public FarmGoods Copy()=>new FarmGoods {
            bins=(int[])bins.Clone(), grades=(int[])grades.Clone(), traits=(WeaponTrait[])traits.Clone(),
            uses=(int[])uses.Clone(), equipped=equipped
        };

        public bool Valid(WatchPlan plan,int era,int total)
        {
            int count=plan.inventions.Length*Workshop.Slots;
            if(bins?.Length!=plan.crops.Length || grades?.Length!=count || uses?.Length!=count ||
               traits?.Length!=count || equipped<0 || equipped>=count || grades[0]<0 || grades[equipped]<0)return false;
            long sum=0;
            for(int i=0;i<bins.Length;i++){
                if(bins[i]<0 || (i>era && bins[i]!=0))return false;
                sum+=bins[i];
            }
            if(sum!=total)return false;
            for(int i=0;i<count;i++){
                var age=plan.inventions[i/Workshop.Slots];
                bool choice=grades[i]>=plan.traitAt && !age.kit[i%Workshop.Slots].Utility;
                if(uses[i]<0 || grades[i]<-1 || grades[i]>age.temperPrices.Length ||
                    (i/Workshop.Slots>era && grades[i]>=0) || (grades[i]<0 && uses[i]!=0))return false;
                if(choice?traits[i]!=WeaponTrait.Swift && traits[i]!=WeaponTrait.Weight:traits[i]!=WeaponTrait.Plain)return false;
            }
            return true;
        }
    }

    // An order names the exact step the smith offered. Replaying an old order cannot buy a second step.
    public readonly struct WorkOrder
    {
        public readonly int weapon,grade,cost,olderCost;
        public readonly WeaponTrait trait;
        public int Crop=>weapon/Workshop.Slots;
        public bool Making=>grade<0;
        public WorkOrder(int id,int level,int grain,int older,WeaponTrait temper){
            weapon=id;grade=level;cost=grain;olderCost=older;trait=temper;
        }
    }

    public sealed class Workshop
    {
        public const int Slots=3;
        readonly WatchPlan plan;
        readonly FarmGoods goods;
        public Workshop(WatchPlan data,FarmGoods saved=null)
        {
            plan=data;
            if(saved!=null){goods=saved.Copy();return;}
            int n=plan.inventions.Length*Slots;
            goods=new FarmGoods{bins=new int[plan.crops.Length],grades=new int[n],traits=new WeaponTrait[n],uses=new int[n]};
            Array.Fill(goods.grades,-1);
            goods.grades[0]=0;
            goods.bins[0]=plan.startFood;
        }
        public FarmGoods Capture()=>goods.Copy();
        public int Count=>goods.grades.Length;
        public int Selected=>goods.equipped;
        public int Slot=>Selected%Slots;
        public Gear Tool(int id)=>plan.inventions[id/Slots].kit[id%Slots];
        public int Find(ActionKind kind){
            for(int id=0;id<Count;id++)if(Tool(id).kind==kind)return id;
            return -1;
        }
        public Gear Held=>Tool(Selected);
        public int Grade(int id)=>id>=0 && id<Count?goods.grades[id]:-1;
        public bool Owns(int id)=>Grade(id)>=0;
        public WeaponTrait Trait(int id)=>goods.traits[id];
        public int Uses(int id)=>goods.uses[id];
        public void Used(){if(goods.uses[Selected]<int.MaxValue)goods.uses[Selected]++;}
        public int MostUsed {
            get {int best=-1;for(int id=0;id<Count;id++)if(Uses(id)>0 && (best<0 || Uses(id)>Uses(best)))best=id;return best;}
        }
        public bool Improved=>Array.Exists(goods.grades,g=>g>0);
        public int Amount(int crop)=>crop<0 || crop>=goods.bins.Length?0:goods.bins[crop];
        public int Total {get{int sum=0;foreach(var n in goods.bins)sum+=n;return sum;}}
        public void Add(int crop,int units){
            if(crop<0 || crop>=goods.bins.Length || units<0 || units>int.MaxValue-Total)
                throw new ArgumentOutOfRangeException(nameof(units));
            goods.bins[crop]+=units;
        }
        public bool SpendOldest(int amount,int[] taken=null)
        {
            if(amount<=0 || Total<amount || taken!=null && taken.Length!=goods.bins.Length)return false;
            for(int i=0;i<goods.bins.Length;i++){
                int use=Math.Min(goods.bins[i],amount);
                goods.bins[i]-=use;amount-=use;
                if(taken!=null)taken[i]=use;
            }
            return true;
        }
        public int Next(int slot,bool cycle)
        {
            if(slot<0 || slot>=Slots)return -1;
            int last=Count-Slots+slot;
            if(cycle && slot==Slot)
                for(int id=Selected-Slots;id>=0;id-=Slots)if(Owns(id))return id;
            for(int id=last;id>=0;id-=Slots)if(Owns(id))return id;
            return -1;
        }
        public bool Select(int id){
            if(!Owns(id))return false;
            goods.equipped=id;return true;
        }

        public bool NeedsTrait(int id)=>Owns(id) && Grade(id)+1==plan.traitAt && !Tool(id).Utility;
        public int MaxGrade(int id)=>plan.inventions[id/Slots].temperPrices.Length;
        public WorkOrder Quote(int id,WeaponTrait choice=WeaponTrait.Plain)
        {
            if(id<0 || id>=Count)throw new ArgumentOutOfRangeException(nameof(id));
            int grade=Grade(id);
            var item=Tool(id);
            int cost=grade<0?item.cropCost:grade<MaxGrade(id)?plan.inventions[id/Slots].temperPrices[grade]:0;
            return new WorkOrder(id,grade,cost,grade<0?item.olderCost:0,choice);
        }
        public bool Affordable(WorkOrder order)=>order.cost>0 && order.olderCost>=0 &&
            Amount(order.Crop)>=order.cost && Amount(order.Crop-1)>=order.olderCost;
        public bool CanFinish(WorkOrder order,int era)
        {
            int id=order.weapon;
            if(id<0 || id>=Count || order.Crop>era || order.grade!=Grade(id))return false;
            var now=Quote(id);
            if(now.cost!=order.cost || now.olderCost!=order.olderCost || !Affordable(order))return false;
            return NeedsTrait(id)?order.trait==WeaponTrait.Swift || order.trait==WeaponTrait.Weight:order.trait==WeaponTrait.Plain;
        }
        public bool Finish(WorkOrder order,int era)
        {
            if(!CanFinish(order,era))return false;
            goods.bins[order.Crop]-=order.cost;
            if(order.olderCost>0)goods.bins[order.Crop-1]-=order.olderCost;
            int id=order.weapon;
            goods.grades[id]++;
            if(order.trait!=WeaponTrait.Plain)goods.traits[id]=order.trait;
            return true;
        }
        public float Multiplier(int id)=>1+Math.Max(0,Grade(id))*plan.improvement;
        public int PreviewPower(WorkOrder order){
            if(order.cost==0 || Tool(order.weapon).Utility)return Power(order.weapon);
            bool heavy=order.trait==WeaponTrait.Weight || Trait(order.weapon)==WeaponTrait.Weight;
            return Mathf.RoundToInt(Tool(order.weapon).power*((1+(order.grade+1)*plan.improvement)*(heavy?plan.heavyDamage:1)));
        }
        public int Power(int id){
            var g=Tool(id);
            float factor=g.Utility?1:Multiplier(id)*(Trait(id)==WeaponTrait.Weight?plan.heavyDamage:1);
            return Mathf.RoundToInt(g.power*factor);
        }
        public float Interval(int id)=>Tool(id).period*(Trait(id)==WeaponTrait.Swift?plan.swiftInterval:1);
        public float SpecialRadius(int id)=>Tool(id).effectiveRadius*Multiplier(id);
        public int GuardCount(int id)=>Mathf.CeilToInt(Tool(id).guardHits*Multiplier(id));
    }
}
