using UnityEngine;
using System.Collections.Generic;

namespace PulseDuel
{
    public static class PrecisionGeometry
    {
        // 由每个面 4×4 顶点构建真实倒角，光照由曲面法线连续变化。
        public static Mesh Box(Vector3 size)
        {
            var vertices=new List<Vector3>(); var normals=new List<Vector3>(); var triangles=new List<int>();
            Vector3 h=size*.5f; float bevel=Mathf.Min(.025f,Mathf.Min(size.x,Mathf.Min(size.y,size.z))*.18f);
            Vector3 core=h-Vector3.one*bevel;
            Vector3[] ns={Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
            foreach(var n in ns)
            {
                var u=Mathf.Abs(n.y)>.5f?Vector3.right:Vector3.up; var v=Vector3.Cross(n,u);
                float hn=Vector3.Dot(h,new Vector3(Mathf.Abs(n.x),Mathf.Abs(n.y),Mathf.Abs(n.z)));
                float hu=Vector3.Dot(h,new Vector3(Mathf.Abs(u.x),Mathf.Abs(u.y),Mathf.Abs(u.z)));
                float hv=Vector3.Dot(h,new Vector3(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z)));
                float[] xs={-hu,-hu+bevel,hu-bevel,hu}, ys={-hv,-hv+bevel,hv-bevel,hv}; int start=vertices.Count;
                for(int y=0;y<4;y++) for(int x=0;x<4;x++)
                {
                    var p=n*hn+u*xs[x]+v*ys[y]; var c=new Vector3(Mathf.Clamp(p.x,-core.x,core.x),Mathf.Clamp(p.y,-core.y,core.y),Mathf.Clamp(p.z,-core.z,core.z));
                    var normal=(p-c).normalized; vertices.Add(c+normal*bevel); normals.Add(normal);
                }
                for(int y=0;y<3;y++) for(int x=0;x<3;x++) { int a=start+y*4+x; triangles.AddRange(new[]{a,a+1,a+5,a,a+5,a+4}); }
            }
            var mesh=new Mesh {name="Machined bevel"}; mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetTriangles(triangles,0); mesh.RecalculateBounds(); return mesh;
        }
    }
}
