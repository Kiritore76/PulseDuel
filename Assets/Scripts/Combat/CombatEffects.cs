using UnityEngine;

namespace PulseDuel
{
    // 所有效果归属当前回合，避免重开后遗留声音与粒子。
    public static class CombatEffects
    {
        public static Transform Root { get; private set; }
        public static RoundFeedback Feedback { get; private set; }
        public static void Initialize(Transform root, Material fallback)
        {
            Root = root;
            Feedback = root.gameObject.AddComponent<RoundFeedback>();
            Feedback.Initialize(fallback);
        }
        public static void Clear(Transform owner)
        { if (Root == owner) { Root = null; Feedback = null; } }
        public static void Tracer(Vector3 start, Vector3 end, Color color)
        {
            if (Feedback != null) Feedback.Tracer(start, end, color);
        }
        public static void BulletMark(RaycastHit hit) { if(Feedback!=null && !Feedback.Paused) Feedback.BulletMarks.Add(hit); }
        public static void Impact(Vector3 point, Vector3 normal, bool enemy, bool shielded = false)
        {
            if (Feedback != null) Feedback.Impact(point, normal, enemy, shielded);
        }
        public static void Sound(FeedbackSound sound, Vector3 position, bool spatial = false)
        { if (Feedback != null && Feedback.Audio != null) Feedback.Audio.Play(sound, position, spatial); }
        public static void Shot(WeaponKind kind, Vector3 position, bool spatial)
        {
            Sound((FeedbackSound)(int)kind, position, spatial);
            if (spatial && kind != WeaponKind.Knife && Feedback != null)
                Feedback.Burst(position, Vector3.up, new Color(1, .5f, .15f), 3);
        }
    }
}
