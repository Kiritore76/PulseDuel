using UnityEngine;

namespace PulseDuel
{
    [RequireComponent(typeof(Health))]
    public sealed class EnemyHitFeedback : MonoBehaviour
    {
        [SerializeField] float flashSeconds = .14f;
        Health health;
        Renderer[] renderers;
        Color[] baseColors, emissions;
        MaterialPropertyBlock block;
        float flashRemaining;
        bool dirty;
        public bool IsFlashing => flashRemaining > 0;
        void Awake()
        {
            health = GetComponent<Health>();
            renderers = GetComponentsInChildren<Renderer>(true);
            baseColors = new Color[renderers.Length]; emissions = new Color[renderers.Length];
            block = new MaterialPropertyBlock();
            for (int i = 0; i < renderers.Length; i++)
            {
                var material = renderers[i].sharedMaterial;
                baseColors[i] = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
                emissions[i] = material.HasProperty("_EmissionColor") ? material.GetColor("_EmissionColor") : Color.black;
            }
        }
        void OnEnable() { health.Damaged += OnDamaged; health.Died += OnDeath; }
        void OnDisable()
        {
            if (health != null) { health.Damaged -= OnDamaged; health.Died -= OnDeath; }
            Restore();
        }
        void OnDamaged(float amount) { flashRemaining = flashSeconds; dirty = true; Apply(1); }
        void OnDeath()
        {
            if (CombatEffects.Feedback != null)
                CombatEffects.Feedback.Burst(transform.position + Vector3.up, Vector3.up, new Color(1, .45f, .1f), 24);
        }
        void LateUpdate()
        {
            if (!dirty || (CombatEffects.Feedback != null && CombatEffects.Feedback.Paused)) return;
            flashRemaining = Mathf.Max(0, flashRemaining - Time.unscaledDeltaTime);
            float strength = Mathf.Clamp01(flashRemaining / flashSeconds);
            if (strength <= 0) { Restore(); dirty = false; }
            else Apply(strength);
        }
        void Apply(float strength)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                block.Clear();
                block.SetColor("_BaseColor", Color.Lerp(baseColors[i], new Color(.8f, .95f, 1), strength));
                block.SetColor("_EmissionColor", emissions[i] + new Color(.2f, .7f, 1) * strength * 2);
                renderers[i].SetPropertyBlock(block);
            }
        }
        void Restore()
        {
            if (renderers == null) return;
            foreach (var renderer in renderers) if (renderer != null) renderer.SetPropertyBlock(null);
        }
    }
}

