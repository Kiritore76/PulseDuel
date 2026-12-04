using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PulseDuel
{
    // Editable mesh paint: no text/font dependency, texture atlas, or gameplay colliders.
    public static class ArenaGraffiti
    {
        public const string RootName="Surface Stories v3";
        public const string Revision="Surface finish tower v5";
        public static bool Apply(Transform environment)
        {
            if(environment==null) return false;
            var existing=environment.Find(RootName);
            if(existing!=null)
            {
                var taskTransform=existing.Find("Hangar paint task light");
                var task=taskTransform==null?null:taskTransform.GetComponent<Light>();
                if(task!=null && !Mathf.Approximately(task.intensity,3))
                { task.intensity=3; task.spotAngle=120; task.innerSpotAngle=40; return true; }
                return false;
            }
            var root=new GameObject(RootName).transform; root.SetParent(environment,false);
            new GameObject(Revision).transform.SetParent(root,false);
            var chalk=Paint("Worn ivory spray",new Color(.79f,.79f,.68f));
            var coral=Paint("Vermilion spray",new Color(.72f,.22f,.12f));
            var teal=Paint("Faded turquoise spray",new Color(.38f,.69f,.62f));
            var shadow=Paint("Paint charcoal",new Color(.075f,.09f,.095f));
            var alloy=Paint("Fastener steel",new Color(.26f,.29f,.29f),.65f);
            Tag(root,"SDU relay wall tag",new Vector3(-5.45f,1.65f,-6.69f),Quaternion.Euler(0,180,0),1.05f,chalk,coral,teal,shadow,71);
            Tag(root,"SDU hangar wall tag",new Vector3(-28.69f,1.7f,9.5f),Quaternion.Euler(0,-90,0),.88f,chalk,teal,coral,shadow,205);
            FloorArt(root,new Vector3(6,.042f,-11.2f),-18,teal,chalk,coral,318);
            FloorArt(root,new Vector3(-31,.042f,-13.5f),65,chalk,teal,coral,682);
            var wear=new Brush(329);
            for(int i=0;i<18;i++)
            {
                float x=-3+i*.31f;
                wear.Stroke(new[]{new Vector2(x,-.14f),new Vector2(x+.08f,.1f)},.015f);
            }
            Place(root,"Threshold scuffs",wear,shadow,new Vector3(0,.043f,-6.9f),Quaternion.Euler(-90,0,0),1);
            Hardware(environment,root,alloy,shadow);
            var fixture=ArenaBuilder.Box("Hangar tag inspection lamp",root,new Vector3(-28.85f,3.15f,9.5f),new Vector3(.35f,.18f,.9f),alloy);
            fixture.GetComponent<Collider>().enabled=false;
            var light=new GameObject("Hangar paint task light").AddComponent<Light>(); light.transform.SetParent(root,false);
            light.transform.localPosition=new Vector3(-29.1f,3.1f,9.5f);
            light.transform.LookAt(root.TransformPoint(new Vector3(-28.67f,1.5f,9.5f)));
            light.type=LightType.Spot; light.color=new Color(.78f,.92f,1); light.intensity=3; light.range=5;
            light.spotAngle=120; light.innerSpotAngle=40; light.shadows=LightShadows.None;
            return true;
        }
        static Material Paint(string name,Color color,float metal=0)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,color=color};
            m.SetFloat("_Metallic",metal); m.SetFloat("_Smoothness",metal>0?.45f:.16f);
            m.SetFloat("_Cull",0); return m;
        }
        static void Tag(Transform root,string name,Vector3 position,Quaternion rotation,float scale,
            Material main,Material offset,Material accent,Material dark,int seed)
        {
            var group=new GameObject(name).transform; group.SetParent(root,false); group.localPosition=position; group.localRotation=rotation; group.localScale=new Vector3(-scale,scale,scale);
            var back=new Brush(seed); Letters(back,.21f); Place(group,"Offset spray shadow",back,dark,new Vector3(.045f,-.028f,0),Quaternion.identity,1);
            var shift=new Brush(seed); Letters(shift,.16f); Place(group,"Misregistered colour",shift,offset,new Vector3(-.048f,.025f,.003f),Quaternion.identity,1);
            var paint=new Brush(seed); Letters(paint,.115f); paint.Spray(230); Place(group,"Hand sprayed SDU",paint,main,new Vector3(0,0,.006f),Quaternion.identity,1);
            var accents=new Brush(seed+7);
            accents.Stroke(new[]{new Vector2(-1.9f,-.62f),new Vector2(-.7f,-.54f),new Vector2(.6f,-.59f),new Vector2(1.73f,-.46f)},.04f);
            accents.Stroke(new[]{new Vector2(-2.1f,.45f),new Vector2(-1.85f,.65f)},.055f);
            accents.Stroke(new[]{new Vector2(1.72f,.35f),new Vector2(2.02f,.61f)},.045f);
            accents.Stroke(new[]{new Vector2(.1f,.7f),new Vector2(.7f,.76f)},.028f);
            accents.Stroke(new[]{new Vector2(-1.65f,-.47f),new Vector2(-1.66f,-.68f)},.025f);
            accents.Stroke(new[]{new Vector2(.25f,-.45f),new Vector2(.27f,-.74f)},.018f);
            Place(group,"Glitch slashes and drips",accents,accent,new Vector3(0,0,.009f),Quaternion.identity,1);
        }
        static void Letters(Brush brush,float width)
        {
            // Slanted, open angular strokes retain readable S / D / U letterforms.
            brush.Stroke(new[]{new Vector2(-.84f,.47f),new Vector2(-1.5f,.51f),new Vector2(-1.79f,.29f),new Vector2(-1.66f,.02f),new Vector2(-1.03f,-.05f),new Vector2(-.91f,-.28f),new Vector2(-1.18f,-.48f),new Vector2(-1.85f,-.43f)},width);
            brush.Stroke(new[]{new Vector2(-.6f,-.49f),new Vector2(-.4f,.5f),new Vector2(.04f,.48f),new Vector2(.4f,.26f),new Vector2(.29f,-.2f),new Vector2(-.03f,-.47f),new Vector2(-.6f,-.49f)},width);
            brush.Stroke(new[]{new Vector2(.76f,.51f),new Vector2(.62f,-.22f),new Vector2(.83f,-.48f),new Vector2(1.31f,-.44f),new Vector2(1.54f,-.18f),new Vector2(1.7f,.6f)},width);
        }
        static void FloorArt(Transform root,Vector3 position,float yaw,Material main,Material accent,Material red,int seed)
        {
            var t=new GameObject("Worn orbital floor graffiti").transform; t.SetParent(root,false); t.localPosition=position;
            t.localRotation=Quaternion.Euler(-90,yaw,0);
            var ring=new Brush(seed);
            for(int i=0;i<12;i++)
            {
                if(i==2||i==6||i==9) continue;
                float a=i*Mathf.PI/6,b=a+.32f;
                ring.Stroke(new[]{new Vector2(Mathf.Cos(a),Mathf.Sin(a))*1.15f,new Vector2(Mathf.Cos(b),Mathf.Sin(b))*1.15f},.065f);
            }
            ring.Stroke(new[]{new Vector2(-.9f,-.45f),new Vector2(.45f,.9f)},.075f);
            ring.Stroke(new[]{new Vector2(.0f,.81f),new Vector2(.49f,.92f),new Vector2(.42f,.42f)},.065f);
            Place(t,"Broken orbit stencil",ring,main,Vector3.zero,Quaternion.identity,1);
            var lightning=new Brush(seed+2);
            lightning.Stroke(new[]{new Vector2(-.1f,.56f),new Vector2(-.42f,.0f),new Vector2(.25f,.05f),new Vector2(.05f,-.59f)},.09f);
            Place(t,"Hand painted energy glyph",lightning,accent,new Vector3(0,0,.003f),Quaternion.identity,1);
            var ticks=new Brush(seed+3);
            ticks.Stroke(new[]{new Vector2(.87f,-.81f),new Vector2(1.3f,-.68f)},.065f);
            ticks.Stroke(new[]{new Vector2(1.03f,-1.02f),new Vector2(1.46f,-.89f)},.045f);
            Place(t,"Loose orange marks",ticks,red,new Vector3(0,0,.006f),Quaternion.identity,1);
        }
        static void Hardware(Transform environment,Transform root,Material alloy,Material shadow)
        {
            // Consolidate all visible panel fasteners into two meshes rather than hundreds of objects.
            var bolts=new Brush(91); var slots=new Brush(92);
            foreach(var r in environment.GetComponentsInChildren<MeshRenderer>())
            {
                if(r.name!="Armor panel") continue;
                var s=r.transform.lossyScale; bool alongX=s.x>s.z;
                float w=alongX?s.x:s.z;
                var normal=r.transform.TransformDirection(alongX?Vector3.forward:Vector3.right);
                var center=r.transform.position;
                // Paint the outward-facing side of each cladding panel.
                var groupCenter=r.transform.parent.position;
                var direction=center-groupCenter;
                if(Vector3.Dot(normal,direction)<0) normal=-normal;
                var tangent=r.transform.TransformDirection(alongX?Vector3.right:Vector3.forward);
                for(int side=-1;side<=1;side+=2) for(int up=-1;up<=1;up+=2)
                {
                    Vector3 p=center+tangent*side*(w*.5f-.12f)+Vector3.up*up*(s.y*.5f-.18f)+normal*.035f;
                    bolts.Disc3D(p,normal,.032f);
                    slots.Line3D(p+normal*.002f-tangent*.019f,p+normal*.002f+tangent*.019f,normal,.006f);
                }
            }
            Place(root,"Panel fasteners",bolts,alloy,Vector3.zero,Quaternion.identity,1);
            Place(root,"Fastener slots",slots,shadow,Vector3.zero,Quaternion.identity,1);
        }
        static void Place(Transform parent,string name,Brush brush,Material material,Vector3 position,Quaternion rotation,float scale)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)); go.transform.SetParent(parent,false);
            go.transform.localPosition=position; go.transform.localRotation=rotation; go.transform.localScale=Vector3.one*scale;
            go.GetComponent<MeshFilter>().sharedMesh=brush.Mesh(name);
            var renderer=go.GetComponent<MeshRenderer>(); renderer.sharedMaterial=material; renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        sealed class Brush
        {
            readonly List<Vector3> vertices=new List<Vector3>(); readonly List<int> indices=new List<int>();
            readonly List<Vector2> samples=new List<Vector2>(); readonly System.Random random;
            public Brush(int seed) { random=new System.Random(seed); }
            float Rand(float low,float high) => low+(high-low)*(float)random.NextDouble();
            void Triangle(Vector3 a,Vector3 b,Vector3 c)
            { int i=vertices.Count; vertices.Add(a); vertices.Add(b); vertices.Add(c); indices.Add(i); indices.Add(i+1); indices.Add(i+2); }
            public void Stroke(Vector2[] path,float width)
            {
                for(int i=1;i<path.Length;i++)
                {
                    Vector2 a=path[i-1],b=path[i]; var normal=new Vector2(-(b-a).y,(b-a).x).normalized;
                    int count=Mathf.Max(3,Mathf.CeilToInt(Vector2.Distance(a,b)*26));
                    for(int k=0;k<count;k++)
                    {
                        // Sparse gaps and irregular edges read as worn paint at close distance.
                        if(random.NextDouble()<.035) continue;
                        var p=Vector2.Lerp(a,b,(float)k/count); var q=Vector2.Lerp(a,b,(float)(k+1)/count);
                        float r=width*Rand(.35f,.62f),s=width*Rand(.35f,.62f);
                        Triangle(p-normal*r,q-normal*s,p+normal*r); Triangle(p+normal*r,q-normal*s,q+normal*s);
                        samples.Add(p);
                    }
                }
            }
            public void Spray(int count)
            {
                if(samples.Count==0) return;
                for(int i=0;i<count;i++)
                {
                    var p=samples[random.Next(samples.Count)]+new Vector2(Rand(-.14f,.14f),Rand(-.14f,.14f)); float r=Rand(.003f,.014f);
                    Triangle(p+new Vector2(-r,-r),p+new Vector2(r,-r*.4f),p+new Vector2(0,r));
                }
            }
            public void Disc3D(Vector3 p,Vector3 normal,float radius)
            {
                var u=Vector3.Cross(normal,Vector3.up).normalized; var v=Vector3.Cross(normal,u).normalized;
                for(int i=0;i<6;i++) Triangle(p,p+(u*Mathf.Cos(i*Mathf.PI/3)+v*Mathf.Sin(i*Mathf.PI/3))*radius,p+(u*Mathf.Cos((i+1)*Mathf.PI/3)+v*Mathf.Sin((i+1)*Mathf.PI/3))*radius);
            }
            public void Line3D(Vector3 a,Vector3 b,Vector3 normal,float width)
            {
                var n=Vector3.Cross(b-a,normal).normalized*width*.5f;
                Triangle(a-n,a+n,b-n); Triangle(a+n,b+n,b-n);
            }
            public Mesh Mesh(string name)
            {
                var mesh=new Mesh{name=name,indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.SetVertices(vertices); mesh.SetTriangles(indices,0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
            }
        }
    }
}
