using UnityEngine;
using UnityEngine.Rendering;

namespace PulseDuel
{
    // Round-owned, bounded pool. Cosmetic marks never participate in raycasts or navigation.
    public sealed class BulletImpactMarks : MonoBehaviour
    {
        public const int Capacity=128;
        readonly Transform[] surfaces=new Transform[Capacity];
        readonly Vector3[] localPoints=new Vector3[Capacity],localNormals=new Vector3[Capacity];
        readonly MeshRenderer[] marks=new MeshRenderer[Capacity];
        readonly float[] born=new float[Capacity],angles=new float[Capacity];
        Material material; Mesh mesh; int cursor; bool initialized;
        MaterialPropertyBlock properties;
        public int ActiveCount { get { int count=0; foreach(var m in marks) if(m!=null && m.enabled) count++; return count; } }
        public void Initialize()
        {
            if(initialized) return; initialized=true;
            var shader=Resources.Load<Shader>("BulletCrater");
            if(shader==null) throw new System.InvalidOperationException("Missing BulletCrater shader");
            material=new Material(shader){name="Pooled impact paint"}; properties=new MaterialPropertyBlock();
            mesh=new Mesh{name="Impact quad",vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)},uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up},triangles=new[]{0,2,1,0,3,2}};
            mesh.RecalculateBounds();
            for(int i=0;i<Capacity;i++)
            {
                var go=new GameObject("Pooled bullet mark "+i,typeof(MeshFilter),typeof(MeshRenderer)); go.layer=2; go.transform.SetParent(transform,false);
                go.GetComponent<MeshFilter>().sharedMesh=mesh; var renderer=go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=material; renderer.enabled=false; renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false; marks[i]=renderer;
            }
        }
        public bool Add(RaycastHit hit)
        {
            if(hit.collider==null || !hit.collider.enabled || hit.collider.isTrigger || hit.collider.GetComponentInParent<Health>()!=null) return false;
            Initialize(); int i=cursor++%Capacity; var t=hit.collider.transform;
            surfaces[i]=t; localPoints[i]=t.InverseTransformPoint(hit.point);
            localNormals[i]=t.localToWorldMatrix.transpose.MultiplyVector(hit.normal).normalized;
            born[i]=Time.time; angles[i]=(i*137.508f)%360;
            float size=.13f+(i%5)*.016f; marks[i].transform.localScale=new Vector3(size,size,1);
            properties.Clear(); properties.SetFloat("_Opacity",1); properties.SetFloat("_Seed",i*.731f);
            var renderer=hit.collider.GetComponent<Renderer>(); var m=renderer==null?null:renderer.sharedMaterial;
            properties.SetFloat("_Metal",m!=null && m.HasProperty("_Metallic") && m.GetFloat("_Metallic")>.35f?1:0);
            marks[i].SetPropertyBlock(properties); marks[i].enabled=true; Pose(i); return true;
        }
        void Pose(int i)
        {
            var t=surfaces[i]; var n=t.worldToLocalMatrix.transpose.MultiplyVector(localNormals[i]).normalized;
            var p=t.TransformPoint(localPoints[i]); float offset=Mathf.Abs(n.y)>.7f?.065f:.115f;
            marks[i].transform.SetPositionAndRotation(p+n*offset,Quaternion.LookRotation(n,Mathf.Abs(n.y)>.95f?Vector3.forward:Vector3.up)*Quaternion.Euler(0,0,angles[i]));
        }
        void LateUpdate()
        {
            for(int i=0;i<Capacity;i++)
            {
                if(marks[i]==null || !marks[i].enabled) continue;
                float age=Time.time-born[i];
                if(surfaces[i]==null || !surfaces[i].gameObject.activeInHierarchy || age>=90) { marks[i].enabled=false; continue; }
                Pose(i);
                if(age>80) { marks[i].GetPropertyBlock(properties); properties.SetFloat("_Opacity",(90-age)*.1f); marks[i].SetPropertyBlock(properties); }
            }
        }
        void OnDestroy()
        {
            if(Application.isPlaying) { if(material!=null) Destroy(material); if(mesh!=null) Destroy(mesh); }
            else { if(material!=null) DestroyImmediate(material); if(mesh!=null) DestroyImmediate(mesh); }
        }
    }
}
