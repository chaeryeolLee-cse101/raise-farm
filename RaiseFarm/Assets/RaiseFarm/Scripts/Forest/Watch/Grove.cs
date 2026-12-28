using System;
using System.Collections.Generic;
using UnityEngine;

namespace RaiseFarm.Forest
{
    [Serializable] public struct BarkCut { public int tree; public Vector3 point; }
    [Serializable] public struct LogPose { public Vector3 center; public Quaternion turn; public bool settled; }

    public sealed partial class Journey
    {
        // Rules keep a contiguous prefix of playable rows. Swap references to
        // unopened plots, not physical trees, growing crops or their saved data.
        readonly int[] treeIds={0,1,2,3,4,5};
        static readonly int OpenPlots=Shader.PropertyToID("_OpenPlots");
        internal int PlotId(int row)=>row<3?row:treeIds[row-3]+3;
        internal int TreeId(ForestTree elm)=>treeIds[Array.IndexOf(grove,elm)];
        internal ForestTree Standing(int id)
        {
            int i=Array.IndexOf(treeIds,id);
            return i<Rules.Land-3?null:grove[i];
        }
        void SwapPlots(int a,int b)
        {
            if(a==b)return;
            static void Swap<T>(T[] items,int a,int b)
            {
                if(items!=null && items.Length>Math.Max(a,b))(items[a],items[b])=(items[b],items[a]);
            }
            Swap(treeIds,a,b);
            Swap(grove,a,b);
            a+=3;b+=3;
            Swap(beds,a,b);
            Swap(watch.plants,a,b);
            Swap(watch.plotFrames,a,b);
            Swap(watch.BedTags,a,b);
            Swap(watch.paddies,a,b);
        }
        void LightPlots()
        {
            int mask=1; // The original three plots share bit 0.
            for(int i=0;i<Rules.Land-3;i++)mask|=2<<treeIds[i];
            Shader.SetGlobalFloat(OpenPlots,mask);
            Shader.SetGlobalFloat(Sky,(Rules.Land-3)/6f);
        }
        internal void ClearPlot(ForestTree elm)
        {
            int slot=Rules.Land;
            SwapPlots(slot-3,Array.IndexOf(grove,elm));
            elm.standing.enabled=false;
            elm.gameObject.SetActive(false);
            beds[slot].transform.parent.gameObject.SetActive(true);
            Rules.Land++;
            LightPlots();

            // Only the logs remain. Set the round pile beside the new row,
            // with two resting on the ground and the third in the saddle.
            var origin=elm.transform.position+Vector3.forward*.15f;
            var shaft=axe.log.GetComponent<CapsuleCollider>();
            float radius=shaft.radius*axe.log.transform.lossyScale.x;
            var turn=Quaternion.FromToRotation(Vector3.up,Vector3.right);
            PlaceLog(origin+new Vector3(0,radius,-radius),turn);
            PlaceLog(origin+new Vector3(0,radius,radius),turn);
            PlaceLog(origin+Vector3.up*(radius*(1+Mathf.Sqrt(3))),turn);
            watch.Notice("밭 "+Rules.Land+"칸    ·    통나무 3개    E  들기",2.2f);
        }
        void PlaceLog(Vector3 point,Quaternion turn,bool settled=true)
        {
            var log=Instantiate(axe.log,point,turn);
            var end=log.transform.Find("Split ends");
            if(axe.sapwood && end)end.GetComponent<MeshRenderer>().sharedMaterial=axe.sapwood;
            var piece=Produce.FromWood(log,false);
            Timber.Add(piece);
            if(Player.Body.bounds.Intersects(piece.Shape.bounds))axe.Grip.PreventOverlap(piece);
            // Only a stable stack can sleep. A log that was carried or tossed
            // during a save needs gravity on the very first simulation step.
            if(settled)piece.Body.Sleep();
        }
        internal void RecordGrove(FarmRecord r)
        {
            r.treeOrder=(int[])treeIds.Clone();
            r.cuts=axe.SaveCuts();
            var logs=new List<LogPose>(Timber.Count);
            foreach(var p in Timber){
                if(!p || p.Type!=Kind.Log)continue;
                // Off-map timber is already included in the wood total. An
                // invalid pose must not make the entire farm unsaveable.
                if(!(p.Body.position.y>-3 && p.Body.position.sqrMagnitude<1e6f))continue;
                logs.Add(new LogPose{center=p.Body.position,turn=p.Body.rotation,
                    settled=p.Body.useGravity && p.Body.IsSleeping()});
            }
            r.logs=logs.ToArray();
        }
        internal void RestoreGrove(FarmRecord r)
        {
            if(r.treeOrder?.Length==treeIds.Length){
                for(int i=0;i<treeIds.Length;i++)SwapPlots(i,Array.IndexOf(treeIds,r.treeOrder[i]));
            }
            LightPlots();
            axe.RecallCuts(r.cuts);
            if(r.logs==null)return;
            Wood-=r.logs.Length;
            foreach(var p in r.logs)PlaceLog(p.center,p.turn,p.settled);
        }
    }
}
