using UnityEngine;

namespace PulseDuel
{
    [DefaultExecutionOrder(200)]
    public sealed class EnemyPhaseVisual : MonoBehaviour
    {
        EnemyPassage passage;
        Renderer[] models;
        Material[][] originals, ghostSlots;
        Material ghost, trailMaterial;
        TrailRenderer trail;
        Light glow;
        public bool VisiblePhase { get; private set; }
        public bool OriginalsRestored
        {
            get
            {
                for (int i = 0; i < models.Length; i++)
                    if (models[i] != null && models[i].sharedMaterial != originals[i][0]) return false;
                return true;
            }
        }
        public void Initialize(EnemyPassage skill)
        {
            passage = skill;
            // 只缓存机器人/枪械，随后创建的拖尾不进入材质替换列表。
            models = GetComponentsInChildren<Renderer>(true);
            originals = new Material[models.Length][]; ghostSlots = new Material[models.Length][];
            ghost = new Material(Resources.Load<Shader>("PhaseGhost")) { name = "Enemy Phase Ghost" };
            ghost.SetColor("_PhaseColor", new Color(.65f, .15f, 1));
            for (int i = 0; i < models.Length; i++)
            {
                originals[i] = models[i].sharedMaterials;
                ghostSlots[i] = new Material[originals[i].Length];
                for (int j = 0; j < ghostSlots[i].Length; j++) ghostSlots[i][j] = ghost;
            }
            var tail = new GameObject("Phase Trail"); tail.transform.SetParent(transform, false); tail.transform.localPosition = Vector3.up;
            trail = tail.AddComponent<TrailRenderer>(); trail.time = .3f; trail.minVertexDistance = .08f;
            trail.startWidth = .3f; trail.endWidth = 0; trail.startColor = new Color(.7f, .2f, 1, .65f);
            trail.endColor = new Color(.6f, .2f, 1, 0); trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trailMaterial = new Material(Resources.Load<Shader>("Feedback")); trail.sharedMaterial = trailMaterial;
            trail.emitting = false; trail.enabled = false;
            glow = new GameObject("Phase Glow").AddComponent<Light>(); glow.transform.SetParent(transform, false);
            glow.transform.localPosition = Vector3.up; glow.type = LightType.Point; glow.range = 2;
            glow.intensity = 1.1f; glow.color = new Color(.65f, .15f, 1); glow.shadows = LightShadows.None; glow.enabled = false;
        }
        void LateUpdate()
        {
            bool phased = passage != null && passage.IsPhased;
            if (phased == VisiblePhase) return;
            VisiblePhase = phased;
            for (int i = 0; i < models.Length; i++) if (models[i] != null)
            {
                models[i].SetPropertyBlock(null);
                models[i].sharedMaterials = phased ? ghostSlots[i] : originals[i];
            }
            trail.Clear(); trail.enabled = phased; trail.emitting = phased; glow.enabled = phased;
        }
        void OnDisable()
        {
            VisiblePhase = false;
            if (models != null) for (int i = 0; i < models.Length; i++) if (models[i] != null) models[i].sharedMaterials = originals[i];
            if (trail != null) { trail.emitting = false; trail.enabled = false; trail.Clear(); }
            if (glow != null) glow.enabled = false;
        }
        void OnDestroy() { if (ghost != null) Destroy(ghost); if (trailMaterial != null) Destroy(trailMaterial); }
    }
}
