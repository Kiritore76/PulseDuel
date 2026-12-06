using UnityEngine;

namespace PulseDuel
{
    // 三层等宽；外墙向上通道可直达屋顶，楼梯与绳索提供常规路线。
    public static class CentralTower
    {
        public const float Storey=4.4f, RoofHeight=Storey*3, Width=24, Depth=18;
        public const string Revision="Relay Tower v6 - East Stair Hall";
        public static bool Ensure(Transform environment,Material floor,Material wall,Material cover,Material cyan)
        {
            if(environment==null) return false;
            var old=environment.Find("Central Relay");
            if(old!=null && old.Find(Revision)!=null) return ClearStairEquipment(old);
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
                float y=level*Storey,w=Width,d=Depth;
                var storey=new GameObject("Storey "+(level+1)).transform; storey.SetParent(root,false);
                Shell(storey,y,w,d,shell,steel,cyan);
                var fill=new GameObject("Interior floor light").AddComponent<Light>(); fill.transform.SetParent(storey,false);
                fill.transform.localPosition=new Vector3(-2,y+3.7f,0); fill.type=LightType.Point;
                fill.range=16; fill.intensity=5; fill.color=level==1?new Color(.72f,.82f,1):new Color(1,.86f,.69f);
                // Thin phase partitions force a detour while retaining enough clearance for both actors.
                float px=level==1?1:-2;
                float pz=0;
                Box(storey,"Phase partition",new Vector3(px,y+1.7f,pz),new Vector3(.45f,3.4f,8),dark);
                for(int side=-1;side<=1;side+=2)
                {
                    Detail(storey,"Phase panel vertical guide",new Vector3(px+side*.25f,y+1.7f,pz),new Vector3(.04f,2.7f,.06f),cyan);
                    Detail(storey,"Phase panel warning",new Vector3(px+side*.22f,y+2.4f,pz),new Vector3(.04f,.12f,1.4f),orange);
                }
                // 1.2 米高控制台可挡住蹲姿，站立仍能越过射击；两端保留绕后空间。
                for(int side=-1;side<=1;side+=2)
                {
                    Box(storey,"Crouch console",new Vector3(side<0?-6:2.5f,y+.6f,side*4.9f),new Vector3(4.5f,1.2f,1.1f),steel);
                    Detail(storey,"Console illuminated edge",new Vector3(side<0?-6:2.5f,y+1.21f,side*4.9f),new Vector3(4.3f,.025f,.08f),cyan);
                    Box(storey,"Service column",new Vector3(-9,y+1.55f,side*2.5f),new Vector3(1,3.1f,1.2f),shell);
                }
            }
            for(int level=1;level<=3;level++)
            {
                SplitFloor(root,level==3?"Roof Layout":level==2?"Third Floor Layout":"Second Floor Layout",level*Storey,25.4f,19.4f,5.55f,11.35f,-6.05f,6.05f,deck);
                bool reverse=level==2;
                Stairs(root,"East stair flight "+level,new Vector3(reverse?10:7,(level-1)*Storey,reverse?6.3f:-6.3f),new Vector3(reverse?10:7,level*Storey,reverse?-6.3f:6.3f),shell,steel);
            }
            // Terrace corner screens leave the centre of each facade free for Q-up arrivals.
            for(int level=1;level<=2;level++) for(int side=-1;side<=1;side+=2)
            {
                float x=10.4f,z=8.8f;
                Box(root,"Terrace corner screen",new Vector3(side*x,level*Storey+.5f,side*z),new Vector3(2,.95f,.16f),dark);
                    Detail(root,"Terrace landing beacon",new Vector3(side*12.3f,level*Storey+.035f,0),new Vector3(.09f,.035f,1.8f),cyan);
            }
            Box(root,"Roof stairwell guard",new Vector3(5.4f,RoofHeight+.55f,0),new Vector3(.15f,1.1f,12),steel);
            Box(root,"Roof crouch cover",new Vector3(-4,RoofHeight+.6f,0),new Vector3(8,1.2f,1.2f),steel);
            RopeLift.Build(root,deck,steel,orange,cyan);
            // 旧屋顶装饰迁移到新屋面；其他旧货箱装饰由 TacticalLayout 按来源隐藏。
            var details=environment.Find(ArenaDetailPass.RootName);
            if(details!=null) foreach(Transform child in details)
            {
                var pos=child.localPosition;
                if(Mathf.Abs(pos.x)<12 && Mathf.Abs(pos.z)<10 && pos.y>8)
                { pos.y+=RoofHeight-9.6f; child.localPosition=pos; }
            }
            return true;
        }
        static bool ClearStairEquipment(Transform tower)
        {
            bool changed=false;
            foreach(var part in tower.GetComponentsInChildren<Transform>(true))
                if(part.name=="Interior equipment cover" && part.gameObject.activeSelf)
                {part.gameObject.SetActive(false);changed=true;}
            return changed;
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
            const float height=Storey-.24f; float wing=(w-4)*.5f;
            // 门口保留正常路线；东侧双列折返楼梯不占用主交战区。
            float segment=(d-3)*.5f;
            for(int side=-1;side<=1;side+=2)
            {
                for(int half=-1;half<=1;half+=2)
                {
                    Box(root,"Tower facade wing",new Vector3(half*(2+wing*.5f),y+height*.5f,side*d*.5f),new Vector3(wing,height,1.2f),m);
                    Box(root,"Tower side wing",new Vector3(side*w*.5f,y+height*.5f,half*(1.5f+segment*.5f)),new Vector3(1.2f,height,segment),m);
                }
                Box(root,"Front door header",new Vector3(0,y+3.48f,side*d*.5f),new Vector3(4,1.36f,1.2f),m);
                Box(root,"Side door header",new Vector3(side*w*.5f,y+3.48f,0),new Vector3(1.2f,1.36f,3),m);
                Detail(root,"Door rim",new Vector3(0,y+2.6f,side*(d*.5f+.62f)),new Vector3(3.8f,.07f,.04f),cyan);
                Detail(root,"Tower floor belt",new Vector3(0,y+height-.1f,side*(d*.5f+.63f)),new Vector3(w,.09f,.08f),steel);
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
            const int count=24;
            var orientation=Quaternion.LookRotation(along.normalized);
            for(int i=0;i<count;i++)
            {
                float rise=(i+1)*(high.y-low.y)/count; var p=low+along*((i+.5f)/count); p.y=low.y+rise*.5f;
                Box(t,"Interior Stair "+(i+1),p,new Vector3(2.4f,rise,along.magnitude/count),m).transform.localRotation=orientation;
            }
            var delta=high-low; var ramp=new GameObject("Stair Navigation Ramp").transform; ramp.SetParent(t,false);
            ramp.localPosition=(low+high)*.5f-Vector3.up*.12f;
            ramp.localRotation=Quaternion.LookRotation(delta.normalized,Vector3.up); ramp.localScale=new Vector3(2.4f,.24f,delta.magnitude);
            var surface=new Mesh { name="Stair walk surface",vertices=new[]{new Vector3(-.5f,.5f,-.5f),new Vector3(-.5f,.5f,.5f),new Vector3(.5f,.5f,.5f),new Vector3(.5f,.5f,-.5f)},triangles=new[]{0,1,2,0,2,3} };
            surface.RecalculateNormals(); surface.RecalculateBounds(); ramp.gameObject.AddComponent<MeshFilter>().sharedMesh=surface;
        }
    }
}
