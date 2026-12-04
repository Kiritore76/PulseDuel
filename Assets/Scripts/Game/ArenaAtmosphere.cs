using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PulseDuel
{
    public static class ArenaAtmosphere
    {
        public static void Ensure(Transform root)
        {
            if(root.Find("Arena atmosphere") != null) return;
            var go=new GameObject("Arena atmosphere"); go.transform.SetParent(root,false);
            var volume=go.AddComponent<Volume>(); volume.isGlobal=true; volume.priority=1;
            var profile=ScriptableObject.CreateInstance<VolumeProfile>(); profile.name="Arena atmosphere";
            var bloom=profile.Add<Bloom>(true); bloom.threshold.Override(1); bloom.intensity.Override(.28f); bloom.scatter.Override(.6f);
            var tone=profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var color=profile.Add<ColorAdjustments>(true); color.postExposure.Override(.5f); color.contrast.Override(12); color.saturation.Override(-8);
            volume.sharedProfile=profile;
        }
        public static void Camera(Camera camera)
        {
            camera.allowHDR=true;
            var data=camera.GetUniversalAdditionalCameraData(); data.renderPostProcessing=true; data.requiresDepthTexture=true;
            data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        }
    }
}
