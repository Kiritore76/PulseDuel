using UnityEngine;

namespace PulseDuel
{
    // Three occupied storeys plus roof. Setbacks provide stable Q-up landing terraces.
    public static class CentralTower
    {
        public const float Storey=3.2f, RoofHeight=9.6f;
        public const string Revision="Relay Tower v4";
        public static bool Ensure(Transform environment,Material floor,Material wall,Material cover,Material cyan)
        {
            if(environment==null) return false;
            var old=environment.Find("Central Relay");
            if(old!=null && old.Find(Revision)!=null) return false;
            Material shell=FindMaterial(environment,"Ceramic ivory",wall);
            Material deck=FindMaterial(environment,"Carbon grating",floor);
            Material steel=FindMaterial(environment,"Brushed steel",cover);
            Material dark=FindMaterial(environment,"Equipment graphite",cover);
            Material orange=FindMaterial(environment,"Burnt orange enamel",cover);
            if(old!=null) { old.gameObject.SetActive(false); old.name="Legacy Central Relay (inactive)"; }
            // Legacy cladding was generated outside the building hierarchy. Hide only central pieces.
            var art=environment.Find(ArenaArt.RootName);
            if(art!=null) foreach(Transform child in art)
                if(child.name.EndsWith(" cladding") && Mathf.Abs(child.localPosition.x)<10 && Mathf.Abs(child.localPosition.z)<7)
                    child.gameObject.SetActive(false);
            foreach(string name in new[]{"Relay Interior Divider","Relay Interior Console"})
            { var part=environment.Find(name); if(part!=null) part.gameObject.SetActive(false); }
            var root=new GameObject("Central Relay").transform; root.SetParent(environment,false);
            new GameObject(Revision).transform.SetParent(root,false);
            for(int level=0;level<3;level++)
            {
                float y=level*Storey,w=18-level*2.8f,d=12-level*2.8f;
                var storey=new GameObject("Storey "+(level+1)).transform; storey.SetParent(root,false);
                Shell(storey,y,w,d,shell,steel,cyan);
                var fill=new GameObject("Interior floor light").AddComponent<Light>(); fill.transform.SetParent(storey,false);
                fill.transform.localPosition=new Vector3(0,y+2.65f,0); fill.type=LightType.Point;
                fill.range=11; fill.intensity=4; fill.color=level==1?new Color(.72f,.82f,1):new Color(1,.86f,.69f);
                // Thin phase partitions force a detour while retaining enough clearance for both actors.
                float px=level==0?-1.5f:level==1?1.5f:3.6f;
                float pz=level==2?.6f:level==1?.9f:0;
                Box(storey,"Phase partition",new Vector3(px,y+1.3f,pz),new Vector3(.35f,2.6f,level==0?4:level==1?2.8f:1.1f),dark);
                for(int side=-1;side<=1;side+=2)
                {
                    Detail(storey,"Phase panel vertical guide",new Vector3(px+side*.22f,y+1.3f,pz+.6f),new Vector3(.04f,2.1f,.06f),cyan);
                    Detail(storey,"Phase panel warning",new Vector3(px+side*.22f,y+2.4f,pz),new Vector3(.04f,.12f,1.4f),orange);
                }
                // Small room cover stays away from the stairs and the vertical transit lane at (3,0).
                Box(storey,"Interior equipment cover",new Vector3(level==2?-3.5f:4.8f,y+.55f,level==2?-1.2f:2.2f),new Vector3(1.6f,1.1f,.7f),orange);
            }
            SplitFloor(root,"Second Floor Layout",3.2f,19.4f,13.4f,-7,-.7f,1.3f,3.7f,deck);
            SplitFloor(root,"Third Floor Layout",6.4f,16.6f,10.6f,-.3f,5.9f,-2.8f,0,deck);
            SplitFloor(root,"Roof Layout",9.6f,13.8f,7.8f,-4.4f,1.9f,-.2f,2,deck);
            Stairs(root,"Ground to second",new Vector3(-6.8f,0,2.5f),new Vector3(-.4f,3.2f,2.5f),shell,steel);
            Stairs(root,"Second to third",new Vector3(5.8f,3.2f,-1.4f),new Vector3(-.6f,6.4f,-1.4f),shell,steel);
            Stairs(root,"Third to roof",new Vector3(-4.2f,6.4f,.9f),new Vector3(2.2f,9.6f,.9f),shell,steel);
            // Terrace corner screens leave the centre of each facade free for Q-up arrivals.
            for(int level=1;level<=2;level++) for(int side=-1;side<=1;side+=2)
            {
                float x=level==1?7.9f:6.5f,z=level==1?5.8f:4.4f;
                Box(root,"Terrace corner screen",new Vector3(side*x,level*Storey+.5f,side*z),new Vector3(2,.95f,.16f),dark);
                Detail(root,"Terrace landing beacon",new Vector3(side*(level==1?9.1f:7.7f),level*Storey+.035f,0),new Vector3(.09f,.035f,1.8f),cyan);
            }
            Box(root,"Roof stairwell guard",new Vector3(-1.25f,10.12f,2.12f),new Vector3(6.8f,.95f,.14f),steel);
            // Existing long ramps now terminate at the third-floor terrace.
            Ramp(environment,"West Roof Access",new Vector3(-14,0,-15.5f),new Vector3(-14,6.4f,1.5f),3.4f);
            Ramp(environment,"East Roof Access",new Vector3(14,0,15.5f),new Vector3(14,6.4f,-1.5f),3.4f);
            Move(environment,"West Skywalk",new Vector3(-10f,6.2f,1.5f),new Vector3(6.8f,.4f,3));
            Move(environment,"East Skywalk",new Vector3(10f,6.2f,-1.5f),new Vector3(6.8f,.4f,3));
            if(art!=null) foreach(Transform frame in art)
            {
                if(!frame.name.EndsWith(" cladding")) continue;
                string sourceName=frame.name.Substring(0,frame.name.Length-9);
                if(!sourceName.Contains("Skywalk") && !sourceName.Contains("Roof Access")) continue;
                var source=environment.Find(sourceName); if(source==null) continue;
                frame.position=source.position; frame.rotation=source.rotation;
                foreach(Transform strip in frame)
                {
                    var s=source.lossyScale;
                    strip.localPosition=new Vector3(Mathf.Sign(strip.localPosition.x)*(s.x*.5f-.12f),s.y*.5f+.018f,0);
                    strip.localScale=new Vector3(.07f,.025f,s.z-.15f);
                }
            }
            MoveRoofProp(environment,"Roof West Parapet"); MoveRoofProp(environment,"Roof East Parapet");
            // Relocate existing visual dressing, including the SDU mark at ground level.
            var details=environment.Find(ArenaDetailPass.RootName);
            if(details!=null) foreach(Transform child in details)
            {
                if(child.name=="Flush ventilation cassette" && Mathf.Abs(child.localPosition.x)<10)
                    child.localPosition=new Vector3(Mathf.Sign(child.localPosition.x)*4.4f,9.64f,-1.8f);
                if(child.name=="Service conduit" && child.localPosition.y>10 && Mathf.Abs(child.localPosition.x)<5 && Mathf.Abs(child.localPosition.z)<5)
                    child.localPosition+=Vector3.up*1.8f;
                if(child.name=="Hologram projector") child.localPosition+=Vector3.up*1.8f;
            }
            return true;
        }
        static Material FindMaterial(Transform root,string name,Material fallback)
        {
            foreach(var r in root.GetComponentsInChildren<Renderer>()) if(r.sharedMaterial!=null && r.sharedMaterial.name==name) return r.sharedMaterial;
            var material=new Material(fallback){name=name};
            material.color=name=="Ceramic ivory"?new Color(.69f,.72f,.68f):name=="Carbon grating"?new Color(.12f,.14f,.15f):name=="Brushed steel"?new Color(.39f,.44f,.46f):name=="Burnt orange enamel"?new Color(.64f,.22f,.085f):new Color(.19f,.23f,.25f);
            material.SetFloat("_Metallic",name=="Brushed steel"?.72f:.15f); material.SetFloat("_Smoothness",.35f); return material;
        }
        static GameObject Box(Transform root,string name,Vector3 p,Vector3 size,Material m) => ArenaBuilder.Box(name,root,p,size,m);
        static void Detail(Transform root,string name,Vector3 p,Vector3 size,Material m)
        { Box(root,name,p,size,m).GetComponent<Collider>().enabled=false; }
        static void Shell(Transform root,float y,float w,float d,Material m,Material steel,Material cyan)
        {
            const float height=3; float wing=(w-4)*.5f;
            // Side openings serve the stepped terraces and existing skywalks.
            float segment=(d-3)*.5f;
            for(int side=-1;side<=1;side+=2)
            {
                for(int half=-1;half<=1;half+=2)
                {
                    Box(root,"Tower facade wing",new Vector3(half*(2+wing*.5f),y+height*.5f,side*d*.5f),new Vector3(wing,height,1.2f),m);
                    Box(root,"Tower side wing",new Vector3(side*w*.5f,y+height*.5f,half*(1.5f+segment*.5f)),new Vector3(1.2f,height,segment),m);
                }
                Box(root,"Front door header",new Vector3(0,y+2.8f,side*d*.5f),new Vector3(4,.4f,1.2f),m);
                Box(root,"Side door header",new Vector3(side*w*.5f,y+2.8f,0),new Vector3(1.2f,.4f,3),m);
                Detail(root,"Door rim",new Vector3(0,y+2.6f,side*(d*.5f+.62f)),new Vector3(3.8f,.07f,.04f),cyan);
                Detail(root,"Tower floor belt",new Vector3(0,y+2.91f,side*(d*.5f+.63f)),new Vector3(w,.09f,.08f),steel);
                // Split armor seams remain visual only; the shell collider is the authoritative Q surface.
                for(float x=-w*.5f+.55f;x<w*.5f;x+=1.4f)
                    if(Mathf.Abs(x)>2.2f) Detail(root,"Facade panel joint",new Vector3(x,y+1.45f,side*(d*.5f+.607f)),new Vector3(.025f,2.7f,.02f),steel);
            }
        }
        static void SplitFloor(Transform root,string name,float top,float w,float d,float xmin,float xmax,float zmin,float zmax,Material m)
        {
            var t=new GameObject(name).transform; t.SetParent(root,false);
            Slab(t,"South slab",top,-w*.5f,w*.5f,-d*.5f,zmin,m);
            Slab(t,"North slab",top,-w*.5f,w*.5f,zmax,d*.5f,m);
            Slab(t,"West slab",top,-w*.5f,xmin,zmin,zmax,m);
            Slab(t,"East slab",top,xmax,w*.5f,zmin,zmax,m);
        }
        static void Slab(Transform root,string name,float top,float x0,float x1,float z0,float z1,Material m)
        { Box(root,name,new Vector3((x0+x1)*.5f,top-.12f,(z0+z1)*.5f),new Vector3(x1-x0,.24f,z1-z0),m); }
        static void Stairs(Transform root,string name,Vector3 low,Vector3 high,Material m,Material rail)
        {
            var t=new GameObject(name).transform; t.SetParent(root,false);
            Vector3 along=Vector3.ProjectOnPlane(high-low,Vector3.up); 
            for(int i=0;i<16;i++)
            {
                float rise=(i+1)*.2f; var p=low+along*((i+.5f)/16); p.y=low.y+rise*.5f;
                Box(t,"Interior Stair "+(i+1),p,new Vector3(.4f,rise,2.2f),m);
            }
            var delta=high-low; var ramp=new GameObject("Stair Navigation Ramp").transform; ramp.SetParent(t,false);
            ramp.localPosition=(low+high)*.5f-Vector3.up*.12f;
            ramp.localRotation=Quaternion.LookRotation(delta.normalized,Vector3.up); ramp.localScale=new Vector3(2.2f,.24f,delta.magnitude);
            var surface=new Mesh { name="Stair walk surface",vertices=new[]{new Vector3(-.5f,.5f,-.5f),new Vector3(-.5f,.5f,.5f),new Vector3(.5f,.5f,.5f),new Vector3(.5f,.5f,-.5f)},triangles=new[]{0,1,2,0,2,3} };
            surface.RecalculateNormals(); surface.RecalculateBounds(); ramp.gameObject.AddComponent<MeshFilter>().sharedMesh=surface;
        }
        static void Ramp(Transform root,string name,Vector3 low,Vector3 high,float width)
        {
            var t=root.Find(name); if(t==null) return;
            var d=high-low; t.localPosition=(low+high)*.5f-Vector3.up*.15f;
            t.localRotation=Quaternion.LookRotation(d.normalized,Vector3.up); t.localScale=new Vector3(width,.3f,d.magnitude);
        }
        static void Move(Transform root,string name,Vector3 p,Vector3 s)
        { var t=root.Find(name); if(t!=null) { t.localPosition=p; t.localScale=s; } }
        static void MoveRoofProp(Transform root,string name)
        { var t=root.Find(name); if(t!=null) t.localPosition=new Vector3(t.localPosition.x,10.15f,t.localPosition.z); }
    }
}
