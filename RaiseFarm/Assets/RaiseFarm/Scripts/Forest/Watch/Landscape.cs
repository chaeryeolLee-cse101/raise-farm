using System.Collections.Generic;
using UnityEngine;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        readonly List<MeshFilter> yard=new();
        readonly List<string> parts=new();
        public IReadOnlyList<MeshFilter> Yard=>yard;
        public MeshFilter[] BedTags {get;}=new MeshFilter[9];

        partial void RefreshSurroundings()
        {
            if(yard.Count==0)SetOutYard();
            bool coast=raidEntrances?.Length==4;
            if(coast){
                // The granary roof extends past the original waist-high storage box.
                if(!depot.TryGetComponent<MeshCollider>(out var shell))shell=depot.gameObject.AddComponent<MeshCollider>();
                if(shell.sharedMesh!=depotSkin.sharedMesh)shell.sharedMesh=depotSkin.sharedMesh;
            }
            for(int i=0;i<yard.Count;i++){
                yard[i].sharedMesh=Resources.Load<Mesh>("Epoch/"+parts[i]+(data.Five?Mathf.Min(3,State.AgeIndex):State.AgeIndex));
                if(coast && parts[i] is "Workshop" or "FieldLamp" or "Waypost" or "Cistern" or "BaleStack"){
                    var part=yard[i];
                    if(!part.TryGetComponent<MeshCollider>(out var hit))hit=part.gameObject.AddComponent<MeshCollider>();
                    if(hit.sharedMesh!=part.sharedMesh)hit.sharedMesh=part.sharedMesh;
                }
            }
        }
        void SetOutYard()
        {
            var stock=depotSkin.GetComponent<MeshRenderer>().sharedMaterial;
            var parent=new GameObject("Farm perimeter").transform;
            MeshFilter Add(string kind,Vector3 point,float yaw=0,Transform attach=null)
            {
                var piece=new GameObject(kind,typeof(MeshFilter),typeof(MeshRenderer));
                piece.transform.SetParent(attach?attach:parent,false);
                piece.transform.SetPositionAndRotation(point,Quaternion.Euler(0,yaw,0));
                var mesh=piece.GetComponent<MeshFilter>();
                piece.GetComponent<MeshRenderer>().sharedMaterial=stock;
                yard.Add(mesh);parts.Add(kind);
                return mesh;
            }
            // The lodge retains the old collision volume. The porch assembly stays in the scene.
            var home=GameObject.Find("Reed shelter");
            if(home){
                foreach(var r in home.GetComponentsInChildren<MeshRenderer>())r.enabled=false;
                Add("Workshop",home.transform.position,home.transform.eulerAngles.y);
            }
            var scoop=depotSkin.transform.Find("RF_Wood_GrainScoop");
            if(scoop)scoop.gameObject.SetActive(false);
            foreach(var paper in lanterns){
                var pole=paper.transform.parent;
                pole.GetComponent<MeshRenderer>().enabled=false;
                Add("FieldLamp",pole.position);
            }
            for(int n=0;n<9;n++){
                var earth=J.beds[n].transform;
                BedTags[n]=Add("FieldTag",earth.position+new Vector3(.56f,.008f,-.449f),-8,earth);
            }
            for(int k=-1;k<=1;k++)Add("Footway",new(k,0,-2.718f));
            for(int k=0;k<3;k++)Add("Footway",new(-2.91f,0,-.72f+k),90);
            for(int side=-1;side<2;side+=2){
                for(int k=0;k<2;k++){
                    var piece=Add("Hurdle",new(2.55f*side,0,-1.61f+k*1.16f),90);
                    piece.transform.localScale=new Vector3(1,.317f,1);
                }
                Add("Hurdle",new(1.57f*side,0,3.97f)).transform.localScale=new Vector3(1,.317f,1);
            }
            // The skyline stands in the non-traversable edge of the clearing.
            if(raidEntrances?.Length!=4){
                Add("Lookout",new(4.35f,-.08f,9.24f),-8);
                Add("Lookout",new(-4.07f,-.09f,9.51f),23);
            }
            Add("Cistern",new(-4.47f,0,2.89f),-39);
            Add("BaleStack",new(-4.09f,0,1.66f),-39);
            Add("Waypost",new(-3.38f,0,.68f),-52);
        }
    }
}
