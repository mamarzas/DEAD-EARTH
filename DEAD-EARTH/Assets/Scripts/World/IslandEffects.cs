using UnityEngine;
using DeadEarth.Characters;
using DeadEarth.Settings;

namespace DeadEarth.World
{
    // Fixed-capacity emitters owned by the level. No object creation on a hit or a shot.
    public sealed class IslandEffects : MonoBehaviour
    {
        Material haze,sparks;
        ParticleSystem rain,wreck,cloud,impact,fire;
        FieldActor player;

        ParticleSystem Source(string title,Transform anchor,Vector3 point,Material mat,Color tint,
            int count,float lifetime,float size,float velocity,float rate)
        {
            var emitter=new GameObject(title,typeof(ParticleSystem)).GetComponent<ParticleSystem>();
            emitter.transform.SetParent(anchor,false);
            emitter.transform.localPosition=point;
            emitter.transform.localRotation=Quaternion.Euler(velocity<0?90:-90,0,0);
            emitter.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=emitter.main;main.loop=true;main.playOnAwake=false;main.maxParticles=count;
            main.startColor=tint;main.startLifetime=lifetime;main.startSize=new ParticleSystem.MinMaxCurve(size*.7f,size*1.18f);
            main.startSpeed=Mathf.Abs(velocity);main.simulationSpace=ParticleSystemSimulationSpace.World;
            var emissions=emitter.emission;emissions.rateOverTime=rate;
            var shape=emitter.shape;shape.enabled=rate>0;shape.shapeType=ParticleSystemShapeType.Cone;
            shape.angle=9;shape.radius=.6f;
            var fade=emitter.colorOverLifetime;fade.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(.82f,0),new GradientAlphaKey(1,.22f),new GradientAlphaKey(0,1)});
            fade.color=gradient;
            emitter.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;
            emitter.Play();return emitter;
        }

        public void Setup(FieldActor target)
        {
            player=target;
            var shader=Resources.Load<Shader>("Weather");
            haze=new Material(shader);sparks=new Material(shader);
            sparks.SetTexture("_MainTex",Resources.Load<Texture2D>("Textures/Sparks"));
            wreck=Source("Oil plume",transform,new Vector3(-5,1.6f,11),haze,new Color(.04f,.055f,.069f,.73f),19,4,4.5f,2,4);
            fire=Source("Embers",transform,new Vector3(-4,1,10),haze,new Color(1,.29f,.053f,.92f),16,1.04f,1.94f,2.5f,15);
            cloud=Source("Cover smoke",transform,new Vector3(-4,1,201),haze,new Color(.5f,.59f,.62f,.65f),20,2.3f,7.6f,.5f,8);
            cloud.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            impact=Source("Impact pool",transform,Vector3.zero,sparks,new Color(1,.7f,.26f),12,.19f,1.5f,.1f,0);
            rain=Source("Rain",transform,Vector3.up*9,haze,new Color(.68f,.79f,.84f,.44f),202,.8f,.045f,-13,235);
            var shape=rain.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(22,27,1);
            var r=rain.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.Stretch;r.velocityScale=.064f;
            player.Weapon.HitConfirmed+=OnHit;
        }
        void OnHit(RaycastHit hit)
        {
            impact.transform.position=hit.point+hit.normal*.06f;impact.Emit(2);
        }
        public void UpdateZone(float smokeUntil)
        {
            var location=player.transform.position;
            rain.transform.position=location+Vector3.up*8;
            bool reduced=GameSettings.Current.qualityLevel==0||GameSettings.Current.reducedMotion;
            var emission=rain.emission;emission.enabled=!reduced&&(location.z<208||location.z>239);
            bool nearby=location.z<59;
            wreck.gameObject.SetActive(nearby);fire.gameObject.SetActive(nearby);
            if(nearby&&!wreck.isPlaying){wreck.Play();fire.Play();}
            if(Time.time<smokeUntil&&!cloud.isEmitting)cloud.Play();
            if(Time.time>=smokeUntil&&cloud.isEmitting)cloud.Stop();
        }
        void OnDestroy()
        {
            if(player&&player.Weapon)player.Weapon.HitConfirmed-=OnHit;
            if(haze)Destroy(haze);if(sparks)Destroy(sparks);
        }
    }
}