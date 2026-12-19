using System;
using System.Linq;
using RaiseFarm.Forest;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;
var root="Assets/RaiseFarm/";
var source=root+"Scenes/HearthWatch.unity";
var dest=root+"Scenes/FiveSeasons.unity";
var plan=root+"Data/FiveSeasons.asset";
int limit=int.Parse(File.ReadAllText("Temp/InventionStage.txt").Trim());
if(SceneManager.GetActiveScene().isDirty || Application.isPlaying)throw new InvalidOperationException("Finish editing before installing a chapter");
if(!File.Exists(dest) && !AssetDatabase.CopyAsset(source,dest))throw new IOException("Could not duplicate scene");
var sc=EditorSceneManager.OpenScene(dest);
var farm=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
var basis=AssetDatabase.LoadAssetAtPath<WatchPlan>(root+"Data/HearthWatch.asset");
var p=AssetDatabase.LoadAssetAtPath<WatchPlan>(plan);
if(!p){p=UnityEngine.Object.Instantiate(basis);p.name="FiveSeasons";AssetDatabase.CreateAsset(p,plan);}
farm.data=p;
p.ages=new Age[limit+1];
p.crops=new Cultivar[limit+1];
p.inventions=new Invention[limit+1];
p.machineAge=99;p.automationAge=99;p.irrigationAge=3;
p.invaders=basis.invaders.Take(6).ToArray();
Mesh M(string name){
    var m=AssetDatabase.LoadAssetAtPath<Mesh>(root+"Resources/Five/"+name+".asset");
    if(!m)throw new Exception("No mesh "+name);
    return m;
}
Gear Arm(ActionKind kind,string label,string mesh,float range,float cooldown,int damage)=>
    new Gear{kind=kind,label=label,shape=M(mesh),range=range,period=cooldown,power=damage};
Incursion Foe(int age,RaidRole role,string title,RaiderKind model,int hp,int damage,float pace,float reach=1.62f,bool shot=false,bool shield=false,string mesh="",float wind=.62f,float period=1.62f)=>
    new Incursion{era=age,line=role,title=title,body=model,damage=damage,life=hp,speed=pace,reach=reach,shoots=shot,shield=shield,
        arm=mesh==""?null:M(mesh),wind=wind,cool=period};
void Chapter(int index,string name,string seed,string crop,int points,int food,float time,int target,string tool,string implement,string threat,float dig,Invention spec){
    var seedMesh=crop==""?basis.crops[index].plant:M(crop);
    p.crops[index]=new Cultivar{name=seed,plant=seedMesh,points=points,goods=food,seconds=time};
    var primary=spec.kit[0];
    p.inventions[index]=spec;
    p.ages[index]=new Age{name=name,implement=implement,weapon=primary.label,weaponMesh=primary.shape,threat=threat,toolMesh=M(tool),
        reachBeds=spec.till,power=primary.power,life=spec.attackers[0].life,raid=spec.wave.Length,interval=primary.period,reach=primary.range,speed=spec.attackers[0].speed,
        target=target,digSeconds=dig,raider=spec.attackers[0].body,lieutenant=spec.attackers[1].body,
        homeUpgrade=Resources.Load<Mesh>("Epoch/Granary"+Math.Min(3,index))};
}
Chapter(0,"돌과 나무","조","",21,5,6,100,"AshDibble","나무 막대","늑대 · 멧돼지 · 곰",1.74f,new Invention{
    till=1,sow=1,gather=1,work=Stroke.Dibble,harvest=Stroke.Flint,sickle=M("FlintKnife"),reapSeconds=.84f,
    lesson="나무 막대로 파고 손으로 심어요. 조는 돌칼로 한 포기씩 베요.",digLabel="구멍 뚫기",reapLabel="돌칼로 베기",
    tactic="3 돌도끼   4 돌창   5 횃불   ·   짐승은 불로 쫓고 Ctrl로 피해요.",
    sites=new[]{"모닥불","구덩이"},structures=new[]{M("HearthRing"),M("BrushPit")},
    kit=new[]{Arm(ActionKind.Axe,"돌도끼","HearthAxe",2.36f,.77f,20),Arm(ActionKind.StoneSpear,"돌창","RiverSpear",10,1.04f,42),Arm(ActionKind.Torch,"횃불","PineTorch",4.25f,.58f,0)},
    attackers=new[]{Foe(0,RaidRole.Wolf,"늑대",RaiderKind.Wolf,39,13,1.64f),Foe(0,RaidRole.Hog,"멧돼지",RaiderKind.Boar,67,21,1.24f),
        Foe(0,RaidRole.Bear,"곰",RaiderKind.Boar,175,35,1.05f)},
    wave=new[]{0,0,1,0,2},
    herald=Foe(1,RaidRole.Stranger,"청동 칼의 낯선 이",RaiderKind.Scout,100,0,1.7f,mesh:"ScoutKnife")
});
if(limit>=1)Chapter(1,"청동","콩","",26,9,7,148,"BronzeAdze","청동 괭이와 낫","약탈자 · 궁수 · 굶주린 짐승",1.44f,new Invention{
    till=1,sow=1,gather=3,work=Stroke.Chop,harvest=Stroke.Sweep,sickle=M("BronzeHook"),reapSeconds=.88f,
    lesson="청동 괭이로 찍고 심으면 흙도 덮여요. 낫으로 익은 한 줄을 베세요.",digLabel="내려찍기",reapLabel="낫으로 한 줄 베기",
    tactic="3 청동 창   4 활   5 방패   ·   맞기 직전 오른쪽으로 받아쳐요.",
    sites=new[]{"말뚝 울타리","경보 종"},structures=new[]{Resources.Load<Mesh>("Epoch/Palisade1"),M("CastBell")},
    kit=new[]{Arm(ActionKind.BronzePike,"청동 창","CastPike",3.18f,.56f,33),Arm(ActionKind.Bow,"활","MulberryBow",15,.88f,39),Arm(ActionKind.Shield,"가죽 방패","HideShield",2.07f,.6f,14)},
    attackers=new[]{Foe(1,RaidRole.Thief,"약탈자",RaiderKind.Scout,63,15,1.56f,mesh:"ScoutKnife"),Foe(1,RaidRole.Archer,"궁수",RaiderKind.Scout,68,19,1.25f,6.4f,true,false,"MulberryBow",.82f),
        Foe(0,RaidRole.Hungry,"굶주린 짐승",RaiderKind.Boar,67,14,1.24f)},
    wave=new[]{0,1,2,0},
    herald=Foe(2,RaidRole.Chief,"쇠칼 우두머리",RaiderKind.Soldier,104,31,1.62f,mesh:"ChiefSteel")
});
if(limit>=2)Chapter(2,"쇠","밀","",32,12,6,192,"PloughGrip","소가 끄는 쇠 쟁기","방패병 · 창병 · 기마병",2.28f,new Invention{
    till=3,sow=3,gather=3,work=Stroke.Plough,harvest=Stroke.Shear,sickle=M("IronHook"),reapSeconds=.75f,
    lesson="소가 끄는 쇠 쟁기로 한 줄을 갈고 밀을 세 칸씩 심어요.",digLabel="한 줄 갈기",reapLabel="밀 묶어 베기",
    tactic="3 쇠칼   4 쇠촉 활   5 긴 쇠창   ·   C를 모아 방패를 깨고 기병을 막아요.",
    sites=new[]{"돌담과 문","망루"},structures=new[]{M("StoneGate"),M("TowerDeck")},
    kit=new[]{Arm(ActionKind.Sword,"쇠칼","IronEdge",2.49f,.42f,41),Arm(ActionKind.Broadhead,"쇠촉 활","HornBow",17,.78f,56),Arm(ActionKind.Lance,"긴 쇠창","LongPike",3.57f,.82f,58)},
    attackers=new[]{Foe(2,RaidRole.Guard,"방패병",RaiderKind.Soldier,91,19,1.12f,1.78f,false,true,"IronEdge"),
        Foe(2,RaidRole.Pike,"창병",RaiderKind.Soldier,98,23,1.36f,2.88f,mesh:"LongPike"),
        Foe(2,RaidRole.Rider,"기마 약탈자",RaiderKind.Knight,151,32,2.71f,2.29f,mesh:"LongPike",wind:.51f)},
    wave=new[]{0,0,1,2},
    herald=Foe(3,RaidRole.BoltScout,"쇠뇌 정찰병",RaiderKind.Soldier,117,38,1.43f,7,true,false,"FirstBolt",1.14f,2.86f)
});
if(limit>=3)Chapter(3,"쇠뇌","벼","Rice",41,16,6.7f,285,"SluiceKey","물레방아와 수문","중무장 기병 · 쇠뇌병 · 공성 수레",1.59f,new Invention{
    till=3,sow=3,gather=3,work=Stroke.Sluice,paddy=true,harvest=Stroke.Bundle,sickle=M("RiceKnife"),reapSeconds=.72f,irrigation=true,
    lesson="수문을 당겨 물길을 열어요. 벼를 심으면 자동으로 물이 차요.",digLabel="물길 내기",reapLabel="벼 베기",
    tactic="3 강철도   4 쇠뇌   5 연발 쇠뇌   ·   한 발 쏘고 벽에 숨으세요.",
    sites=new[]{"망루 쇠뇌","해자"},structures=new[]{M("Ballista"),M("Moat")},
    kit=new[]{Arm(ActionKind.Sabre,"강철도","Sabre",2.59f,.39f,56),Arm(ActionKind.Bolt,"쇠뇌","Recurved",19,3.51f,179),Arm(ActionKind.Repeater,"연발 쇠뇌","Magazine",13,.365f,23)},
    attackers=new[]{Foe(3,RaidRole.Cavalry,"중무장 기병",RaiderKind.Knight,159,32,2.44f,2.5f,mesh:"LongPike"),
        Foe(3,RaidRole.Crossman,"쇠뇌병",RaiderKind.Soldier,114,39,1.59f,7.3f,true,false,"Recurved",1.33f,2.44f),
        Foe(3,RaidRole.Ram,"수레 끄는 병사",RaiderKind.Soldier,184,26,1.04f,mesh:"IronEdge",wind:.91f)},
    wave=new[]{0,1,2,0},
    herald=Foe(4,RaidRole.FireLance,"화창병",RaiderKind.Soldier,144,35,1.43f,7,true,false,"FirePipe",1.14f,3.23f)
});
if(limit>=4)Chapter(4,"화약과 총","수수","Sorghum",52,21,7.5f,0,"Rake","말이 끄는 파종기","총병대 · 폭탄병 · 돌격병",1.75f,new Invention{
    till=9,sow=9,gather=3,work=Stroke.Harrow,harvest=Stroke.Scythe,sickle=M("GrainScythe"),seeder=M("DrillGrip"),reapSeconds=.69f,irrigation=true,last=true,
    lesson="갈퀴로 밭을 고르고 말 파종기로 빈 줄에 한꺼번에 수수를 심어요.",digLabel="갈퀴로 땅 고르기",reapLabel="수수 묶어 베기",
    tactic="3 장도   4 화승총   5 화약통   ·   R 장전 중에 장도로 바꿔도 돼요.",
    sites=new[]{"망루 대포","흙 둔덕"},structures=new[]{M("TowerGun"),M("Earthwork")},
    kit=new[]{Arm(ActionKind.LongBlade,"장도","LongBlade",2.71f,.34f,74),Arm(ActionKind.Matchlock,"화승총","Matchlock",23,.67f,284),Arm(ActionKind.Keg,"화약통","ChargeCask",3.3f,.8f,0)},
    attackers=new[]{Foe(4,RaidRole.Volley,"화승총병",RaiderKind.Gunner,209,39,1.37f,8.3f,true,false,"Matchlock",.82f,2.31f),
        Foe(4,RaidRole.Bomber,"폭탄병",RaiderKind.Soldier,153,46,1.45f,4.8f,true,false,"ChargeCask",1.62f,3.04f),
        Foe(4,RaidRole.Rush,"돌격병",RaiderKind.Soldier,164,28,2.22f,1.87f,mesh:"LongBlade",wind:.53f,period:1.47f)},
    wave=new[]{0,0,1,2},finalAssault=new[]{0,0,2,1,2,1,0,0,2}
});
Transform Part(Transform attach,string title,string mesh,Vector3 position){
    var t=attach?attach.Find(title):sc.GetRootGameObjects().FirstOrDefault(g=>g.name==title)?.transform;
    if(!t){
        t=new GameObject(title,typeof(MeshFilter),typeof(MeshRenderer)).transform;
        if(attach)t.SetParent(attach,false);
    }
    t.localPosition=position;
    t.GetComponent<MeshFilter>().sharedMesh=M(mesh);
    t.GetComponent<MeshRenderer>().sharedMaterial=farm.farmTool.GetComponent<MeshRenderer>().sharedMaterial;
    return t;
}
Transform Team(string title,string mesh,out Transform[] legs){
    var body=Part(null,title,mesh,new Vector3(0,0,0));
    legs=new Transform[4];
    for(int i=0;i<4;i++)legs[i]=Part(body,"Leg"+i,mesh+"Leg",new Vector3(i%2==0?-.16f:.16f,.803f,i<2?.302f:-.428f));
    body.gameObject.SetActive(false);
    return body;
}
if(limit>=2){
    farm.ox=Team("Plough team","Ox",out farm.oxLegs);
    Part(farm.ox,"Share","Share",Vector3.zero);
}
if(limit>=3){
    var t=Part(null,"Irrigation","WaterHouse",new Vector3(3.23f,0,.28f));
    farm.millRotor=Part(t,"Rotor","WaterWheel",Vector3.up);
    farm.waterGate=Part(t,"Sluice","WaterGate",Vector3.up*.31f);
    t.gameObject.SetActive(false);
    farm.paddies=new Transform[9];
    for(int i=0;i<9;i++){
        farm.paddies[i]=Part(UnityEngine.Object.FindFirstObjectByType<Journey>().beds[i].transform,"Paddy","Paddy",Vector3.up*.093f);
        farm.paddies[i].gameObject.SetActive(false);
    }
}
if(limit>=4){
    farm.horse=Team("Seed team","Mount",out farm.horseLegs);
    Part(farm.horse,"Hopper","SeedBox",Vector3.zero);
    farm.seedWheel=Part(farm.horse,"Axle","SeedAxle",new Vector3(0,.345f,-1.109f));
}
EditorUtility.SetDirty(farm);EditorUtility.SetDirty(p);AssetDatabase.SaveAssetIfDirty(p);
EditorSceneManager.MarkSceneDirty(sc);
if(!EditorSceneManager.SaveScene(sc))throw new Exception("Scene save");
return new {sc.path,stages=p.ages.Length,latest=p.ages[limit].name,seed=p.crops[limit].name};
