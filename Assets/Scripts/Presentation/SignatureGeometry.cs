using UnityEngine;
using System.Collections.Generic;

namespace PulseDuel
{
    public static class SignatureGeometry
    {
        // 每个截面包含倒角切面。端盖与侧面使用独立顶点，保留干净的硬边。
        public static Mesh Shell(Vector4[] sections)
        {
            Vector2[] contour={new Vector2(-1,-.65f),new Vector2(-.7f,-1),new Vector2(.7f,-1),new Vector2(1,-.65f),new Vector2(1,.65f),new Vector2(.7f,1),new Vector2(-.7f,1),new Vector2(-1,.65f)};
            var vertices=new List<Vector3>();var triangles=new List<int>();
            for(int s=0;s<sections.Length-1;s++)for(int i=0;i<8;i++)
            {
                int j=(i+1)%8;int first=vertices.Count;
                vertices.Add(Point(sections[s],contour[i]));vertices.Add(Point(sections[s],contour[j]));vertices.Add(Point(sections[s+1],contour[j]));vertices.Add(Point(sections[s+1],contour[i]));
                triangles.AddRange(new[]{first,first+1,first+2,first,first+2,first+3});
            }
            for(int cap=0;cap<2;cap++)
            {
                var section=sections[cap==0?0:sections.Length-1];int center=vertices.Count;vertices.Add(new Vector3(0,section.y,section.x));
                for(int i=0;i<8;i++)vertices.Add(Point(section,contour[i]));
                for(int i=0;i<8;i++){int a=center+1+i,b=center+1+(i+1)%8;if(cap==0)triangles.AddRange(new[]{center,b,a});else triangles.AddRange(new[]{center,a,b});}
            }
            var mesh=new Mesh{name="Closed chamfered signature shell",vertices=vertices.ToArray(),triangles=triangles.ToArray()};mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        static Vector3 Point(Vector4 section,Vector2 p)=>new Vector3(p.x*section.z*.5f,section.y+p.y*section.w*.5f,section.x);
    }
}
