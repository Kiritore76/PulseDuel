using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PulseDuel
{
    public static class ArenaRenderPolish
    {
        public const string Marker="Render polish v5";
        public static bool Ensure(Transform environment)
        {
            if(environment==null) return false;
            var volume=environment.Find("Arena atmosphere")?.GetComponent<Volume>();
            if(volume!=null && volume.sharedProfile!=null)
            {
                if(volume.sharedProfile.TryGet<Bloom>(out var bloom)) { bloom.intensity.Override(.22f); bloom.scatter.Override(.65f); }
                if(volume.sharedProfile.TryGet<ColorAdjustments>(out var color)) { color.postExposure.Override(.3f); color.contrast.Override(8); color.saturation.Override(-2); }
            }
            if(environment.Find(Marker)!=null) return false;
            var root=new GameObject(Marker).transform; root.SetParent(environment,false);
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Recessed deck joints",color=new Color(.15f,.17f,.18f)};
            material.SetFloat("_Metallic",.12f); material.SetFloat("_Smoothness",.22f);
            for(int x=-30;x<=30;x+=6) Joint(root,new Vector3(x,.022f,0),new Vector3(.018f,.012f,62),material);
            for(int z=-30;z<=30;z+=6) Joint(root,new Vector3(0,.022f,z),new Vector3(70,.012f,.018f),material);
            return true;
        }
        static void Joint(Transform root,Vector3 p,Vector3 size,Material material)
        {
            var go=ArenaBuilder.Box("Flush non luminous expansion joint",root,p,size,material);
            go.GetComponent<Collider>().enabled=false; go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
    }
}
