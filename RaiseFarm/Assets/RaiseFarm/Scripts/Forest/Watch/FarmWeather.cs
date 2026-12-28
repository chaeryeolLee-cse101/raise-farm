using UnityEngine;
using UnityEngine.Rendering;

namespace RaiseFarm.Forest
{
    public enum FieldWeather { Clear, Breeze, Drizzle }
    public sealed partial class WatchRules
    {
        // The day is part of the archive. Loading never rolls a new forecast.
        public FieldWeather Weather=>Dark?(Round && Tonight.special==SpecialNight.Rain?FieldWeather.Drizzle:FieldWeather.Clear):(FieldWeather)((Day-1)%3);
    }

    public sealed partial class FarmWatch
    {
        FieldWeather sky;
        ParticleSystem air;
        Material flecks;
        public bool SkyActive=>air && air.isPlaying;
        public string SkyLabel=>State.Dark && State.Round?"폭우   ·   횃불이 닿는 거리가 짧아요":State.Weather==FieldWeather.Drizzle?
            "이슬비   ·   흙을 덮으면 비가 물을 줘요": "산들바람   ·   한 칸을 거둘 때마다 1알 더";
        void FarmSky(float dt)
        {
            var weather=State.Weather;
            bool rain=weather==FieldWeather.Drizzle;
            if(weather!=sky){
                sky=weather;
                if(air)air.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                if(sky!=FieldWeather.Clear)ChangeAir(rain);
            }
            if(weather==FieldWeather.Clear)return;
            air.transform.position=transform.position+Vector3.up*(rain?5:2);
            if(!rain || dt<=0 || State.Dark)return;
            sun.color=Color.Lerp(sun.color,new Color(.73f,.85f,1),.36f*Daylight);
            sun.intensity*=1-.21f*Daylight;
            // Use the day clock for pulses so the timing survives reloading.
            if(Mathf.FloorToInt(State.Remaining/2)==Mathf.FloorToInt((State.Remaining+dt)/2))return;
            for(int i=0;i<State.farm.Land;i++){
                var f=State.farm.rows[i];
                if(f.Phase!=Phase.Buried)continue;
                f.Pour(Time.timeAsDouble);RefreshCrop(i);
            }
        }
        void ChangeAir(bool rain)
        {
            if(!air){
                var node=new GameObject("Field weather");
                node.transform.SetParent(transform,false);
                air=node.AddComponent<ParticleSystem>();
                air.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                flecks=new Material(data.tracer);
                var draw=node.GetComponent<ParticleSystemRenderer>();
                draw.sharedMaterial=flecks;
                draw.shadowCastingMode=ShadowCastingMode.Off;
                draw.receiveShadows=false;
                draw.maxParticleSize=.014f;
            }
            var renderer=air.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=rain?ParticleSystemRenderMode.Stretch:ParticleSystemRenderMode.Billboard;
            renderer.lengthScale=8;
            renderer.velocityScale=0;
            flecks.SetColor("_BaseColor",rain?new Color(.5f,.63f,.7f):new Color(.98f,.82f,.41f));
            var main=air.main;
            main.playOnAwake=false;
            main.maxParticles=510;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startSpeed=0;
            main.startSize=rain?.009f:.014f;
            main.startLifetime=rain?.68f:2.1f;
            var shape=air.shape;shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=new Vector3(14,rain?.4f:3.5f,14);
            var emission=air.emission;emission.rateOverTime=rain?690:39;
            var velocity=air.velocityOverLifetime;velocity.enabled=true;
            velocity.space=ParticleSystemSimulationSpace.World;
            velocity.x=rain?.58f:1.63f;velocity.y=rain?-8.2f:-.43f;velocity.z=rain?.22f:.36f;
            air.Play(false);
        }
    }
}
