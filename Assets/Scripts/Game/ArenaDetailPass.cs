using UnityEngine;
using UnityEngine.Rendering;

namespace PulseDuel
{
    // Second art pass. Decorative additions stay on existing surfaces or outside the arena.
    public static class ArenaDetailPass
    {
        public const string RootName = "Industrial Detail v2";
        static Material ceramic, orange, steel, rubber, concrete, paint, violet, warm, dark;
        public static bool Apply(Transform environment)
        {
            if(environment == null || environment.Find(RootName) != null) return false;
            ceramic = Surface("Ceramic ivory",new Color(.69f,.72f,.68f),.12f,.34f,0);
            orange = Surface("Burnt orange enamel",new Color(.64f,.22f,.085f),.25f,.42f,1);
            steel = Surface("Brushed steel",new Color(.39f,.44f,.46f),.72f,.62f,2);
            rubber = Surface("Carbon grating",new Color(.12f,.14f,.15f),.1f,.24f,3);
            concrete = Surface("Basalt composite",new Color(.28f,.30f,.31f),.05f,.18f,4);
            paint = Surface("Safety ochre",new Color(.88f,.61f,.16f),.1f,.3f,1);
            dark = Surface("Equipment graphite",new Color(.19f,.23f,.25f),.4f,.4f,2);
            violet = Glow("Violet telemetry",new Color(.46f,.18f,.9f),2);
            warm = Glow("Warm white fixtures",new Color(1,.78f,.46f),2);
            var root=new GameObject(RootName).transform; root.SetParent(environment,false);
            foreach(var r in environment.GetComponentsInChildren<MeshRenderer>())
            {
                if(r.sharedMaterial==null) continue;
                string material=r.sharedMaterial.name, n=r.name;
if(material=="Ceramic ivory") r.sharedMaterial=ceramic;
                if(material=="Carbon grating") r.sharedMaterial=rubber;
                if(material=="Brushed steel") r.sharedMaterial=steel;
                if(material=="Equipment graphite") r.sharedMaterial=dark;
                if(material=="Burnt orange enamel") r.sharedMaterial=orange;
                if(material=="Titanium armor") r.sharedMaterial=n.Contains("Boundary")?dark:ceramic;
                if(material=="Graphite deck") r.sharedMaterial=n=="Floor"?concrete:rubber;
                if(material=="Petrol cargo") r.sharedMaterial=n.Contains("Cargo")?orange:dark;
                if(material=="Edge alloy") r.sharedMaterial=steel;
                if(n=="Armor panel") r.sharedMaterial=ceramic;
                // Remove the old full-field luminous grid in favour of local navigation marks.
                if(n=="Floor Guide" || n=="Deck seam") r.enabled=false;
                if(n=="Player Spawn Pad" || n=="Enemy Spawn Pad") r.sharedMaterial=rubber;
                if(n.Contains("Cargo") && r.GetComponent<BoxCollider>()!=null && r.GetComponent<BoxCollider>().enabled)
                    CargoHardware(r.transform,root);
            }
            for(int side=-1;side<=1;side+=2)
            {
                var z=side*30.9f;
                for(int i=0;i<5;i++)
                {
                    float x=-28+i*14;
                    Box(root,"Wall service cabinet",new Vector3(x,2.1f,z),new Vector3(2.5f,2.5f,.22f),dark);
                    Box(root,"Ivory access hatch",new Vector3(x,2.25f,z-side*.14f),new Vector3(2.2f,1.9f,.06f),ceramic);
                    for(int j=0;j<5;j++) Box(root,"Service louvers",new Vector3(x,1.6f+j*.17f,z-side*.19f),new Vector3(1.6f,.045f,.045f),rubber);
                    Box(root,"Status amber",new Vector3(x+.85f,2.9f,z-side*.2f),new Vector3(.1f,.22f,.04f),warm);
                    Box(root,"Perimeter task fixture",new Vector3(x,5,z),new Vector3(1.8f,.3f,.38f),steel);
                    Box(root,"Task lamp diffuser",new Vector3(x,4.82f,z-side*.04f),new Vector3(1.45f,.055f,.27f),warm);
                }
                // Two service conduits hug the fence, above player height.
                for(int j=0;j<2;j++)
                {
                    Pipe(root,new Vector3(-34,3.8f+j*.38f,z),new Vector3(34,3.8f+j*.38f,z),.09f,j==0?steel:orange);
                    for(int x=-33;x<=33;x+=6)
                        Box(root,"Pipe saddle",new Vector3(x,3.99f+j*.38f,z),new Vector3(.12f,.48f,.34f),dark);
                }
                // Flush roof vents do not introduce invisible obstacles on accessible rooftops.
                for(int i=0;i<3;i++) Vent(root,new Vector3(side*23+(i-1)*2.4f,3.685f,-side*9),2,3);
                Vent(root,environment.Find("Central Relay/"+CentralTower.Revision)!=null?new Vector3(side*4.4f,CentralTower.RoofHeight+.04f,-1.8f):new Vector3(side*5.5f,5.075f,3),2,3);
                // Large machinery remains beyond the original collision boundary.
                Reactor(root,new Vector3(side*41,0,-side*12));
                Gantry(root,new Vector3(side*43,0,side*3));
                for(int i=0;i<9;i++)
                {
                    var mark=Box(root,"Lane safety dash",new Vector3(side*32,.033f,-24+i*6),new Vector3(.22f,.016f,2),paint);
                    mark.localRotation=Quaternion.Euler(0,0,0);
                }
                // Striped pads sit in the existing clear spawn corners.
                var p=side<0?ArenaBuilder.PlayerSpawn:ArenaBuilder.EnemySpawn;
                for(int i=0;i<7;i++) Box(root,"Spawn pad hatch",new Vector3(p.x-1.5f+i*.5f,.035f,p.z-1.4f),new Vector3(.22f,.015f,.75f),paint).localRotation=Quaternion.Euler(0,30,0);
            }
            // Suspended segmented telemetry rings provide a central landmark above roof combat.
            float relayLift=environment.Find("Central Relay/"+CentralTower.Revision)!=null?CentralTower.RoofHeight-7.8f:0;
            Ring(root,new Vector3(0,11+relayLift,0),3.7f,.055f,violet,48);
            Ring(root,new Vector3(0,11.5f+relayLift,0),2.8f,.035f,steel,48);
            for(int i=0;i<4;i++)
            {
                float a=i*Mathf.PI*.5f;
                Box(root,"Hologram projector",new Vector3(Mathf.Cos(a)*3.7f,10.9f+relayLift,Mathf.Sin(a)*3.7f),new Vector3(.25f,.45f,.25f),steel);
            }
            AddReflection(root);
            return true;
        }
        static Material Surface(string name,Color color,float metallic,float smoothness,int style)
        {
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,color=color};
            const int n=256;
            var albedo=new Texture2D(n,n,TextureFormat.RGBA32,true,false){name=name+" microfinish",wrapMode=TextureWrapMode.Repeat,anisoLevel=4};
            var mask=new Texture2D(n,n,TextureFormat.RGBA32,true,true){name=name+" metal roughness",wrapMode=TextureWrapMode.Repeat,anisoLevel=4};
            var pixels=new Color[n*n]; var masks=new Color[n*n];
            for(int y=0;y<n;y++) for(int x=0;x<n;x++)
            {
                uint hash=unchecked((uint)(x*374761393+y*668265263+style*1274126177)); hash=(hash^(hash>>13))*1274126177u;
                float noise=(hash&1023)/1023f;
                float grain=style==2?Mathf.Sin(y*1.7f)*.035f:noise*.07f-.035f;
                bool seam=style==3&&(x%32<3||y%32<3);
                float value=seam?.43f:.88f+grain;
                if(style==4 && (x<2 || y<2)) value=.64f;
                // Small sparse scuffs break up perfect plastic highlights.
                if(y%61==2 && x%79<20) value*=.78f;
                pixels[y*n+x]=new Color(value,value,value,1);
                masks[y*n+x]=new Color(metallic,0,0,Mathf.Clamp01(smoothness+(noise-.5f)*.16f));
            }
            albedo.SetPixels(pixels); albedo.Apply(); mask.SetPixels(masks); mask.Apply();
            mat.SetTexture("_BaseMap",albedo); mat.SetTexture("_MetallicGlossMap",mask); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Metallic",metallic); mat.SetFloat("_Smoothness",1);
            if(style==4) mat.SetTextureScale("_BaseMap",new Vector2(28,24));
            return mat;
        }
        static Material Glow(string name,Color color,float strength)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,color=color};
            m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive; m.SetColor("_EmissionColor",color*strength); return m;
        }
        static Transform Box(Transform root,string name,Vector3 p,Vector3 s,Material m)
        {
            var go=ArenaBuilder.Box(name,root,p,s,m); go.GetComponent<Collider>().enabled=false; return go.transform;
        }
        static Transform Group(Transform root,string name,Vector3 p)
        { var t=new GameObject(name).transform; t.SetParent(root,false); t.localPosition=p; return t; }
        static void Pipe(Transform root,Vector3 a,Vector3 b,float radius,Material mat)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name="Service conduit"; go.transform.SetParent(root,false);
            go.transform.localPosition=(a+b)*.5f; go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized);
            go.transform.localScale=new Vector3(radius*2,(b-a).magnitude*.5f,radius*2);
            go.GetComponent<Collider>().enabled=false; go.GetComponent<Renderer>().sharedMaterial=mat;
        }
        static void Ring(Transform root,Vector3 p,float radius,float thickness,Material mat,int count)
        {
            for(int i=0;i<count;i++)
            {
                float a=i*Mathf.PI*2/count,b=(i+.78f)*Mathf.PI*2/count;
                Pipe(root,p+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius),p+new Vector3(Mathf.Cos(b)*radius,0,Mathf.Sin(b)*radius),thickness,mat);
            }
        }
        static void Vent(Transform root,Vector3 p,float w,float d)
        {
            var t=Group(root,"Flush ventilation cassette",p);
            Box(t,"Vent rim",Vector3.zero,new Vector3(w,.045f,d),steel);
            Box(t,"Recessed grille",new Vector3(0,.025f,0),new Vector3(w-.15f,.015f,d-.15f),rubber);
            for(int i=0;i<12;i++) Box(t,"Vent blade",new Vector3(0,.04f,-d*.43f+i*d*.078f),new Vector3(w-.25f,.02f,.055f),dark);
        }
        static void CargoHardware(Transform source,Transform root)
        {
            var t=Group(root,"Cargo locking hardware",Vector3.zero); t.position=source.position; t.rotation=source.rotation; var s=source.lossyScale;
            for(int side=-1;side<=1;side+=2)
            {
                Box(t,"Painted cargo band",new Vector3(0,s.y*.28f,side*(s.z*.5f+.04f)),new Vector3(s.x*.94f,.32f,.035f),ceramic);
                for(int j=-1;j<=1;j+=2)
                {
                    Pipe(t,new Vector3(j*(s.x*.5f-.3f),-s.y*.43f,side*(s.z*.5f+.13f)),new Vector3(j*(s.x*.5f-.3f),s.y*.43f,side*(s.z*.5f+.13f)),.045f,steel);
                    Box(t,"Locking handle",new Vector3(j*(s.x*.5f-.3f),-.25f,side*(s.z*.5f+.2f)),new Vector3(.32f,.12f,.08f),paint);
                }
            }
        }
        static void Reactor(Transform root,Vector3 p)
        {
            var t=Group(root,"Exterior cooling station",p);
            Box(t,"Reactor base",new Vector3(0,.6f,0),new Vector3(6,1.2f,8),dark);
            for(int i=-1;i<=1;i+=2)
            {
                Pipe(t,new Vector3(i*1.5f,1,0),new Vector3(i*1.5f,7,0),1,ceramic);
                Ring(t,new Vector3(i*1.5f,2.2f,0),1.04f,.12f,orange,24);
                Ring(t,new Vector3(i*1.5f,5.8f,0),1.04f,.08f,warm,24);
                Pipe(t,new Vector3(i*1.5f,7,0),new Vector3(i*1.5f,9,0),.25f,steel);
            }
            Box(t,"Station access panel",new Vector3(0,2.5f,-1.5f),new Vector3(1.2f,2,.3f),orange);
        }
        static void Gantry(Transform root,Vector3 p)
        {
            var t=Group(root,"Exterior maintenance gantry",p);
            for(int side=-1;side<=1;side+=2)
            {
                Box(t,"Gantry upright",new Vector3(0,7,side*6),new Vector3(.6f,14,.8f),orange);
                Box(t,"Gantry footing",new Vector3(0,.4f,side*6),new Vector3(3,.8f,3),dark);
            }
            Box(t,"Gantry crossbeam",new Vector3(0,14,0),new Vector3(1.2f,1,14),paint);
            Pipe(t,new Vector3(0,13.5f,0),new Vector3(0,10,0),.045f,steel);
            Box(t,"Suspended hoist",new Vector3(0,9.8f,0),new Vector3(.9f,.7f,.9f),dark);
        }
        static void AddReflection(Transform root)
        {
            // A small deterministic studio cubemap supplies broad specular reflections without a per-frame capture.
            const int n=32; var cube=new Cubemap(n,TextureFormat.RGBAHalf,true){name="Arena sky reflection"};
            for(int f=0;f<6;f++)
            {
                var pixels=new Color[n*n];
                for(int y=0;y<n;y++) for(int x=0;x<n;x++)
                {
                    float u=2*(x+.5f)/n-1,v=2*(y+.5f)/n-1;
                    Vector3 d=f==0?new Vector3(1,-v,-u):f==1?new Vector3(-1,-v,u):f==2?new Vector3(u,1,v):f==3?new Vector3(u,-1,-v):f==4?new Vector3(u,-v,1):new Vector3(-u,-v,-1);
                    d.Normalize(); float t=Mathf.Clamp01(d.y*.5f+.5f);
                    Color c=Color.Lerp(new Color(.07f,.08f,.09f),new Color(.55f,.65f,.72f),t);
                    c+=new Color(1,.85f,.65f)*Mathf.Pow(Mathf.Max(0,Vector3.Dot(d,new Vector3(-.4f,.8f,-.2f).normalized)),24)*1.4f;
                    pixels[y*n+x]=c;
                }
                cube.SetPixels(pixels,(CubemapFace)f);
            }
            cube.Apply();
            var go=new GameObject("Local metal reflections"); go.transform.SetParent(root,false); go.transform.localPosition=new Vector3(0,5,0);
            var probe=go.AddComponent<ReflectionProbe>(); probe.mode=ReflectionProbeMode.Custom; probe.customBakedTexture=cube;
            probe.size=new Vector3(160,80,160); probe.intensity=.75f; probe.boxProjection=false; probe.blendDistance=8;
        }
    }
}
