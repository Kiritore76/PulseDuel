using UnityEngine;
using System.Collections.Generic;

namespace PulseDuel
{
    public static class StreamlinedGeometry
    {
        // 连续椭圆截面放样，代替方块堆叠；截面逐渐收束且共享顶点以获得平滑法线。
        public static Mesh Loft(Vector3 size)
        {
            const int sides=32,rings=9;var vertices=new List<Vector3>();var indices=new List<int>();
            for(int ring=0;ring<rings;ring++)
            {
                float t=(float)ring/(rings-1);float taper=.42f+.58f*Mathf.Pow(Mathf.Sin(t*Mathf.PI),.3f);
                for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides;vertices.Add(new Vector3(Mathf.Cos(a)*size.x*.5f*taper,Mathf.Sin(a)*size.y*.5f*taper,(t-.5f)*size.z));}
            }
            for(int ring=0;ring<rings-1;ring++)for(int i=0;i<sides;i++){int a=ring*sides+i,b=ring*sides+(i+1)%sides;indices.AddRange(new[]{a,b,b+sides,a,b+sides,a+sides});}
            vertices.Add(Vector3.back*size.z*.5f);vertices.Add(Vector3.forward*size.z*.5f);
            for(int i=0;i<sides;i++){int j=(i+1)%sides;indices.AddRange(new[]{rings*sides,j,i,rings*sides+1,(rings-1)*sides+i,(rings-1)*sides+j});}
            var mesh=new Mesh{name="Swept aerodynamic shell",vertices=vertices.ToArray(),triangles=indices.ToArray()};mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}
