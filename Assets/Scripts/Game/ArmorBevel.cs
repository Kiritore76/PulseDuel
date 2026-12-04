using System.Collections.Generic;
using UnityEngine;

namespace PulseDuel
{
    // Chamfer the visual mesh inside the original box. Physics continues to use the original collider.
    public static class ArmorBevel
    {
        public static Mesh Create(Vector3 size)
        {
            var h=size*.5f; float b=Mathf.Min(.075f,Mathf.Min(h.x,Mathf.Min(h.y,h.z))*.3f);
            var vertices=new List<Vector3>(); var triangles=new List<int>(); var uv=new List<Vector2>();
            System.Action<Vector3[]> face=points=>
            {
                var normal=Vector3.Cross(points[1]-points[0],points[2]-points[0]);
                var center=Vector3.zero; foreach(var p in points) center+=p;
                if(Vector3.Dot(normal,center)<0) System.Array.Reverse(points);
                int start=vertices.Count;
                foreach(var p in points)
                {
                    vertices.Add(new Vector3(p.x/size.x,p.y/size.y,p.z/size.z));
                    var n=normal.normalized;
                    uv.Add(Mathf.Abs(n.y)>.7f?new Vector2(p.x,p.z):Mathf.Abs(n.x)>.7f?new Vector2(p.z,p.y):new Vector2(p.x,p.y));
                }
                for(int i=1;i<points.Length-1;i++) triangles.AddRange(new[]{start,start+i,start+i+1});
            };
            for(int axis=0;axis<3;axis++)
            {
                int u=(axis+1)%3,v=(axis+2)%3;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var points=new Vector3[4]; int[] a={-1,1,1,-1},c={-1,-1,1,1};
                    for(int i=0;i<4;i++) { var p=Vector3.zero; p[axis]=sign*h[axis]; p[u]=a[i]*(h[u]-b); p[v]=c[i]*(h[v]-b); points[i]=p; }
                    face(points);
                }
                for(int su=-1;su<=1;su+=2) for(int sv=-1;sv<=1;sv+=2)
                {
                    var points=new Vector3[4];
                    for(int i=0;i<4;i++) { var p=Vector3.zero; p[axis]=(i<2?-1:1)*(h[axis]-b); bool first=i==0||i==3;
                        p[u]=su*(h[u]-(first?0:b)); p[v]=sv*(h[v]-(first?b:0)); points[i]=p; }
                    face(points);
                }
            }
            for(int x=-1;x<=1;x+=2) for(int y=-1;y<=1;y+=2) for(int z=-1;z<=1;z+=2)
            {
                var corner=new Vector3(x*(h.x-b),y*(h.y-b),z*(h.z-b));
                face(new[]{corner+new Vector3(x*b,0,0),corner+new Vector3(0,y*b,0),corner+new Vector3(0,0,z*b)});
            }
            var mesh=new Mesh { name="Chamfered armor", vertices=vertices.ToArray(),triangles=triangles.ToArray(),uv=uv.ToArray() };
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds(); return mesh;
        }
    }
}
