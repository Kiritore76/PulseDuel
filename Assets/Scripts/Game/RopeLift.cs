using UnityEngine;

namespace PulseDuel
{
    // 绳索旁预留贯通空间；装饰绳不阻挡射线，登顶位置在完整楼板上。
    public sealed class RopeLift : MonoBehaviour
    {
        public Vector3 Bottom => transform.TransformPoint(new Vector3(14, .04f, 5.2f));
        public Vector3 Crest => transform.TransformPoint(new Vector3(14, CentralTower.RoofHeight + .24f, 5.2f));
        public Vector3 Landing => transform.TransformPoint(new Vector3(12.3f, CentralTower.RoofHeight + .04f, 5.2f));
        public static void Build(Transform tower, Material deck, Material steel, Material amber, Material glow)
        {
            var root = new GameObject("Roof Rope Shaft").transform; root.SetParent(tower, false);
            root.gameObject.AddComponent<RopeLift>();
            Box(root,"Rope base pad",new Vector3(14,-.04f,5.2f),new Vector3(3,.08f,3),deck);
            for(int x=0;x<2;x++) for(int z=0;z<2;z++)
                Box(root,"Shaft support",new Vector3(12.9f+x*2.3f,(CentralTower.RoofHeight+1.2f)*.5f,3.9f+z*2.6f),new Vector3(.16f,CentralTower.RoofHeight+1.2f,.16f),steel);
            Box(root,"Hoist crossbeam",new Vector3(14,CentralTower.RoofHeight+1.1f,5.2f),new Vector3(2.6f,.24f,3),steel);
            Box(root,"Hoist motor",new Vector3(14,CentralTower.RoofHeight+.8f,5.2f),new Vector3(.7f,.42f,.65f),amber);
            // 平台只盖西半侧，缆绳位置保持畅通；西侧接中央楼顶。
            Box(root,"Rope roof landing",new Vector3(12.75f,CentralTower.RoofHeight-.12f,5.2f),new Vector3(2.1f,.24f,2),deck);
            var cable=GameObject.CreatePrimitive(PrimitiveType.Cylinder); cable.name="Climb cable";
            cable.transform.SetParent(root,false); cable.transform.localPosition=new Vector3(14,(CentralTower.RoofHeight+.8f)*.5f,5.2f);
            cable.transform.localScale=new Vector3(.055f,(CentralTower.RoofHeight+.5f)*.5f,.055f); cable.GetComponent<Collider>().enabled=false;
            cable.GetComponent<Renderer>().sharedMaterial=steel;
            for(int i=0;i<14;i++)
            {
                var grip=Box(root,"Cable signal grip",new Vector3(14,.6f+i,5.2f),new Vector3(.12f,.08f,.12f),glow);
                grip.GetComponent<Collider>().enabled=false;
            }
            Box(root,"Rope warning sign",new Vector3(15.1f,1.35f,5.2f),new Vector3(.08f,.7f,.8f),amber);
        }
        static GameObject Box(Transform t,string n,Vector3 p,Vector3 s,Material m) => ArenaBuilder.Box(n,t,p,s,m);
    }
}
