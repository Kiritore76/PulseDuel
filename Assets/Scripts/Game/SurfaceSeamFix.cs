using System.Collections.Generic;
using UnityEngine;

namespace PulseDuel
{
    // 消除可见面的面积重叠，而非依靠很小的偏移掩盖 Z-fighting。碰撞与导航源不变。
    public sealed class SurfaceSeamFix : MonoBehaviour
    {
        readonly List<Mesh> owned=new List<Mesh>();
        [SerializeField] bool stairFixed,brickFixed;
        public bool StairFixed=>stairFixed;
        public bool BrickFixed=>brickFixed;
        static SurfaceSeamFix Mark(GameObject target)
        {var marker=target.GetComponent<SurfaceSeamFix>();return marker!=null?marker:target.AddComponent<SurfaceSeamFix>();}
        static Mesh Clone(Transform environment,MeshFilter filter,string name)
        {
            var mesh=Instantiate(filter.sharedMesh);mesh.name=name;filter.sharedMesh=mesh;
            if(Application.isPlaying)
            {
                var owner=environment.GetComponent<SurfaceSeamFix>();if(owner==null)owner=environment.gameObject.AddComponent<SurfaceSeamFix>();owner.owned.Add(mesh);
            }
            return mesh;
        }
        public static bool Ensure(Transform environment)
        {
            if(environment==null)return false;bool changed=false;
            foreach(var filter in environment.GetComponentsInChildren<MeshFilter>())
            {
                if(filter.name!="Interior Stair 24" || filter.sharedMesh==null || filter.GetComponent<SurfaceSeamFix>()?.stairFixed==true)continue;
                var step=filter.transform;var mesh=Clone(environment,filter,"Stair landing seam safe");var vertices=mesh.vertices;
                // 所有楼梯均在局部 +Z 方向上升；楼板洞口边界为世界 Z ±6.05。
                float sign=Mathf.Sign(step.forward.z);var end=step.position;end.z=sign*6.05f;
                float cutoff=step.InverseTransformPoint(end).z;
                for(int i=0;i<vertices.Length;i++)vertices[i].z=Mathf.Min(vertices[i].z,cutoff);
                mesh.vertices=vertices;mesh.RecalculateBounds();Mark(filter.gameObject).stairFixed=true;changed=true;
            }
            foreach(var surface in environment.GetComponentsInChildren<ClimbableSurface>())
            {
                var body=surface.GetComponent<BoxCollider>();var filter=surface.GetComponent<MeshFilter>();
                if(body==null || filter==null || filter.sharedMesh==null || filter.GetComponent<SurfaceSeamFix>()?.brickFixed==true)continue;
                Transform cap=null;
                foreach(Transform t in surface.transform.parent)
                    if(t.name=="Stone top cap" && Mathf.Abs(t.localPosition.x-surface.transform.localPosition.x)<.001f &&
                        Mathf.Abs(t.localPosition.z-surface.transform.localPosition.z)<.001f){cap=t;break;}
                if(cap==null)continue; // 集装箱采用自身屋面，不添加石盖。
                const float thickness=.08f;var size=surface.transform.localScale;
                cap.localPosition=surface.transform.localPosition+Vector3.up*(size.y*.5f-thickness*.5f);
                cap.localScale=new Vector3(size.x,thickness,size.z);
                var mesh=Clone(environment,filter,"Brick cap seam safe");var vertices=mesh.vertices;var normals=mesh.normals;var uv=mesh.uv;
                float cutoff=.5f-thickness/size.y;
                for(int i=0;i<vertices.Length;i++)
                {
                    float old=vertices[i].y;vertices[i].y=Mathf.Min(old,cutoff);
                    if(Mathf.Abs(normals[i].y)<.5f)uv[i].y+=(vertices[i].y-old)*size.y*.5f;
                }
                var triangles=new List<int>();var source=mesh.triangles;
                for(int i=0;i<source.Length;i+=3)
                    if(!(normals[source[i]].y>.9f && normals[source[i+1]].y>.9f && normals[source[i+2]].y>.9f))
                    {triangles.Add(source[i]);triangles.Add(source[i+1]);triangles.Add(source[i+2]);}
                mesh.vertices=vertices;mesh.uv=uv;mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();mesh.RecalculateTangents();Mark(filter.gameObject).brickFixed=true;changed=true;
            }
            // 集装箱上缘框与箱顶原来有 1.5 厘米的共面交叠，改为仅在边界接合。
            foreach(var filter in environment.GetComponentsInChildren<MeshFilter>())
            {
                if(filter.name!="Container long frame")continue;
                var shell=filter.transform.parent.Find("Container collision shell");if(shell==null)continue;
                var p=filter.transform.localPosition;float z=Mathf.Sign(p.z)*(shell.localScale.z*.5f+filter.transform.localScale.z*.5f);
                if(Mathf.Abs(p.z-z)<.0001f)continue;p.z=z;filter.transform.localPosition=p;changed=true;
            }
            return changed;
        }
        void OnDestroy(){foreach(var mesh in owned)if(mesh!=null)Destroy(mesh);}
    }
}
