using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        Transform marker;
        ParticleSystem haze;
        bool dampCheck;
        float cannonAt;
        public int Misfires,Blasts,Shells;
        void PrepareCharges()
        {
            var box=State.Goods; int keg=box.Find(ActionKind.Keg);
            if(!marker && State.buried && box.Owns(keg))
                marker=Detail(null,box.Tool(keg).shape,"Buried cask",State.cacheSpot);
            if(marker){
                marker.gameObject.SetActive(State.buried);
                marker.position=State.cacheSpot;
            }
        }
        partial void Detonate()
        {
            int keg=State.Goods.Find(ActionKind.Keg);
            if(!State.Goods.Owns(keg) || HandArm.kind!=ActionKind.Keg)return;
            if(!State.Dark){
                if(State.buried){Notice("이미 묻은 통이 있어요.");return;}
                if(State.Compost<=0){Notice("수확 10알마다 거름 하나를 얻어요.");return;}
                Vector3 point=Eye.position+Eye.forward*2.45f;
                if(Physics.Raycast(Eye.position,Eye.forward,out var hit,3.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))point=hit.point;
                point.y=.014f;
                if(Flat(point-depot.position)<.76f){Notice("저장고에서 조금 떨어져 묻으세요.");return;}
                State.fertilizerSpent++;State.cacheSpot=point;State.buried=true;
                PrepareCharges();Emit(Chirp.Build);Notice("밤에 5번을 들고 눌러요. 주변 밭도 다쳐요.");return;
            }
            if(!State.buried){Notice("낮에 화약통부터 묻으세요.");return;}
            var center=State.cacheSpot;
            foreach(var e in pack)if(Live(e) && Flat(e.transform.position-center)<State.Goods.SpecialRadius(keg))Hurt(e,340);
            for(int i=0;i<State.farm.Land;i++)if(Flat(J.beds[i].transform.position-center)<2.31f)DamagePlot(i);
            State.buried=false;PrepareCharges();Smoke(center,3);Emit(Chirp.Hit,volley);Blasts++;
        }
        partial void SiegeOrders(bool active,float dt)
        {
            if(active && State.Dark && State.Final && FarmInput.Pressed(Key.Z))Cannon();
        }
        void Cannon()
        {
            if(State.wall[Side]<=0){Notice(SideName+"에 대포가 없어요.");return;}
            if(ChargesLeft<=0 || Time.time<cannonAt){Notice(ChargesLeft==0?"오늘 밤 포탄을 다 썼어요.":"다음 발 준비 중");return;}
            var source=walls[Side].transform.position+Vector3.up*1.34f;
            Raider closest=null;float distance=15;
            foreach(var e in pack){
                if(!Live(e) || Bearing(e.transform.position-depot.position)!=Side)continue;
                float d=Vector3.Distance(e.Aim,source);
                if(d<distance){distance=d;closest=e;}
            }
            if(!closest){Notice("이 방향에 적이 없어요.");return;}
            cannonAt=Time.time+2.4f;ChargesLeft--;Shells++;var impact=closest.Aim;
            foreach(var e in pack)if(Live(e) && Vector3.Distance(impact,e.Aim)<2.61f)Hurt(e,271);
            Smoke(source,1);Smoke(impact,2);Emit(Chirp.Hit,volley);
            Notice("대포 발사   ·   남은 포탄 "+ChargesLeft+"발");
        }
        partial void FireGun(ref bool ignition)
        {
            Primed=false;Loading=0;
            if(!dampCheck && (State.Event==RaidKind.Mist || State.Day%3==0)){
                dampCheck=true;
                if((State.Day+RaidSeed)%2==0){
                    Misfires++;Emit(Chirp.Block);Notice("심지가 젖었어요. R로 다시 장전하세요.");return;
                }
            }
            ignition=true;Volleys++;
            Smoke(weapon.TransformPoint(0,.201f,1),1);Emit(Chirp.Attack,volley);
        }
        void Smoke(Vector3 center,float size)
        {
            if(!haze){
                var go=new GameObject("Powder smoke");
                go.transform.SetParent(transform,false);
                haze=go.AddComponent<ParticleSystem>();
                haze.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=haze.main;main.playOnAwake=false;main.loop=false;main.maxParticles=105;
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                var emission=haze.emission;emission.enabled=false;
                var shape=haze.shape;shape.enabled=false;
                var draw=go.GetComponent<ParticleSystemRenderer>();
                draw.sharedMaterial=data.tracer;draw.maxParticleSize=.075f;
                draw.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var fade=haze.colorOverLifetime;fade.enabled=true;
                var colors=new Gradient();
                colors.SetKeys(new[]{new GradientColorKey(new Color(1,.48f,.19f),0),new GradientColorKey(new Color(.55f,.54f,.5f),.13f)},
                    new[]{new GradientAlphaKey(.83f,0),new GradientAlphaKey(.24f,.31f),new GradientAlphaKey(0,1)});
                fade.color=colors;
            }
            for(int i=0;i<17;i++){
                var v=new Vector3(Sin(2.4f*i),.8f+.16f*(i%6),Cos(i*2.4f));
                haze.Emit(new ParticleSystem.EmitParams{position=center+v*(.025f*size),velocity=v*(size*(.17f+.061f*(i%4))),
                    startLifetime=.37f+.06f*(i%8),startSize=(.097f+.032f*(i%5))*size},1);
            }
        }
    }
}
