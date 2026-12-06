using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PulseDuel
{
    // 重装追猎机器人；切面壳体与渲染分离，保留原有角色尺寸及部位判定。
    public sealed class SentinelModel : MonoBehaviour
    {
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly List<Material> materials=new List<Material>();
        Transform leftLeg,rightLeg;
        NavMeshAgent agent; Health health; float stride;
        public static void Build(Transform actor,Material armor,Material steel,Material visor)
        {
            var root=new GameObject("Sentinel Armor Rig").transform;root.SetParent(actor,false);
            var m=root.gameObject.AddComponent<SentinelModel>();
            var shell=m.Material("Sentinel white ceramic armor",new Color(.8f,.825f,.85f),.22f,.32f);
            var edge=m.Material("Sentinel machined edges",new Color(.38f,.42f,.46f),.8f,.42f);
            var joint=m.Material("Sentinel flexible underframe",new Color(.025f,.032f,.038f),.15f,.28f);
            var warning=m.Material("Sentinel subdued hazard",new Color(.43f,.105f,.045f),.45f,.3f);
            var eye=m.Material("Sentinel red optics",new Color(.65f,.012f,.006f),.3f,.5f);
            eye.EnableKeyword("_EMISSION");eye.SetColor("_EmissionColor",new Color(1.8f,.018f,.008f));
            m.Plate(root,"Torso underframe",new Vector3(0,1.05f,0),new Vector3(.59f,.67f,.36f),joint);
            m.Plate(root,"Upper breastplate",new Vector3(0,1.2f,.12f),new Vector3(.73f,.39f,.29f),shell);
            for(int s=-1;s<=1;s+=2)
            {
                m.Plate(root,"Slanted clavicle plate",new Vector3(s*.18f,1.32f,.255f),new Vector3(.34f,.12f,.07f),edge).localRotation=Quaternion.Euler(0,0,s*12);
                m.Plate(root,"Chest recessed vent",new Vector3(s*.23f,1.16f,.272f),new Vector3(.1f,.14f,.022f),joint);
                for(int i=0;i<3;i++)m.Plate(root,"Chest heat fin",new Vector3(s*.23f,1.12f+i*.04f,.286f),new Vector3(.085f,.012f,.012f),edge);
            }
            for(int i=0;i<3;i++)m.Plate(root,"Overlapping abdomen armor",new Vector3(0,1.02f-i*.105f,.17f),new Vector3(.5f-i*.035f,.125f,.19f),shell);
            m.Plate(root,"Waist belt",new Vector3(0,.69f,0),new Vector3(.56f,.14f,.41f),joint);
            m.Plate(root,"Pelvis shield",new Vector3(0,.65f,.18f),new Vector3(.24f,.18f,.1f),shell);
            m.Plate(root,"Power backpack",new Vector3(0,1.12f,-.25f),new Vector3(.48f,.49f,.22f),shell);
            m.Plate(root,"Armored neck",new Vector3(0,1.44f,0),new Vector3(.23f,.18f,.24f),joint);
            m.Plate(root,"Helmet shell",new Vector3(0,1.655f,0),new Vector3(.41f,.32f,.39f),shell);
            m.Plate(root,"Heavy brow",new Vector3(0,1.745f,.15f),new Vector3(.435f,.085f,.17f),edge).localRotation=Quaternion.Euler(8,0,0);
            m.Plate(root,"Dark face recess",new Vector3(0,1.66f,.19f),new Vector3(.325f,.15f,.035f),joint);
            m.Plate(root,"Narrow red optical slit",new Vector3(0,1.698f,.213f),new Vector3(.29f,.027f,.018f),eye);
            m.Plate(root,"Respirator jaw",new Vector3(0,1.56f,.17f),new Vector3(.24f,.105f,.13f),edge);
            for(int i=0;i<5;i++)m.Plate(root,"Respirator grille",new Vector3(-.072f+i*.036f,1.56f,.238f),new Vector3(.014f,.052f,.008f),joint);
            for(int s=-1;s<=1;s+=2)
            {
                m.Plate(root,"Angled helmet cheek",new Vector3(s*.16f,1.605f,.155f),new Vector3(.075f,.15f,.11f),shell).localRotation=Quaternion.Euler(0,0,-s*16);
                m.Joint(root,"Recessed shoulder joint",new Vector3(s*.4f,1.26f,0),.17f,joint);
                m.Plate(root,"Shoulder armor",new Vector3(s*.48f,1.29f,-.015f),new Vector3(.25f,.28f,.39f),shell).localRotation=Quaternion.Euler(0,0,-s*10);
                m.Plate(root,"Shoulder edge rail",new Vector3(s*.49f,1.405f,.02f),new Vector3(.235f,.045f,.32f),edge);
                m.Plate(root,"Shoulder hazard stripe",new Vector3(s*.49f,1.32f,.19f),new Vector3(.13f,.025f,.012f),warning);
                m.Plate(root,"Upper arm actuator",new Vector3(s*.49f,1.075f,0),new Vector3(.16f,.25f,.2f),joint);
                m.Joint(root,"Elbow",new Vector3(s*.49f,.955f,.045f),.145f,edge);
                m.Plate(root,"Forearm gauntlet",new Vector3(s*.48f,.87f,.12f),new Vector3(.22f,.25f,.28f),shell);
                m.Plate(root,"Mechanical palm",new Vector3(s*.46f,.795f,.25f),new Vector3(.15f,.13f,.14f),joint);
                for(int j=0;j<3;j++)m.Plate(root,"Mechanical finger",new Vector3(s*.415f+j*s*.035f,.76f,.3f),new Vector3(.026f,.075f,.065f),edge);
                var leg=new GameObject(s<0?"Left leg pivot":"Right leg pivot").transform;leg.SetParent(root,false);leg.localPosition=new Vector3(s*.22f,.62f,0);
                m.Plate(leg,"Thigh armor",new Vector3(0,-.105f,.025f),new Vector3(.26f,.29f,.3f),shell);
                m.Plate(leg,"Thigh side actuator",new Vector3(s*.115f,-.13f,-.07f),new Vector3(.045f,.23f,.06f),edge);
                m.Joint(leg,"Knee bearing",new Vector3(0,-.27f,0),.145f,joint);
                m.Plate(leg,"Knee cap",new Vector3(0,-.27f,.14f),new Vector3(.22f,.165f,.1f),edge);
                m.Plate(leg,"Tapered shin armor",new Vector3(0,-.425f,.015f),new Vector3(.23f,.27f,.28f),shell);
                m.Plate(leg,"Armored boot",new Vector3(0,-.56f,.06f),new Vector3(.28f,.12f,.39f),joint);
                m.Plate(leg,"Toe steel cap",new Vector3(0,-.55f,.2f),new Vector3(.265f,.085f,.12f),edge);
                if(s<0)m.leftLeg=leg;else m.rightLeg=leg;
            }
        }
        Material Material(string label,Color color,float metal,float smooth)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=label,color=color};
            m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);materials.Add(m);return m;
        }
        Transform Plate(Transform parent,string label,Vector3 at,Vector3 size,Material material)
        {
            var go=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));go.layer=2;go.transform.SetParent(parent,false);go.transform.localPosition=at;
            var mesh=Armor(size);meshes.Add(mesh);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=material;return go.transform;
        }
        // 三段八角截面生成切面装甲，避免通用立方体与大圆头的玩具轮廓。
        static Mesh Armor(Vector3 size)
        {
            Vector2[] rim={new Vector2(-.32f,-.5f),new Vector2(.32f,-.5f),new Vector2(.5f,-.32f),new Vector2(.5f,.32f),new Vector2(.32f,.5f),new Vector2(-.32f,.5f),new Vector2(-.5f,.32f),new Vector2(-.5f,-.32f)};
            var v=new List<Vector3>();var triangles=new List<int>();
            for(int row=0;row<2;row++)for(int i=0;i<8;i++)
            {
                int j=(i+1)%8;int start=v.Count;
                for(int corner=0;corner<4;corner++)
                {
                    int r=row+(corner>=2?1:0),index=corner==0 || corner==3?i:j;
                    float width=r==0?.76f:r==1?1:.82f,y=r==0?-.5f:r==1?.26f:.5f;
                    v.Add(Vector3.Scale(new Vector3(rim[index].x*width,y,rim[index].y*(r==1?1:.86f)),size));
                }
                triangles.AddRange(new[]{start,start+2,start+1,start,start+3,start+2});
            }
            for(int cap=0;cap<2;cap++)
            {
                int start=v.Count;float y=cap==0?-.5f:.5f,width=cap==0?.76f:.82f;
                for(int i=0;i<8;i++)v.Add(Vector3.Scale(new Vector3(rim[i].x*width,y,rim[i].y*.86f),size));
                for(int i=1;i<7;i++)triangles.AddRange(cap==0?new[]{start,start+i,start+i+1}:new[]{start,start+i+1,start+i});
            }
            var mesh=new Mesh{name="Faceted military armor"};mesh.SetVertices(v);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        void Joint(Transform parent,string label,Vector3 at,float size,Material material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name=label;go.layer=2;go.transform.SetParent(parent,false);go.transform.localPosition=at;go.transform.localScale=Vector3.one*size;
            go.GetComponent<Collider>().enabled=false;go.GetComponent<Renderer>().sharedMaterial=material;
        }
        void LateUpdate()
        {
            if(agent==null)agent=GetComponentInParent<NavMeshAgent>();if(health==null)health=GetComponentInParent<Health>();if(health!=null && health.IsDead)return;
            float speed=agent!=null && agent.enabled?agent.velocity.magnitude:0;stride+=Time.deltaTime*speed*3.7f;
            float angle=Mathf.Sin(stride)*Mathf.Clamp01(speed)*11;
            bool climbing=GetComponentInParent<EnemyClimber>()?.IsClimbing==true;
            transform.localRotation=Quaternion.Slerp(transform.localRotation,Quaternion.Euler(climbing?12:0,0,0),1-Mathf.Exp(-18*Time.deltaTime));
            if(climbing)angle=-32;
            leftLeg.localRotation=Quaternion.Euler(angle,0,0);rightLeg.localRotation=Quaternion.Euler(-angle,0,0);
        }
        void OnDestroy(){foreach(var mesh in meshes)if(mesh!=null)Destroy(mesh);foreach(var m in materials)if(m!=null)Destroy(m);}
    }
}
