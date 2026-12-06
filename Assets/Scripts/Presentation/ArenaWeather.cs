using UnityEngine;
using UnityEngine.InputSystem;

namespace PulseDuel
{
    public enum ArenaWeatherType { Clear, Overcast, Rain, Fog }
    public sealed class ArenaWeather : MonoBehaviour
    {
        [SerializeField] ArenaWeatherType weather;
        [SerializeField] bool automaticCycle=true;
        [SerializeField,Min(20)] float secondsPerWeather=120;
        public ArenaWeatherType Current=>weather;
        public float CloudCoverage {get;private set;}
        Material sky,rainMaterial,previousSky;Light sun;ParticleSystem rain;RoundManager game;
        float clock,elapsed,wetness;Color originalSun;float originalIntensity;
        public void SetWeather(ArenaWeatherType value){weather=value;elapsed=0;}
        void Start()
        {
            game=GetComponent<RoundManager>(); previousSky=RenderSettings.skybox;
            var shader=Resources.Load<Shader>("ArenaWeatherSky");
            if(shader!=null){sky=new Material(shader);RenderSettings.skybox=sky;}
            foreach(var light in GetComponentsInChildren<Light>())if(light.type==LightType.Directional){sun=light;break;}
            if(sun!=null){originalSun=sun.color;originalIntensity=sun.intensity;}
            var go=new GameObject("Weather rain volume");go.transform.SetParent(transform,false);go.transform.position=new Vector3(0,20,0);
            rain=go.AddComponent<ParticleSystem>();rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=rain.main;main.loop=true;main.maxParticles=2400;main.startLifetime=1.6f;main.startSpeed=0;main.startSize=.025f;main.startColor=new Color(.55f,.7f,.8f,.35f);main.simulationSpace=ParticleSystemSimulationSpace.World;
            var shape=rain.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(72,1,64);
            var velocity=rain.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=-2;velocity.y=-22;velocity.z=1;
            var collision=rain.collision;collision.enabled=true;collision.type=ParticleSystemCollisionType.World;collision.mode=ParticleSystemCollisionMode.Collision3D;collision.lifetimeLoss=1;collision.collidesWith=1;collision.quality=ParticleSystemCollisionQuality.Medium;
            rainMaterial=RuntimeMaterial.Create("RainUnlit","Universal Render Pipeline/Particles/Unlit");
            rainMaterial.SetColor("_BaseColor",new Color(.6f,.75f,.85f,.35f));rainMaterial.SetFloat("_Surface",1);rainMaterial.SetFloat("_SrcBlend",5);rainMaterial.SetFloat("_DstBlend",10);rainMaterial.SetFloat("_ZWrite",0);rainMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");rainMaterial.renderQueue=3000;
            var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=rainMaterial;renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=5;renderer.velocityScale=.06f;
            var emission=rain.emission;emission.rateOverTime=0;rain.Play();Apply(1);
        }
        void Update()
        {
            if(game==null)return;
            if(Keyboard.current!=null && Keyboard.current.f6Key.wasPressedThisFrame)SetWeather((ArenaWeatherType)(((int)weather+1)%4));
            if(game.State!=GameState.Playing){if(rain.isPlaying)rain.Pause();return;}
            if(rain.isPaused)rain.Play();clock+=Time.deltaTime;elapsed+=Time.deltaTime;
            if(automaticCycle && elapsed>secondsPerWeather)SetWeather((ArenaWeatherType)(((int)weather+1)%4));
            Apply(1-Mathf.Exp(-Time.deltaTime*.7f));
        }
        void Apply(float blend)
        {
            float clouds=weather==ArenaWeatherType.Clear?.2f:weather==ArenaWeatherType.Fog?.7f:.95f;
            CloudCoverage=Mathf.Lerp(CloudCoverage,clouds,blend);wetness=Mathf.Lerp(wetness,weather==ArenaWeatherType.Rain?1:0,blend);
            if(sky!=null){sky.SetFloat("_Clouds",CloudCoverage);sky.SetFloat("_WeatherTime",clock);sky.SetFloat("_Storm",wetness);}
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=Mathf.Lerp(RenderSettings.fogDensity,weather==ArenaWeatherType.Fog?.024f:weather==ArenaWeatherType.Rain?.012f:.004f,blend);
            RenderSettings.fogColor=Color.Lerp(new Color(.42f,.56f,.7f),new Color(.22f,.29f,.35f),CloudCoverage);
            if(sun!=null){sun.intensity=Mathf.Lerp(originalIntensity,.6f,CloudCoverage);sun.color=Color.Lerp(originalSun,new Color(.68f,.77f,.86f),CloudCoverage);}
            var emission=rain.emission;emission.rateOverTime=wetness*1100;
            if(game.Player!=null){game.Player.View.clearFlags=CameraClearFlags.Skybox;game.Player.View.farClipPlane=350;}
        }
        void OnGUI(){GUI.Label(new Rect(15,Screen.height-28,430,24),"F6 WEATHER: "+weather+"  /  automatic 120s");}
        void OnDestroy(){if(RenderSettings.skybox==sky)RenderSettings.skybox=previousSky;if(sky!=null)Destroy(sky);if(rainMaterial!=null)Destroy(rainMaterial);if(sun!=null){sun.color=originalSun;sun.intensity=originalIntensity;}}
    }
}
