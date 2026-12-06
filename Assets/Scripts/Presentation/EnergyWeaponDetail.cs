using UnityEngine;
using System.Collections.Generic;

namespace PulseDuel
{
    public sealed partial class EquipmentModel
    {
        Material energyFlow,cellFlow; float energyClock,pulse;
        Rifle localWeapon; RoundManager round;
        readonly List<Renderer> cellGauges=new List<Renderer>();
        public int DetailPartCount {get;private set;}
        public Color EnergyColor => energyFlow!=null?energyFlow.GetColor("_Color"):Color.cyan;
        public void Discharge(){pulse=1;}
        void EnergyMaterials(WeaponDefinition weapon)
        {
            round=GetComponentInParent<RoundManager>();
            Color color=weapon.Kind==WeaponKind.Sniper?new Color(.2f,.45f,1):weapon.Kind==WeaponKind.Smg?new Color(.12f,1,.65f):weapon.Kind==WeaponKind.Pistol?new Color(1,.36f,.07f):new Color(.025f,.8f,1);
            var shader=Resources.Load<Shader>("WeaponEnergyFlow");
            energyFlow=new Material(shader);energyFlow.SetColor("_Color",color);owned.Add(energyFlow);
            cellFlow=new Material(energyFlow);owned.Add(cellFlow);
        }
        GameObject Detail(string name,Transform parent,Vector3 p,Vector3 size,Material material,PrimitiveType type=PrimitiveType.Cube)
        {DetailPartCount++;return Part(name,parent,p,size,material,type);}
        void Ring(string name,Transform parent,Vector3 center,float outer,float inner,float depth,Material material)
        {
            const int segments=40; var vertices=new List<Vector3>();var indices=new List<int>();
            // 内壁、外壁、前后端面都是真实几何，中心通孔不会被实心圆柱堵住。
            for(int face=0;face<4;face++) for(int i=0;i<segments;i++)
            {
                float a=i*Mathf.PI*2/segments,b=(i+1)*Mathf.PI*2/segments;
                float r1=face==1?inner:outer,r2=face<2?r1:inner;
                float z1=face==3?-depth*.5f:depth*.5f,z2=face<2?-z1:z1;
                int start=vertices.Count;
                vertices.Add(new Vector3(Mathf.Cos(a)*r1,Mathf.Sin(a)*r1,z1));vertices.Add(new Vector3(Mathf.Cos(b)*r1,Mathf.Sin(b)*r1,z1));
                vertices.Add(new Vector3(Mathf.Cos(b)*r2,Mathf.Sin(b)*r2,z2));vertices.Add(new Vector3(Mathf.Cos(a)*r2,Mathf.Sin(a)*r2,z2));
                if(face==0 || face==3)indices.AddRange(new[]{start,start+2,start+1,start,start+3,start+2});else indices.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            }
            var mesh=new Mesh{name=name,vertices=vertices.ToArray(),triangles=indices.ToArray()};mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.layer=2;go.transform.SetParent(parent,false);go.transform.localPosition=center;
            go.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=FirstPerson?UnityEngine.Rendering.ShadowCastingMode.Off:UnityEngine.Rendering.ShadowCastingMode.On;DetailPartCount++;
        }
        void EnergyDetails(WeaponDefinition weapon)
        {
            if(weapon.IsMelee)
            {
                var blade=transform.Find("Forward grip combat blade");
                for(int side=-1;side<=1;side+=2)Detail("Blade plasma inlay",blade,new Vector3(side*.021f,.015f,.32f),new Vector3(.006f,.004f,.28f),energyFlow);
                return;
            }
            float length=weapon.Kind==WeaponKind.Sniper?.63f:weapon.Kind==WeaponKind.Pistol?.27f:weapon.Kind==WeaponKind.Smg?.35f:.45f;
            foreach(var r in GetComponentsInChildren<Renderer>())if(r.name=="Muzzle brake" || r.name=="Bore" || r.name=="Magazine shell" || r.name=="Magazine emboss" || r.name=="Magazine baseplate")r.gameObject.SetActive(false);
            float muzzleZ=length*1.395f;
            Ring("Muzzle outer locking collar",transform,new Vector3(0,.02f,muzzleZ),.057f,.038f,.07f,steel);
            Ring("Muzzle ceramic bore",transform,new Vector3(0,.02f,muzzleZ+.01f),.038f,.025f,.06f,rubber);
            Ring("Muzzle energized aperture",transform,new Vector3(0,.02f,muzzleZ+.036f),.041f,.032f,.004f,energyFlow);
            for(int i=0;i<8;i++)
            {
                float angle=i*Mathf.PI/4;
                var p=new Vector3(Mathf.Cos(angle)*.059f,.02f+Mathf.Sin(angle)*.059f,muzzleZ-.005f);
                Detail("Muzzle cooling vane",transform,p,new Vector3(.018f,.012f,.085f),body).transform.localRotation=Quaternion.Euler(0,0,angle*Mathf.Rad2Deg);
                Detail("Muzzle radial fastener",transform,new Vector3(Mathf.Cos(angle)*.049f,.02f+Mathf.Sin(angle)*.049f,muzzleZ+.039f),Vector3.one*.007f,accent,PrimitiveType.Sphere);
            }
            for(int i=0;i<6;i++)Ring("Induction accelerator coil",transform,new Vector3(0,.02f,length*.65f+i*length*.105f),.043f,.034f,.012f,i%2==0?steel:energyFlow);
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*.069f;
                Detail("Layered receiver armor",transform,new Vector3(x,-.015f,-length*.11f),new Vector3(.018f,.1f,length*.62f),steel);
                Detail("Recessed energy conduit",transform,new Vector3(side*.081f,.002f,-length*.1f),new Vector3(.009f,.028f,length*.53f),rubber);
                Detail("Flowing receiver plasma",transform,new Vector3(side*.087f,.002f,-length*.1f),new Vector3(.004f,.009f,length*.51f),energyFlow);
                for(int i=0;i<5;i++)
                {
                    Detail("Recessed hex fastener",transform,new Vector3(side*.082f,-.044f,-length*.36f+i*length*.12f),new Vector3(.009f,.014f,.014f),body,PrimitiveType.Sphere);
                    Detail("Copper contact",transform,new Vector3(side*.082f,.045f,-length*.28f+i*length*.1f),new Vector3(.008f,.012f,.018f),accent);
                }
                for(int i=0;i<5;i++)Detail("Heat exchanger rib",transform,new Vector3(side*.069f,0,length*.23f+i*.025f),new Vector3(.022f,.09f,.013f),body);
                Detail("Feed chamber rail",transform,new Vector3(side*.066f,-.07f,.07f),new Vector3(.012f,.012f,.17f),energyFlow);
                for(int j=0;j<6;j++)
                {
                    Detail("Conduit ceramic bridge",transform,new Vector3(side*.091f,.002f,-length*.33f+j*length*.085f),new Vector3(.009f,.025f,.008f),body);
                    Detail("Bridge fastener",transform,new Vector3(side*.098f,.019f,-length*.33f+j*length*.085f),Vector3.one*.006f,steel,PrimitiveType.Sphere);
                }
            }
            // 枪栓为独立运动总成，原换弹末段的拉栓逻辑继续驱动整个总成。
            Detail("Bolt charging knurl",Bolt,new Vector3(.018f,0,0),new Vector3(.025f,.04f,.045f),rubber);
            Detail("Bolt illuminated status",Bolt,new Vector3(.035f,.013f,0),new Vector3(.008f,.008f,.024f),energyFlow);
            for(int i=0;i<4;i++)Detail("Bolt grip ridge",Bolt,new Vector3(.02f,-.017f+i*.011f,0),new Vector3(.029f,.003f,.048f),steel);
            Detail("Energy cell reactor",Magazine,Vector3.zero,new Vector3(.057f,.18f,.086f),cellFlow,PrimitiveType.Capsule);
            for(int side=-1;side<=1;side+=2)
            {
                Detail("Energy cell corner cage",Magazine,new Vector3(side*.04f,0,.049f),new Vector3(.015f,.2f,.018f),steel);
                Detail("Energy cell rear cage",Magazine,new Vector3(side*.04f,0,-.049f),new Vector3(.015f,.2f,.018f),body);
                for(int i=0;i<6;i++)
                {
                    var gauge=Detail("Cell charge segment",Magazine,new Vector3(side*.044f,-.075f+i*.03f,0),new Vector3(.008f,.016f,.06f),cellFlow);
                    cellGauges.Add(gauge.GetComponent<Renderer>());
                }
            }
            Detail("Reactor upper locking cap",Magazine,new Vector3(0,.105f,0),new Vector3(.09f,.025f,.12f),body);
            Detail("Reactor lower locking cap",Magazine,new Vector3(0,-.105f,0),new Vector3(.095f,.025f,.13f),steel);
            for(int i=0;i<4;i++)Detail("Cell locking latch",Magazine,new Vector3(0,-.07f+i*.045f,-.063f),new Vector3(.05f,.014f,.014f),accent);
            Detail("Reactor ammunition bus",transform,new Vector3(0,-.09f,.08f),new Vector3(.06f,.015f,.1f),energyFlow);
            for(int side=-1;side<=1;side+=2)
            {
                Detail("Grip energized insert",transform,new Vector3(side*.046f,-.17f,-length*.28f),new Vector3(.004f,.085f,.025f),energyFlow);
                Detail("Top power rail",transform,new Vector3(side*.048f,.071f,-length*.02f),new Vector3(.007f,.006f,length*.7f),energyFlow);
                if(weapon.Kind!=WeaponKind.Pistol)
                {
                    Detail("Stock power backbone",transform,new Vector3(side*.037f,.014f,-length*.64f),new Vector3(.007f,.007f,.22f),energyFlow);
                    Detail("Stock diagnostic plate",transform,new Vector3(side*.063f,-.05f,-length*.86f),new Vector3(.005f,.06f,.06f),rubber);
                    for(int row=0;row<3;row++)Detail("Stock diagnostic diode",transform,new Vector3(side*.067f,-.07f+row*.018f,-length*.86f),new Vector3(.004f,.008f,.035f),energyFlow);
                }
            }
            if(weapon.Kind==WeaponKind.Sniper)
            {
                for(int end=-1;end<=1;end+=2)Ring("Optic luminous focusing ring",transform,new Vector3(0,.19f,end*.202f),.082f,.075f,.008f,energyFlow);
                for(int i=0;i<4;i++)Detail("Scope side telemetry",transform,new Vector3(.062f,.19f,-.11f+i*.06f),new Vector3(.006f,.02f,.026f),energyFlow);
            }

        }
        void Update()
        {
            if(energyFlow==null)return;
            if(round!=null && round.State!=GameState.Playing)return;
            energyClock+=Time.deltaTime;pulse=Mathf.MoveTowards(pulse,0,Time.deltaTime*7);
            if(localWeapon==null && FirstPerson)localWeapon=GetComponentInParent<Rifle>();
            float charge=localWeapon!=null && !localWeapon.Definition.IsMelee?(float)localWeapon.Ammo/Mathf.Max(1,localWeapon.Definition.Magazine):1;
            energyFlow.SetFloat("_EnergyTime",energyClock);energyFlow.SetFloat("_Pulse",pulse);
            cellFlow.SetFloat("_EnergyTime",energyClock);cellFlow.SetFloat("_Charge",charge);cellFlow.SetFloat("_Pulse",pulse);
            for(int i=0;i<cellGauges.Count;i++)cellGauges[i].gameObject.SetActive((i%6+.5f)/6<=charge);
        }
    }
}

