using UnityEngine;
using UnityEngine.Rendering;

namespace PulseDuel
{
    public sealed class EnergyShotFx : MonoBehaviour
    {
        Transform nozzle;Material material;GameObject halo;LineRenderer ring;float age=10;Color color;
        readonly EnergyBoltVisual[] bolts=new EnergyBoltVisual[8];int nextBolt;
        public void Initialize(Transform muzzle,Color tint)
        {
            nozzle=muzzle;color=tint;material=RuntimeMaterial.Create("EnergyUnlit","Universal Render Pipeline/Unlit");material.SetColor("_BaseColor",new Color(tint.r*1.2f,tint.g*1.2f,tint.b*1.2f,1));
            halo=new GameObject("Expanding plasma shock ring");halo.layer=2;
            halo.transform.SetParent(nozzle,false);ring=halo.AddComponent<LineRenderer>();ring.useWorldSpace=false;ring.loop=true;ring.positionCount=40;ring.widthMultiplier=.003f;ring.sharedMaterial=material;ring.shadowCastingMode=ShadowCastingMode.Off;
            for(int i=0;i<40;i++){float a=i*Mathf.PI*2/40;ring.SetPosition(i,new Vector3(Mathf.Cos(a),Mathf.Sin(a),0));}halo.SetActive(false);
            var owner=GetComponentInParent<FirstPersonController>();
            for(int i=0;i<bolts.Length;i++)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name="Pooled plasma packet";go.layer=2;
                go.transform.SetParent(owner.transform.parent,false);var collider=go.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
                go.GetComponent<Renderer>().sharedMaterial=material;go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                bolts[i]=go.AddComponent<EnergyBoltVisual>();go.SetActive(false);
            }
        }
        public void Fire(Vector3 end)
        {
            age=0;halo.transform.localScale=Vector3.one*.025f;halo.transform.localPosition=Vector3.forward*.015f;halo.SetActive(true);
            bolts[nextBolt++%bolts.Length].Launch(nozzle.position,end);
            // 短寿命能量丝采用原有回合特效池；伤害仍由既有 Hitscan 结算。
            var direction=(end-nozzle.position).normalized;var right=Vector3.Cross(direction,Vector3.up).normalized;
            CombatEffects.Tracer(nozzle.position+right*.012f,end,color*.65f);
            CombatEffects.Tracer(nozzle.position-right*.012f,end,color*.65f);
        }
        void Update()
        {
            age+=Time.deltaTime;if(halo==null)return;
            if(age>.075f){halo.SetActive(false);return;}
            float size=.025f+age*.7f;halo.transform.localScale=Vector3.one*size;halo.transform.localPosition=Vector3.forward*(.015f+age*.5f);
            material.SetColor("_BaseColor",Color.Lerp(new Color(color.r*1.2f,color.g*1.2f,color.b*1.2f,1),new Color(color.r*.15f,color.g*.15f,color.b*.15f,1),age/.075f));
        }
        void OnDestroy(){if(material!=null)Destroy(material);}
    }
    public sealed class EnergyBoltVisual : MonoBehaviour
    {
        Vector3 from,to;float life;
        public void Launch(Vector3 start,Vector3 end){from=start;to=end;life=0;gameObject.SetActive(true);transform.position=start;transform.rotation=Quaternion.LookRotation((end-start).sqrMagnitude>.001f?end-start:Vector3.forward);transform.localScale=new Vector3(.025f,.025f,.18f);}
        void Update(){life+=Time.deltaTime;transform.position=Vector3.Lerp(from,to,Mathf.Clamp01(life/.065f));if(life>.065f)gameObject.SetActive(false);}
    }
}

