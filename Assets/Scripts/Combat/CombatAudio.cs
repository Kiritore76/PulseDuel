using System.Collections.Generic;
using UnityEngine;

namespace PulseDuel
{
    public enum FeedbackSound { Sniper, Pistol, Rifle, Smg, Knife, Hit, Kill, Hurt, Reload, Ready, Empty, ArmorBreak, Headshot }

    // 程序化合成短音效，无外部素材；所有 Clip 随回合组件释放。
    public sealed class CombatAudio : MonoBehaviour
    {
        [SerializeField, Range(0, 1)] float masterVolume = .4f;
        readonly Dictionary<FeedbackSound, AudioClip> clips = new Dictionary<FeedbackSound, AudioClip>();
        AudioSource local;
        AudioSource[] spatial;
        int nextSource;
        public int ClipCount => clips.Count;
        public bool Paused { get; private set; }
        void Awake()
        {
            local = CreateSource("Local Feedback", false);
            spatial = new AudioSource[8];
            for (int i = 0; i < spatial.Length; i++) spatial[i] = CreateSource("Spatial Voice " + i, true);
            foreach (FeedbackSound sound in System.Enum.GetValues(typeof(FeedbackSound))) clips.Add(sound, Synthesize(sound));
        }
        AudioSource CreateSource(string label, bool isSpatial)
        {
            var go = new GameObject(label); go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = isSpatial ? 1 : 0;
            source.rolloffMode = AudioRolloffMode.Linear; source.minDistance = 2; source.maxDistance = 42;
            source.dopplerLevel = 0; source.volume = masterVolume;
            return source;
        }
        public AudioClip GetClip(FeedbackSound sound) => clips.TryGetValue(sound, out var clip) ? clip : null;
        public void Play(FeedbackSound sound, Vector3 position, bool isSpatial = false)
        {
            if (Paused || !clips.TryGetValue(sound, out var clip)) return;
            var source = isSpatial ? spatial[nextSource++ % spatial.Length] : local;
            source.transform.position = position; source.volume = masterVolume;
            if (isSpatial) source.Stop();
            source.PlayOneShot(clip, sound == FeedbackSound.Hit ? .5f : .8f);
        }
        public void SetPaused(bool paused)
        {
            Paused = paused;
            if (local == null) return;
            if (paused) local.Pause(); else local.UnPause();
            foreach (var source in spatial) { if (paused) source.Pause(); else source.UnPause(); }
        }
        static AudioClip Synthesize(FeedbackSound sound)
        {
            const int rate = 22050;
            bool shot = (int)sound <= (int)FeedbackSound.Smg;
            float duration = sound == FeedbackSound.Sniper ? .2f : sound == FeedbackSound.Kill ? .22f : .1f;
            float frequency = sound == FeedbackSound.Sniper ? 90 : sound == FeedbackSound.Pistol ? 220 :
                sound == FeedbackSound.Rifle ? 145 : sound == FeedbackSound.Smg ? 290 : sound == FeedbackSound.Hit ? 1300 :
                sound == FeedbackSound.Kill ? 660 : sound == FeedbackSound.Hurt ? 110 : sound == FeedbackSound.Empty ? 900 :
                sound == FeedbackSound.ArmorBreak ? 1800 : sound == FeedbackSound.Headshot ? 2200 : 450;
            var random = new System.Random(173 + (int)sound);
            var samples = new float[Mathf.CeilToInt(rate * duration)];
            float lowNoise = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate, u = t / duration;
                float noise = (float)random.NextDouble() * 2 - 1;
                lowNoise = Mathf.Lerp(lowNoise, noise, .2f);
                float envelope = Mathf.Min(1, t / .002f) * Mathf.Pow(1 - u, shot ? 3 : 2);
                float tone = Mathf.Sin(2 * Mathf.PI * frequency * t * (1 - u * .25f));
                float sample = shot ? .7f * lowNoise + .3f * tone : sound == FeedbackSound.Knife ? noise * .3f :
                    sound == FeedbackSound.Kill ? Mathf.Sin(2 * Mathf.PI * (660 + Mathf.Floor(u * 3) * 220) * t) * .45f :
                    sound == FeedbackSound.Reload ? noise * .25f * Mathf.Abs(Mathf.Sin(t * 100)) : tone * .45f;
                samples[i] = Mathf.Clamp(sample * envelope, -.8f, .8f);
            }
            var clip = AudioClip.Create("Pulse " + sound, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
        void OnDisable()
        {
            if (local != null) local.Stop();
            if (spatial != null) foreach (var source in spatial) if (source != null) source.Stop();
        }
        void OnDestroy() { foreach (var clip in clips.Values) if (clip != null) Destroy(clip); clips.Clear(); }
    }
}
