using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PulseDuel
{
    // Visual-only dressing: every added primitive has its collider disabled.
    public static class ArenaArt
    {
        public const string RootName = "Sci Fi Art v1";
        static Material armor, deck, cargo, trim, cyan, amber, skyline;
        public static bool Apply(Transform environment)
        {
            if (environment == null || environment.Find(RootName) != null) return false;
            armor = Material("Titanium armor", new Color(.19f,.27f,.32f), .65f, .38f);
            deck = Material("Graphite deck", new Color(.16f,.21f,.25f), .45f, .32f);
            cargo = Material("Petrol cargo", new Color(.09f,.23f,.28f), .55f, .36f);
            trim = Material("Edge alloy", new Color(.32f,.42f,.46f), .8f, .5f);
            cyan = Material("Cyan guidance", new Color(.025f,.75f,.9f), .2f,.4f, 3);
            amber = Material("Amber hazard", new Color(1,.24f,.035f), .2f,.4f, 2.5f);
            skyline = Material("Distant city", new Color(.065f,.10f,.14f), .2f,.25f);
            var root = new GameObject(RootName).transform; root.SetParent(environment, false);
            // Snapshot before adding decoration; retain all gameplay colliders and dimensions.
            foreach (var r in environment.GetComponentsInChildren<MeshRenderer>())
            {
                var tower=environment.Find("Central Relay");
                if(tower!=null && tower.Find(CentralTower.Revision)!=null && r.transform.IsChildOf(tower)) continue;
                string n = r.name;
                if (n.Contains("Light") || n.Contains("Accent") || n.Contains("Guide") || n.Contains("Spawn Pad"))
                { r.sharedMaterial = cyan; continue; }
                if (n.Contains("Navigation")) continue;
                r.sharedMaterial = n == "Floor" || n.Contains("Floor") || n.Contains("Roof") || n.Contains("Ramp") || n.Contains("Skywalk") ? deck :
                    n.Contains("Cargo") || n.Contains("Cover") || n.Contains("Console") ? cargo : armor;
                if (n.Contains("Boundary")) r.sharedMaterial = deck;
                if (n.Contains("Cargo") || n.Contains("Blast Wall") || n.Contains("Shell"))
                    r.GetComponent<MeshFilter>().sharedMesh = ArmorBevel.Create(r.transform.lossyScale);
                if (n.Contains("Cargo")) DressCargo(r.transform, root);
                if (n.Contains("Shell") || n.Contains("Door Wing") || n.Contains("Blast Wall")) DressWall(r.transform, root);
                if (n.Contains("Roof Access") || n.Contains("Hangar Ramp") || n.Contains("Skywalk"))
                    EdgeStrips(r.transform, root);
            }
            // A restrained floor panel pattern keeps silhouettes and targets readable.
            for (int x = -34; x <= 34; x += 4)
                Box(root,"Deck seam",new Vector3(x,.014f,0),new Vector3(.025f,.012f,62),trim);
            for (int z = -30; z <= 30; z += 4)
                Box(root,"Deck seam",new Vector3(0,.014f,z),new Vector3(70,.012f,.025f),trim);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int z = -27; z <= 27; z += 3)
                    Box(root,"Flank guidance",new Vector3(s*32,.035f,z),new Vector3(.12f,.025f,1.8f),cyan);
                for (int x = -30; x <= 30; x += 6)
                {
                    Box(root,"Perimeter buttress",new Vector3(x,4,s*31.42f),new Vector3(.25f,8,.16f),trim);
                    Box(root,"Perimeter beacon",new Vector3(x,6.8f,s*31.3f),new Vector3(.1f,1.5f,.08f),cyan);
                }
                Box(root,"Perimeter crown",new Vector3(0,8.05f,s*32),new Vector3(73,.14f,1.2f),trim);
                Box(root,"Perimeter light",new Vector3(s*35.4f,.3f,0),new Vector3(.06f,.15f,62),cyan);
                // Towers sit outside the playable fence; they are distant industrial landmarks.
                Tower(root,new Vector3(s*40,0,s*21));
                for (int i = 0; i < 10; i++)
                {
                    float h = 9 + Mathf.Abs(Mathf.Sin(i*7.31f+s))*22;
                    var p = new Vector3(-63+i*14,h*.5f,s*(61+(i%3)*9));
                    Box(root,"City silhouette",p,new Vector3(7+(i%3)*2,h,8),skyline);
                    for (int y = 4; y < h-2; y += 4)
                        Box(root,"City window band",new Vector3(p.x,y,p.z-s*4.02f),new Vector3(4,.08f,.03f),cyan);
                }
                Point(root,new Vector3(s*22,5,s*18),new Color(1,.3f,.08f),5,12);
            }
            for (int i = 0; i < 9; i++)
            {
                var stripe = Box(root,"Low passage warning",new Vector3(-1.75f+i*.44f,1.71f,-12),new Vector3(.18f,.025f,2.1f),amber);
                stripe.localRotation = Quaternion.Euler(0,-22,0);
            }
            Box(root,"Passage entrance",new Vector3(0,1.46f,-13.23f),new Vector3(3.8f,.09f,.035f),amber);
            Point(root,new Vector3(0,.6f,-13.4f),new Color(1,.3f,.06f),2,5);
            ConfigureLighting(environment);
            return true;
        }
        static Material Material(string name, Color color, float metal, float smooth, float emission = 0)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
            m.SetFloat("_Metallic",metal); m.SetFloat("_Smoothness",smooth);
            if (emission > 0) { m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",color*emission); }
            return m;
        }
        static Transform Box(Transform parent,string name,Vector3 p,Vector3 size,Material m)
        {
            var go = ArenaBuilder.Box(name,parent,p,size,m);
            go.GetComponent<Collider>().enabled = false;
            return go.transform;
        }
        static Transform Frame(Transform source,Transform root)
        {
            var g = new GameObject(source.name+" cladding").transform; g.SetParent(root,false);
            g.position = source.position; g.rotation = source.rotation; return g;
        }
        static void DressCargo(Transform source,Transform root)
        {
            var frame = Frame(source,root); var s = source.lossyScale;
            for (int side = -1; side <= 1; side += 2)
            {
                for (float x = -s.x*.5f+.35f; x < s.x*.5f; x += .65f)
                    Box(frame,"Container rib",new Vector3(x,0,side*(s.z*.5f+.025f)),new Vector3(.08f,s.y-.2f,.055f),trim);
                Box(frame,"Container rim",new Vector3(0,s.y*.5f-.1f,side*(s.z*.5f+.06f)),new Vector3(s.x,.14f,.12f),trim);
                Box(frame,"Cargo ID light",new Vector3(-s.x*.3f,.3f,side*(s.z*.5f+.1f)),new Vector3(.65f,.12f,.03f),amber);
            }
        }
        static void DressWall(Transform source,Transform root)
        {
            var frame = Frame(source,root); var s = source.lossyScale;
            bool alongX = s.x >= s.z; float length = alongX ? s.x : s.z;
            for (int side = -1; side <= 1; side += 2)
                for (float t = -length*.5f+.9f; t < length*.5f; t += 1.8f)
                {
                    var p = alongX ? new Vector3(t,0,side*(s.z*.5f+.025f)) : new Vector3(side*(s.x*.5f+.025f),0,t);
                    Box(frame,"Armor panel",p,alongX ? new Vector3(1.68f,s.y-.16f,.04f) : new Vector3(.04f,s.y-.16f,1.68f),armor);
                    p.y = s.y*.5f-.3f;
                    Box(frame,"Panel light seam",p+(alongX?Vector3.forward:Vector3.right)*side*.025f,
                        alongX?new Vector3(1.3f,.035f,.025f):new Vector3(.025f,.035f,1.3f),cyan);
                }
        }
        static void EdgeStrips(Transform source,Transform root)
        {
            var frame = Frame(source,root); var s = source.lossyScale;
            for (int side = -1; side <= 1; side += 2)
                Box(frame,"Route edge light",new Vector3(side*(s.x*.5f-.12f),s.y*.5f+.018f,0),new Vector3(.07f,.025f,s.z-.15f),cyan);
        }
        static void Tower(Transform root,Vector3 p)
        {
            var t = new GameObject("Exterior signal tower").transform; t.SetParent(root,false); t.localPosition=p;
            Box(t,"Tower plinth",new Vector3(0,1,0),new Vector3(6,2,6),deck);
            Box(t,"Tower shaft",new Vector3(0,9,0),new Vector3(3,16,3),armor);
            for (int s = -1; s <= 1; s += 2)
                Box(t,"Vertical beacon",new Vector3(s*1.53f,9,-1.53f),new Vector3(.1f,13,.1f),cyan);
            Box(t,"Tower crown",new Vector3(0,17,0),new Vector3(5,.6f,5),trim);
            Box(t,"Signal core",new Vector3(0,18.5f,0),new Vector3(1,2.5f,1),amber);
        }
        static void Point(Transform root,Vector3 p,Color color,float intensity,float range)
        {
            var l = new GameObject("Architectural light").AddComponent<Light>(); l.transform.SetParent(root,false);
            l.transform.localPosition=p; l.type=LightType.Point; l.color=color; l.intensity=intensity; l.range=range; l.shadows=LightShadows.None;
        }
        public static void ConfigureLighting(Transform environment)
        {
            ArenaAtmosphere.Ensure(environment);
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.77f,.79f,.8f);
            RenderSettings.ambientSkyColor=new Color(.28f,.39f,.5f);
            RenderSettings.ambientEquatorColor=new Color(.16f,.23f,.29f);
            RenderSettings.ambientGroundColor=new Color(.16f,.21f,.26f);
            var probe = new SphericalHarmonicsL2(); probe.AddAmbientLight(new Color(.77f,.79f,.8f)); RenderSettings.ambientProbe=probe;
            RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogColor=new Color(.065f,.12f,.17f); RenderSettings.fogDensity=.006f;
            foreach(var l in environment.GetComponentsInChildren<Light>())
                if(l.type==LightType.Directional) { l.color=new Color(1,.91f,.8f); l.intensity=3f; l.shadows=LightShadows.Soft; }
        }
    }
}
