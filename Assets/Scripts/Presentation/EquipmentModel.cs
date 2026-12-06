using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace PulseDuel
{
    // 模型与碰撞分离；所有生成资源随所在回合释放。
    public sealed partial class EquipmentModel : MonoBehaviour
    {
        readonly List<Object> owned=new List<Object>();
        readonly Dictionary<Vector3,Mesh> shapeCache=new Dictionary<Vector3,Mesh>();
        Material body, steel, rubber, glass, accent;
        public Transform Magazine, SupportHand, Bolt;
        public Vector3 MagazineRest, HandRest, BoltRest;
        public bool FirstPerson;
        public bool CompactMelee { get; private set; }
        public float SheathTravel => CompactMelee?.245f:.85f;
        Material Mat(string name,Color color,float metallic,float smooth)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name}; m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",smooth);owned.Add(m);return m;
        }
        GameObject Part(string name,Transform parent,Vector3 p,Vector3 size,Material mat,PrimitiveType type=PrimitiveType.Cube)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.layer=2;go.transform.SetParent(parent,false);go.transform.localPosition=p;
            var collider=go.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
                        if(type==PrimitiveType.Cube){
                bool swept=name=="Upper receiver" || name=="Lower receiver" || name=="Layered receiver armor" || name=="Adjustable stock" || name=="Stock pad" || name=="Pistol grip" || name=="Energy cell corner cage" || name=="Energy cell rear cage" || name=="Heat exchanger rib";
                Mesh mesh;
                if(swept){mesh=StreamlinedGeometry.Loft(size);owned.Add(mesh);}
                else if(!shapeCache.TryGetValue(size,out mesh)){mesh=PrecisionGeometry.Box(size);shapeCache.Add(size,mesh);owned.Add(mesh);}
                go.GetComponent<MeshFilter>().sharedMesh=mesh;
            }
            else go.transform.localScale=type==PrimitiveType.Capsule?new Vector3(size.x,size.y*.5f,size.z):size;
            var r=go.GetComponent<Renderer>();r.sharedMaterial=mat;r.shadowCastingMode=FirstPerson?ShadowCastingMode.Off:ShadowCastingMode.On;return go;
        }
        void Tube(string name,Vector3 p,float radius,float length,Material mat)
        {Part(name,transform,p,new Vector3(radius,length*.5f,radius),mat,PrimitiveType.Cylinder).transform.localRotation=Quaternion.Euler(90,0,0);}
        public void Build(WeaponDefinition weapon,bool firstPerson,Material energy,out Transform muzzle,out GameObject flash,bool compactMelee=false)
        {
            FirstPerson=firstPerson;
            CompactMelee=weapon.IsMelee && compactMelee;
            BuildPremiumFinishes();
            rubber=Mat("Grip polymer",new Color(.025f,.03f,.035f),.02f,.2f);glass=Mat("Multicoated optical glass",new Color(.035f,.15f,.23f),.65f,.98f);
            accent=Mat("Copper trim",new Color(.72f,.29f,.1f),.65f,.5f);
            EnergyMaterials(weapon); if(weapon.IsMelee){if(CompactMelee)SignatureDagger();else SignatureKatana();} else SignatureBuild(weapon);
            muzzle=new GameObject("Muzzle").transform;muzzle.SetParent(transform,false);
            muzzle.localPosition=new Vector3(0,0,signatureMuzzle);
            flash=Part("Muzzle Flash",muzzle,Vector3.zero,new Vector3(.06f,.06f,.13f),energyFlow,PrimitiveType.Sphere);flash.SetActive(false);
            RefineProfile(weapon.Kind);ApplyCompositePanels();
            WidenGunBody(weapon);
            BuildOneXOptic(weapon);
            if(firstPerson && !weapon.IsMelee){var light=flash.AddComponent<Light>();light.color=EnergyColor;light.intensity=2;light.range=2;}
                        if(firstPerson)
            {
                var key=new GameObject("Weapon detail fill light").AddComponent<Light>();key.transform.SetParent(transform,false);key.transform.localPosition=new Vector3(-.3f,.28f,-.25f);
                key.type=LightType.Point;key.color=new Color(.9f,.94f,1);key.intensity=2.2f;key.range=1.8f;key.shadows=LightShadows.None;key.cullingMask=1<<2;
            }
            BuildOperatorHands(weapon);
            if(Magazine!=null)MagazineRest=Magazine.localPosition;if(SupportHand!=null)HandRest=SupportHand.localPosition;if(Bolt!=null)BoltRest=Bolt.localPosition;
        }
        void Gun(WeaponDefinition w)
        {
            float length=w.Kind==WeaponKind.Sniper?.63f:w.Kind==WeaponKind.Pistol?.27f:w.Kind==WeaponKind.Smg?.35f:.45f;
            Part("Upper receiver",transform,Vector3.zero,new Vector3(.12f,.13f,length),body);
            Part("Lower receiver",transform,new Vector3(0,-.07f,-.01f),new Vector3(.1f,.07f,length*.7f),steel);
            Tube("Rifled barrel jacket",new Vector3(0,.02f,length*.87f),.065f,length*.75f,steel);
            Tube("Muzzle brake",new Vector3(0,.02f,length*1.34f),.088f,.065f,body);
            Tube("Bore",new Vector3(0,.02f,length*1.395f),.047f,.004f,rubber);
            Part("Pistol grip",transform,new Vector3(0,-.18f,-length*.28f),new Vector3(.085f,.2f,.1f),rubber).transform.localRotation=Quaternion.Euler(13,0,0);
            Part("Trigger guard",transform,new Vector3(0,-.14f,.02f),new Vector3(.07f,.018f,.12f),steel);
            Part("Trigger",transform,new Vector3(0,-.11f,.015f),new Vector3(.015f,.065f,.025f),steel);
            Bolt=Part("Charging handle",transform,new Vector3(.09f,.025f,-.07f),new Vector3(.07f,.025f,.04f),steel).transform;
            Part("Ejection recess",transform,new Vector3(.062f,.025f,.02f),new Vector3(.008f,.04f,.1f),rubber);
            for(int side=-1;side<=1;side+=2)for(int i=0;i<7;i++)
            {Part("Vent slot",transform,new Vector3(side*.063f,.01f,length*.1f+i*length*.055f),new Vector3(.006f,.035f,.012f),rubber);}
            for(int i=0;i<7;i++)Part("Picatinny tooth",transform,new Vector3(0,.082f,-length*.3f+i*length*.1f),new Vector3(.115f,.018f,.025f),steel);
            if(w.Kind!=WeaponKind.Pistol)
            {
                Part("Stock spar",transform,new Vector3(0,-.025f,-length*.7f),new Vector3(.065f,.07f,.23f),steel);
                Part("Adjustable stock",transform,new Vector3(0,-.055f,-length*.86f),new Vector3(.12f,.18f,.13f),body);
                Part("Stock pad",transform,new Vector3(0,-.055f,-length*.86f-.075f),new Vector3(.13f,.19f,.025f),rubber);
            }
            Magazine=new GameObject("Detachable magazine").transform;Magazine.SetParent(transform,false);Magazine.localPosition=new Vector3(0,-.19f,w.Kind==WeaponKind.Pistol?-.075f:.08f);
            Part("Magazine shell",Magazine,Vector3.zero,new Vector3(.08f,w.Kind==WeaponKind.Sniper?.15f:.22f,.12f),body);
            Part("Magazine baseplate",Magazine,new Vector3(0,w.Kind==WeaponKind.Sniper?-.08f:-.115f,0),new Vector3(.095f,.02f,.135f),steel);
            for(int i=0;i<3;i++)Part("Magazine emboss",Magazine,new Vector3(.042f,-.06f+i*.045f,0),new Vector3(.006f,.015f,.09f),steel);
            if(w.Kind==WeaponKind.Sniper) Scope();
            else{Part("Rear sight",transform,new Vector3(0,.11f,-length*.3f),new Vector3(.09f,.045f,.03f),body);}
            if(FirstPerson)
            {
                Part("Firing glove",transform,new Vector3(.015f,-.21f,-length*.27f),new Vector3(.11f,.1f,.14f),rubber,PrimitiveType.Capsule);
                SupportHand=Part("Support glove",transform,new Vector3(-.035f,-.1f,length*.3f),new Vector3(.13f,.1f,.16f),rubber,PrimitiveType.Capsule).transform;
                Part("Wrist sleeve",transform,new Vector3(.055f,-.27f,-length*.45f),new Vector3(.13f,.13f,.22f),body,PrimitiveType.Capsule);
            }
        }
        void Scope()
        {
            Tube("Scope tube",new Vector3(0,.19f,0),.12f,.34f,body);
            for(int end=-1;end<=1;end+=2)
            {
                float z=end*.185f;
                Tube("Optic bezel",new Vector3(0,.19f,z),.16f,.035f,steel);
                Part("Optical lens",transform,new Vector3(0,.19f,z+end*.021f),new Vector3(.127f,.127f,.009f),glass,PrimitiveType.Sphere);
                Part("Lens highlight",transform,new Vector3(-.022f,.215f,z+end*.027f),new Vector3(.035f,.003f,.001f),steel).transform.localRotation=Quaternion.Euler(0,0,-25);
                Part("Scope mounting clamp",transform,new Vector3(0,.12f,end*.1f),new Vector3(.13f,.04f,.045f),steel);
            }
            for(int i=0;i<12;i++){float a=i*Mathf.PI/6;Part("Turret knurl",transform,new Vector3(Mathf.Cos(a)*.04f,.28f,Mathf.Sin(a)*.04f),new Vector3(.015f,.055f,.015f),body);}
        }
        void Knife()
        {
            var pivot=new GameObject("Forward grip combat blade").transform;pivot.SetParent(transform,false);pivot.localRotation=Quaternion.Euler(-60,0,-18);
            Part("Textured handle",pivot,Vector3.zero,new Vector3(.065f,.05f,.22f),rubber);
            for(int i=0;i<7;i++)Part("Grip band",pivot,new Vector3(0,0,-.09f+i*.03f),new Vector3(.075f,.057f,.012f),body);
            Part("Finger guard",pivot,new Vector3(0,0,.12f),new Vector3(.15f,.035f,.025f),steel);
            var blade=Part("Drop point blade",pivot,Vector3.zero,Vector3.one,steel);
            var outline=new[]{new Vector2(-.035f,.14f),new Vector2(.04f,.14f),new Vector2(.045f,.4f),new Vector2(.015f,.55f),new Vector2(-.035f,.47f)};
            var vertices=new Vector3[12];var triangles=new List<int>();
            for(int i=0;i<5;i++){vertices[i]=new Vector3(outline[i].x,.003f,outline[i].y);vertices[i+5]=new Vector3(outline[i].x,-.003f,outline[i].y);}
            vertices[10]=new Vector3(0,.014f,.32f);vertices[11]=new Vector3(0,-.014f,.32f);
            for(int i=0;i<5;i++){int j=(i+1)%5;triangles.AddRange(new[]{10,j,i,11,i+5,j+5,i,j,j+5,i,j+5,i+5});}
            var mesh=new Mesh{name="Ground drop point",vertices=vertices,triangles=triangles.ToArray()};mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);blade.GetComponent<MeshFilter>().sharedMesh=mesh;
            if(FirstPerson){Part("Palm",pivot,new Vector3(0,-.04f,0),new Vector3(.11f,.07f,.17f),rubber);for(int i=0;i<4;i++)Part("Finger",pivot,new Vector3(-.043f,0,-.06f+i*.035f),new Vector3(.045f,.06f,.028f),body);}
        }
        void OnDestroy(){foreach(var resource in owned)if(resource!=null)Destroy(resource);}
    }
}








