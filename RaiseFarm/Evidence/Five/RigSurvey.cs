using UnityEngine;
using RaiseFarm.Forest;
var w=Object.FindFirstObjectByType<FarmWatch>();
var j=Object.FindFirstObjectByType<Journey>();
string summary=w.gameObject.scene.path+"\n";
foreach(var t in new[]{j.hoe,w.farmTool.transform,w.depot,w.walls[0].transform,w.stakes[0].transform,j.beds[0].transform,j.beds[1].transform,j.beds[3].transform,w.weapon}){
summary+=t.name+" "+t.position.ToString("F2")+" "+t.localPosition.ToString("F2")+" "+t.localEulerAngles+" "+t.localScale+"\n";
}
foreach(var t in j.hoe.GetComponentsInChildren<MeshFilter>(true))summary+=t.name+" "+t.sharedMesh.name+"\n";
foreach(var p in w.data.invaders){
var e=p.GetComponent<Raider>();
summary+=e.kind+" "+e.body.name+" "+e.body.localPosition+" "+e.head.localPosition+" ";
foreach(var t in p.GetComponentsInChildren<MeshFilter>(true))summary+=t.name+" ";
summary+="\n";
}
return summary;
