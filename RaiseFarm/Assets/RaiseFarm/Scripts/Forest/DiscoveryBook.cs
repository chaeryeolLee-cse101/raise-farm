using System;
using System.Collections.Generic;

namespace RaiseFarm.Forest
{
    public enum Supply { SharpStone, Haft, Vine, Branch, FlatStone, Gourd, Clay, Reeds, Hemp, Shell }
    public enum RecipeKey { Axe, Dibble, Hoe, Cord, Basket, Vessel, Pottery, Mat, Yarn, Roof, Cloth }

    [Serializable]
    public sealed class RecipeEntry
    {
        public RecipeKey key;
        public string title, purpose, method;
        public int era;
        public bool usableTool;
        // Any one of the main materials reveals this entry. Each extra is required to craft.
        public Supply[] main, extras;
    }

    // Discovery survives consumption. A fresh play session owns a fresh copy of this state.
    public sealed partial class DiscoveryBook
    {
        readonly RecipeEntry[] entries;
        readonly HashSet<Supply> seen=new();
        readonly Dictionary<Supply,int> stock=new();
        readonly HashSet<RecipeKey> recipes=new(), made=new();
        readonly Dictionary<RecipeKey,RecipeEntry> byKey=new();
        public int Era {get;private set;}
        public int Count=>recipes.Count;
        public int AvailableCount {get;private set;}

        public DiscoveryBook(RecipeEntry[] data)
        {
            entries=data;
            foreach(var item in entries)
            {
                byKey.Add(item.key,item);
                if(item.era==0)AvailableCount++;
            }
        }
        public RecipeEntry Entry(RecipeKey key)=>byKey[key];
        public bool Knows(RecipeKey key)=>recipes.Contains(key);
        public bool Made(RecipeKey key)=>made.Contains(key);
        public int Quantity(Supply kind)=>stock.TryGetValue(kind,out int value)?value:0;
        public bool Gather(Supply kind,List<RecipeKey> learned)
        {
            learned.Clear();
            stock[kind]=Quantity(kind)+1;
            if(!seen.Add(kind))return false;
            Review(learned);
            return true;
        }
        public void EnterEra(int era,List<RecipeKey> learned)
        {
            learned.Clear();
            if(era<=Era)return;
            Era=era;
            Review(learned);
        }
        void Review(List<RecipeKey> learned)
        {
            AvailableCount=0;
            foreach(var item in entries)
            {
                if(item.era>Era)continue;
                AvailableCount++;
                if(Knows(item.key))continue;
                foreach(var kind in item.main)
                {
                    if(!seen.Contains(kind))continue;
                    recipes.Add(item.key);
                    learned.Add(item.key);
                    break;
                }
            }
        }
        public Supply Primary(RecipeEntry item)
        {
            foreach(var kind in item.main)if(Quantity(kind)>0)return kind;
            return item.main[0];
        }
        public int Collected(RecipeKey key)
        {
            var item=Entry(key);
            int total=Quantity(Primary(item))>0?1:0;
            foreach(var part in item.extras)if(Quantity(part)>0)total++;
            return total;
        }
        public bool Needs(RecipeKey key,Supply kind)
        {
            var item=Entry(key);
            if(Quantity(kind)>0 || Made(key))return false;
            return Array.IndexOf(item.extras,kind)>=0 ||
                (Quantity(Primary(item))==0 && Array.IndexOf(item.main,kind)>=0);
        }
        public bool TryCraft(RecipeKey key)
        {
            var item=Entry(key);
            if(!item.usableTool || !Knows(key) || Made(key) || Collected(key)!=item.extras.Length+1)return false;
            stock[Primary(item)]--;
            foreach(var kind in item.extras)stock[kind]--;
            made.Add(key);
            return true;
        }
    }
}