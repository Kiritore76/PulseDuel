using UnityEngine;

namespace PulseDuel
{
    // 固定容量池，命中不持续创建/销毁 GameObject，减轻连射时的分配与抖动。
    public sealed class RoundFeedback : MonoBehaviour
    {
        public const int TracerCapacity = 24, BurstCapacity = 12;
        LineRenderer[] tracers;
        ParticleSystem[] bursts;
        float[] tracerLife;
        int nextTracer, nextBurst;
        Material material;
        public CombatAudio Audio { get; private set; }
        public BulletImpactMarks BulletMarks { get; private set; }
        public bool Paused { get; private set; }
        public bool ShaderReady => material != null && material.shader.isSupported;
        public int ImpactCount { get; private set; }
        public bool LastImpactWasEnemy { get; private set; }
        public int ActiveTracers
        {
            get { int count = 0; if (tracers != null) foreach (var line in tracers) if (line.enabled) count++; return count; }
        }
        public void Initialize(Material fallback)
        {
            var shader = Resources.Load<Shader>("Feedback");
            material = new Material(shader != null ? shader : fallback.shader) { name = "Round Feedback Material" };
            tracers = new LineRenderer[TracerCapacity]; tracerLife = new float[TracerCapacity];
            bursts = new ParticleSystem[BurstCapacity];
            for (int i = 0; i < tracers.Length; i++)
            {
                var go = new GameObject("Pooled Tracer " + i); go.transform.SetParent(transform, false);
                var line = go.AddComponent<LineRenderer>(); line.sharedMaterial = material;
                line.positionCount = 2; line.startWidth = .035f; line.endWidth = .01f;
                line.textureMode = LineTextureMode.Stretch; line.enabled = false;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tracers[i] = line;
            }
            for (int i = 0; i < bursts.Length; i++)
            {
                var go = new GameObject("Pooled Sparks " + i); go.transform.SetParent(transform, false);
                var particles = go.AddComponent<ParticleSystem>();
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = particles.main;
                main.loop = false; main.playOnAwake = false; main.duration = .4f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(.12f, .28f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4);
                main.startSize = new ParticleSystem.MinMaxCurve(.025f, .065f);
                main.gravityModifier = .55f; main.maxParticles = 24;
                main.simulationSpace = ParticleSystemSimulationSpace.World; main.useUnscaledTime = true;
                var emission = particles.emission; emission.enabled = false;
                var shape = particles.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 48; shape.radius = .025f;
                var fade = particles.colorOverLifetime; fade.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
                fade.color = gradient;
                var renderer = particles.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bursts[i] = particles;
            }
            Audio = gameObject.AddComponent<CombatAudio>();
            BulletMarks = gameObject.AddComponent<BulletImpactMarks>(); BulletMarks.Initialize();
        }
        public void Tracer(Vector3 start, Vector3 end, Color color)
        {
            if (Paused) return;
            int index = nextTracer++ % tracers.Length;
            var line = tracers[index]; line.SetPosition(0, start); line.SetPosition(1, end);
            line.startColor = color; line.endColor = new Color(color.r, color.g, color.b, .1f);
            line.enabled = true; tracerLife[index] = .065f;
        }
        public void Burst(Vector3 point, Vector3 normal, Color color, int count)
        {
            if (Paused) return;
            var particles = bursts[nextBurst++ % bursts.Length];
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.transform.position = point + normal * .025f;
            particles.transform.rotation = Quaternion.LookRotation(normal.sqrMagnitude > .01f ? normal : Vector3.up);
            var main = particles.main; main.startColor = color;
            particles.Play(); particles.Emit(Mathf.Min(count, 24));
        }
        public void Impact(Vector3 point, Vector3 normal, bool enemy, bool shielded = false)
        {
            ImpactCount++; LastImpactWasEnemy = enemy;
            Burst(point, normal, enemy ? shielded ? new Color(.15f, .85f, 1) : new Color(1, .25f, .15f) :
                new Color(1, .55f, .15f), enemy ? 12 : 7);
        }
        public void SetPaused(bool paused)
        {
            Paused = paused;
            if (bursts == null) return;
            foreach (var particles in bursts)
            {
                if (paused && particles.isPlaying) particles.Pause();
                else if (!paused && particles.isPaused) particles.Play();
            }
            Audio.SetPaused(paused);
        }
        void Update()
        {
            if (Paused || tracers == null) return;
            for (int i = 0; i < tracers.Length; i++)
                if (tracers[i].enabled && (tracerLife[i] -= Time.unscaledDeltaTime) <= 0) tracers[i].enabled = false;
        }
        void OnDestroy() { if (material != null) Destroy(material); }
    }
}
