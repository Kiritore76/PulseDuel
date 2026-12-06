using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PulseDuel
{
    // 在运行时单独约束 Bloom 的输入亮度，不改动地图材质或资产中的后期配置。
    public sealed class WeaponExposureGuard : MonoBehaviour
    {
        VolumeProfile profile;Volume volume;
        void Awake()
        {
            volume=gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=100;
            profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name="Weapon bloom safety";volume.sharedProfile=profile;
            var bloom=profile.Add<Bloom>(true);bloom.clamp.Override(2);bloom.intensity.Override(.16f);bloom.threshold.Override(1.1f);
        }
        void OnDestroy()
        {
            if(volume!=null)Destroy(volume);
            if(profile!=null){foreach(var component in profile.components)Destroy(component);Destroy(profile);}
        }
    }
}
