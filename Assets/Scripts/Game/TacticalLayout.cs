using UnityEngine;

namespace PulseDuel
{
    // 对旧场景进行无损升级：保留但停用零散箱体，只留下明确的双侧路线。
    public static class TacticalLayout
    {
        public const string Revision="Tactical Routes v2 - Cargo and Brick";
        public static bool Ensure(Transform environment,Material wall,Material steel,Material glow)
        {
            if(environment==null || environment.Find(Revision)!=null)return false;
            var previous=environment.Find("Tactical Routes v1");if(previous!=null)previous.gameObject.SetActive(false);
            foreach(Transform t in environment)
            {
                string n=t.name;
                if(n.Contains("Hangar") || n.Contains("Cargo") || n.Contains("Blast Wall") || n.Contains("Wall Return") ||
                    n.Contains("Outer Cover") || n.StartsWith("Climb Step") || n.StartsWith("Crouch Passage") ||
                    n.Contains("Skywalk") || n.Contains("Roof Access") || n.Contains("Parapet"))t.gameObject.SetActive(false);
            }
            // 旧装饰与碰撞来源一同停用，避免出现漂浮外壳或视觉墙。
            foreach(string name in new[]{ArenaArt.RootName,ArenaDetailPass.RootName})
            {
                var art=environment.Find(name); if(art==null)continue;
                foreach(Transform t in art)
                {
                    if(t.name.EndsWith(" cladding") || t.name.EndsWith(" hardware") || t.name=="Flush ventilation cassette" ||
                        t.name=="Low passage warning" || t.name=="Passage entrance")t.gameObject.SetActive(false);
                }
            }
            var paint=environment.Find(ArenaGraffiti.RootName);
            if(paint!=null)foreach(Transform t in paint)
            {
                if(t.name.Contains("hangar") || t.name.Contains("Hangar"))t.gameObject.SetActive(false);
                if(t.name=="Panel fasteners" || t.name=="Fastener slots")t.gameObject.SetActive(false);
                if(t.name=="SDU relay wall tag")t.localPosition=new Vector3(-5.45f,1.65f,-9.69f);
            }
            var root=new GameObject(Revision).transform; root.SetParent(environment,false);
            var scenery=root.gameObject.AddComponent<TraversalScenery>();scenery.Initialize();
            for(int side=-1;side<=1;side+=2)
            {
                var lane=new GameObject(side<0?"South west approach":"North east approach").transform;lane.SetParent(root,false);
                // 180 度对称路线：出生区低掩体 -> 长墙 -> 中央入口 / 侧面高台。
                scenery.Brick(lane,"Spawn crouch barrier",new Vector3(side*14,.6f,side*26),new Vector3(12,1.2f,2.4f));
                scenery.Brick(lane,"Long phase wall",new Vector3(side*7,1.4f,side*19),new Vector3(16,2.8f,2.8f));
                scenery.Brick(lane,"Mantle approach barrier",new Vector3(side*7,.625f,side*13),new Vector3(10,1.25f,2.6f));
                scenery.Brick(lane,"Raised flank deck",new Vector3(side*24,1.2f,side*6),new Vector3(12,2.4f,8));
                scenery.Cargo(lane,new Vector3(side*24,1.2f,side*13),new Vector3(12,2.4f,6),side<0);
                Cover(lane,"Deck crouch cover",new Vector3(side*24,3,side*6),new Vector3(8,1.2f,1),steel,glow);
                Route(lane,new Vector3(side*24,.04f,side*16.7f),new Vector3(side*24,2.445f,side*15.35f));
                Route(lane,new Vector3(side*17.25f,.04f,side*6),new Vector3(side*18.65f,2.445f,side*6));
                Route(lane,new Vector3(side*7,.04f,side*21.1f),new Vector3(side*7,2.845f,side*19.75f));
                Route(lane,new Vector3(side*7,.04f,side*16.9f),new Vector3(side*7,2.845f,side*18.25f));
                Route(lane,new Vector3(side*7,.04f,side*15),new Vector3(side*7,1.295f,side*13.65f));
                Route(lane,new Vector3(side*7,.04f,side*11),new Vector3(side*7,1.295f,side*12.35f));
                // 外侧保留缓坡，寻路可比较直接攀爬与绕行成本。
                Ramp(lane,new Vector3(side*29,0,side*27),new Vector3(side*29,2.4f,side*15),3,wall);
                Cover(lane,"Flank phase screen",new Vector3(side*16,1.3f,side*5),new Vector3(1.2f,2.6f,9),wall,glow);
            }
            return true;
        }
        static void Route(Transform root,Vector3 bottom,Vector3 top)
        {var route=new GameObject("AI mantle edge").AddComponent<MantleRoute>();route.transform.SetParent(root,false);route.Configure(bottom,top);}
        static GameObject Box(Transform p,string n,Vector3 pos,Vector3 size,Material m)=>ArenaBuilder.Box(n,p,pos,size,m);
        static void Cover(Transform p,string n,Vector3 pos,Vector3 size,Material m,Material glow)
        {
            var b=Box(p,n,pos,size,m);
            var trim=Box(b.transform,"Traversal edge",new Vector3(0,.505f,0),new Vector3(.94f,.018f,.06f),glow);
            trim.GetComponent<Collider>().enabled=false;
        }
        static void Ramp(Transform p,Vector3 low,Vector3 high,float width,Material m)
        {
            var delta=high-low;
            var t=Box(p,"Flank access ramp",(low+high)*.5f-Vector3.up*.15f,new Vector3(width,.3f,delta.magnitude),m).transform;
            t.localRotation=Quaternion.LookRotation(delta.normalized,Vector3.up);
        }
    }
}
