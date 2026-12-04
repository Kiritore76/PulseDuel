using UnityEngine;

namespace PulseDuel
{
    // 自定义极坐标 Shader 绘制椭圆旋涡，不需要贴图或第三方素材。
    public sealed class PassageVisual : MonoBehaviour
    {
        Material material;
        Mesh mesh;
        public static PassageVisual Create(Transform parent, Vector3 position, Vector3 normal, bool preview = false)
        {
            var go = new GameObject("Void Passage Surface");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, SurfaceRotation(normal));
            go.layer = 2;
            var visual = go.AddComponent<PassageVisual>();
            visual.mesh = new Mesh { name = "Portal Quad" };
            visual.mesh.vertices = new[] { new Vector3(-.7f, -1, 0), new Vector3(.7f, -1, 0), new Vector3(.7f, 1, 0), new Vector3(-.7f, 1, 0) };
            visual.mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            visual.mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            visual.mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = visual.mesh;
            var shader=Resources.Load<Shader>("VoidPassage");
            if(shader==null) throw new System.InvalidOperationException("Missing Resources/VoidPassage.shader");
            visual.material = new Material(shader) { name="Rift surface (instance)" };
            var renderer = go.AddComponent<MeshRenderer>(); renderer.sharedMaterial = visual.material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (preview) { visual.SetPreview(true); return visual; }
            var light = new GameObject("Rift Glow").AddComponent<Light>();
            light.transform.SetParent(go.transform, false); light.transform.localPosition = Vector3.forward * .3f;
            light.type = LightType.Point; light.color = new Color(.25f, .4f, 1); light.range = 3; light.intensity = 2;
            light.shadows = LightShadows.None;
            return visual;
        }
        static Quaternion SurfaceRotation(Vector3 normal) => Quaternion.LookRotation(normal,
            Mathf.Abs(Vector3.Dot(normal, Vector3.up)) > .95f ? Vector3.forward : Vector3.up);
        public void SetPose(Vector3 position, Vector3 normal)
        { transform.SetPositionAndRotation(position, SurfaceRotation(normal)); }
        public void SetPreview(bool valid, bool throughWalls = false)
        {
            material.SetColor("_Tint", valid ? new Color(.25f, .9f, 1, .8f) : new Color(1, .12f, .035f, .85f));
            material.SetFloat("_Preview",1); material.SetFloat("_Ghost",throughWalls?1:0);
            material.SetInt("_ZTest", (int)(throughWalls?UnityEngine.Rendering.CompareFunction.Always:UnityEngine.Rendering.CompareFunction.LessEqual));
        }
        void OnDestroy()
        {
            if(Application.isPlaying) { if(material!=null) Destroy(material); if(mesh!=null) Destroy(mesh); }
            else { if(material!=null) DestroyImmediate(material); if(mesh!=null) DestroyImmediate(mesh); }
        }
    }
}
