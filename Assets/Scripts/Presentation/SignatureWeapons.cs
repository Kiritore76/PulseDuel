using UnityEngine;

namespace PulseDuel
{
    public sealed partial class EquipmentModel
    {
        public string Silhouette {get;private set;}
        float signatureMuzzle;
        GameObject Hull(string name,Transform parent,Material material,params Vector4[] sections)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.layer=2;go.transform.SetParent(parent,false);
            var mesh=SignatureGeometry.Shell(sections);owned.Add(mesh);go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=FirstPerson?UnityEngine.Rendering.ShadowCastingMode.Off:UnityEngine.Rendering.ShadowCastingMode.On;return go;
        }
        Vector4 S(float z,float y,float width,float height)=>new Vector4(z,y,width,height);
        void BodyPanel(float width,float start,float end,float y)
        {
            for(int side=-1;side<=1;side+=2)
            {
                Part("Flush plasma seam",transform,new Vector3(side*width*.505f,y,(start+end)*.5f),new Vector3(.003f,.006f,end-start),energyFlow);
                for(int i=0;i<4;i++)Part("Recessed service screw",transform,new Vector3(side*width*.51f,y-.022f,Mathf.Lerp(start,end,(i+.5f)/4)),Vector3.one*.006f,steel,PrimitiveType.Sphere);
            }
        }
        void Grip(float z,float width=.05f)
        {
            var grip=Hull("Integrated grip",transform,rubber,S(-.1f,0,width,.065f),S(-.075f,0,width,.075f),S(.085f,0,width*.9f,.07f),S(.1f,0,width*.8f,.06f));grip.transform.localPosition=new Vector3(0,-.135f,z-.015f);grip.transform.localRotation=Quaternion.Euler(100,0,0);
            for(int side=-1;side<=1;side+=2)for(int i=0;i<5;i++)Part("Grip stipple rib",transform,new Vector3(side*width*.46f,-.095f-i*.023f,z-.015f+(-.095f-i*.023f+.135f)*.176f),new Vector3(.003f,.004f,.047f),body);
            // 护圈明确接入机匣与握把，不使用悬空的整块矩形。
            Part("Guard rear joint",transform,new Vector3(0,-.095f,z+.018f),new Vector3(.035f,.05f,.025f),steel);
            Part("Guard lower bow",transform,new Vector3(0,-.119f,z+.065f),new Vector3(.035f,.012f,.11f),body);
            Part("Guard front joint",transform,new Vector3(0,-.071f,z+.111f),new Vector3(.035f,.09f,.014f),body);
            Part("Trigger shoe",transform,new Vector3(0,-.081f,z+.055f),new Vector3(.012f,.048f,.017f),steel);
        }
        void Cell(float z,float height,bool curved)
        {
            Part("Magazine well collar",transform,new Vector3(0,-.055f,z),new Vector3(.058f,.044f,.09f),body);
            Magazine=new GameObject("Detachable magazine").transform;Magazine.SetParent(transform,false);Magazine.localPosition=new Vector3(0,-.073f-height*.5f,z);
            Hull("Energy cell solid spine",Magazine,body,S(-.039f,0,.044f,height),S(.0f,0,.047f,height),S(.039f,curved?-.025f:0,.04f,height*.93f));
            for(int side=-1;side<=1;side+=2)
            {
                Part("Inset cell core window",Magazine,new Vector3(side*.024f,-.005f,0),new Vector3(.003f,height*.72f,.056f),cellFlow);
                for(int row=0;row<6;row++)
                {
                    var gauge=Part("Cell charge segment",Magazine,new Vector3(side*.026f,-height*.32f+row*height*.12f,0),new Vector3(.002f,height*.055f,.04f),cellFlow);cellGauges.Add(gauge.GetComponent<Renderer>());
                }
                for(int rail=-1;rail<=1;rail+=2)Part("Cell window frame",Magazine,new Vector3(side*.026f,0,rail*.031f),new Vector3(.005f,height*.88f,.006f),steel);
            }
            Part("Cell upper coupling",Magazine,new Vector3(0,height*.49f,0),new Vector3(.052f,.025f,.083f),steel);
            Part("Cell lower locking cap",Magazine,new Vector3(0,-height*.49f,0),new Vector3(.052f,.015f,.083f),body);
        }
        void Barrel(float start,float end,float diameter)
        {
            Tube("Continuous barrel",new Vector3(0,0,(start+end)*.5f),diameter,end-start,body);
            Tube("Barrel receiver collar",new Vector3(0,0,start+.008f),diameter*1.4f,.036f,steel);
            for(int i=0;i<3;i++)Ring("Inset induction band",transform,new Vector3(0,0,Mathf.Lerp(start+.04f,end-.035f,(i+.5f)/3)),diameter*.53f,diameter*.48f,.006f,energyFlow);
            Ring("Muzzle steel crown",transform,new Vector3(0,0,end),diameter*.67f,diameter*.3f,.03f,steel);
            Ring("Muzzle energized throat",transform,new Vector3(0,0,end+.016f),diameter*.46f,diameter*.31f,.003f,energyFlow);
            signatureMuzzle=end+.024f;
        }
        void Charging(float z,float x)
        {
            Bolt=Part("Charging carrier",transform,new Vector3(x,.006f,z),new Vector3(.025f,.025f,.055f),steel).transform;
            Part("Charging handle joint",Bolt,new Vector3(.018f,0,0),new Vector3(.028f,.014f,.018f),body);
            Part("Knurled charging knob",Bolt,new Vector3(.035f,0,0),Silhouette.StartsWith("M4")?new Vector3(.025f,.018f,.022f):Vector3.one*.024f,rubber,Silhouette.StartsWith("M4")?PrimitiveType.Cube:PrimitiveType.Sphere);
            Part("Bolt status diode",Bolt,new Vector3(.012f,.014f,0),new Vector3(.009f,.003f,.016f),energyFlow);
        }
        void MountedOptic()
        {
            var mount=new GameObject("Compact optic assembly").transform;mount.SetParent(transform,false);
            mount.localPosition=new Vector3(0,.103f,-.035f);mount.localScale=new Vector3(.82f,.82f,.9f);
            Part("Optic receiver rail",transform,new Vector3(0,.0275f,-.035f),new Vector3(.042f,.04f,.204f),body);
            for(int side=-1;side<=1;side+=2)Part("Scope mounting clamp",transform,new Vector3(0,.065f,-.035f+side*.0585f),new Vector3(.043f,.038f,.022f),steel);
            Part("Scope tube",mount,Vector3.zero,new Vector3(.057f,.105f,.057f),body,PrimitiveType.Cylinder).transform.localRotation=Quaternion.Euler(90,0,0);
            // Tube 的 length 是半高：镜体总长约 0.21m，端面与镜片一起封闭。
            for(int side=-1;side<=1;side+=2)
            {
                Ring("Optic crown",mount,new Vector3(0,0,side*.105f),.041f,.029f,.028f,steel);
                Part("Optical lens",mount,new Vector3(0,0,side*.121f),new Vector3(.058f,.058f,.007f),glass,PrimitiveType.Sphere);
                Ring("Focus luminous seal",mount,new Vector3(0,0,side*.119f),.035f,.032f,.003f,energyFlow);
            }
            Part("Elevation turret",mount,new Vector3(0,.039f,0),new Vector3(.032f,.014f,.032f),body,PrimitiveType.Cylinder);
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Part("Turret grip flute",mount,new Vector3(Mathf.Cos(a)*.016f,.039f,Mathf.Sin(a)*.016f),new Vector3(.004f,.014f,.004f),steel);}
        }
        void SignatureBuild(WeaponDefinition weapon)
        {
            switch(weapon.Kind)
            {
                case WeaponKind.Sniper:
                    Silhouette="AWP-inspired precision rail rifle";
                    Hull("Continuous receiver backbone",transform,body,S(-.41f,-.045f,.068f,.125f),S(-.35f,-.04f,.066f,.12f),S(-.19f,-.025f,.05f,.065f),S(-.12f,-.015f,.066f,.08f),S(.13f,-.015f,.065f,.08f),S(.19f,-.008f,.055f,.055f));
                    Part("Recoil pad",transform,new Vector3(0,-.045f,-.413f),new Vector3(.068f,.125f,.013f),rubber);
                    Hull("Cheek riser",transform,rubber,S(-.36f,.027f,.06f,.024f),S(-.24f,.027f,.06f,.024f),S(-.19f,.012f,.045f,.015f));
                    TacticalGrip(WeaponKind.Sniper,-.13f,.05f);ProfileMagazine(WeaponKind.Sniper);Barrel(.17f,.59f,.026f);Charging(-.055f,.037f);MountedOptic();BodyPanel(.065f,-.1f,.125f,.004f);break;
                case WeaponKind.Pistol:
                    Silhouette="Desert Eagle-inspired angular energy pistol";
                    Hull("Continuous receiver backbone",transform,body,S(-.115f,0,.045f,.064f),S(-.09f,.004f,.052f,.074f),S(.11f,.004f,.05f,.072f),S(.18f,-.002f,.041f,.054f));
                    Bolt=Hull("Faceted slide",transform,steel,S(-.112f,.035f,.044f,.048f),S(-.075f,.041f,.048f,.055f),S(.15f,.034f,.046f,.05f),S(.19f,.027f,.037f,.042f)).transform;
                    PistolFrame();ProfileMagazine(WeaponKind.Pistol);Barrel(.16f,.215f,.025f);BodyPanel(.052f,-.09f,.12f,.016f);
                    for(int side=-1;side<=1;side+=2)for(int i=0;i<6;i++)Part("Slide serration",Bolt,new Vector3(side*.025f,.036f,-.093f+i*.008f),new Vector3(.002f,.029f,.003f),rubber);break;
                case WeaponKind.Rifle:
                    Silhouette="M4A4-inspired energy carbine";
                    Hull("Continuous receiver backbone",transform,body,S(-.36f,-.037f,.055f,.11f),S(-.29f,-.03f,.05f,.1f),S(-.22f,-.002f,.033f,.04f),S(-.1f,-.005f,.058f,.074f),S(.13f,-.005f,.057f,.075f),S(.3f,-.002f,.049f,.063f));
                    Part("Recoil pad",transform,new Vector3(0,-.037f,-.364f),new Vector3(.055f,.11f,.012f),rubber);
                    TacticalGrip(WeaponKind.Rifle,-.082f,.048f);ProfileMagazine(WeaponKind.Rifle);Barrel(.275f,.415f,.027f);Charging(-.08f,.033f);BodyPanel(.058f,-.09f,.125f,.012f);
                    for(int side=-1;side<=1;side+=2)for(int i=0;i<6;i++)Part("Handguard inset vent",transform,new Vector3(side*.025f,.002f,.15f+i*.023f),new Vector3(.003f,.022f,.013f),rubber);break;
                default:
                    Silhouette="MP5-inspired compact energy SMG";
                    Hull("Continuous receiver backbone",transform,body,S(-.3f,-.035f,.049f,.095f),S(-.23f,-.025f,.045f,.085f),S(-.16f,-.005f,.034f,.045f),S(-.09f,-.006f,.056f,.065f),S(.18f,-.005f,.05f,.065f));
                    Tube("Tubular upper receiver",new Vector3(0,.018f,.025f),.042f,.29f,body);
                    TacticalGrip(WeaponKind.Smg,-.075f,.045f);ProfileMagazine(WeaponKind.Smg);Barrel(.16f,.265f,.028f);Charging(.09f,.03f);BodyPanel(.052f,-.08f,.13f,.012f);break;
            }
            MachinedDetails(weapon.Kind);EnergyChassis(weapon.Kind);ReferenceFurniture(weapon.Kind);
            float casingWidth=weapon.Kind==WeaponKind.Pistol?.052f:weapon.Kind==WeaponKind.Sniper?.065f:weapon.Kind==WeaponKind.Rifle?.058f:.052f;
            for(int side=-1;side<=1;side+=2)
            {
                Part("Flush service panel",transform,new Vector3(side*casingWidth*.505f,-.012f,.018f),new Vector3(.002f,.022f,.073f),rubber);
                Part("Inset serial plate",transform,new Vector3(side*casingWidth*.525f,-.012f,.018f),new Vector3(.0015f,.013f,.056f),steel);
                for(int mark=0;mark<4;mark++)Part("Etched serial stroke",transform,new Vector3(side*casingWidth*.54f,-.012f,-.001f+mark*.01f),new Vector3(.001f,.006f,.002f),accent);
                for(int pin=0;pin<2;pin++)Part("Receiver captive pin",transform,new Vector3(side*casingWidth*.51f,-.023f,-.045f+pin*.11f),Vector3.one*.005f,steel,PrimitiveType.Sphere);
            }
            if(!FirstPerson)return;
            Part("Firing glove",transform,new Vector3(.01f,weapon.Kind==WeaponKind.Pistol?-.108f:-.12f,weapon.Kind==WeaponKind.Pistol?-.083f:-.1f),new Vector3(.065f,.065f,.08f),rubber,PrimitiveType.Capsule);
            SupportHand=Part("Support glove",transform,new Vector3(-.018f,-.052f,weapon.Kind==WeaponKind.Pistol?-.06f:.14f),new Vector3(.075f,.065f,.1f),rubber,PrimitiveType.Capsule).transform;
        }
        void SignatureKatana()
        {
            Silhouette="Energy katana";signatureMuzzle=.8f;
            var pivot=new GameObject("Katana grip assembly").transform;pivot.SetParent(transform,false);pivot.localRotation=Quaternion.Euler(-48,0,-12);
            Hull("Solid katana tang and handle",pivot,rubber,S(-.205f,0,.026f,.022f),S(-.18f,0,.031f,.025f),S(.08f,0,.031f,.025f),S(.108f,0,.028f,.023f));
            for(int i=0;i<11;i++)for(int side=-1;side<=1;side+=2)
                Part("Katana diagonal handle wrap",pivot,new Vector3(0,.014f+(side>0?.001f:0),-.17f+i*.024f),new Vector3(.034f,.003f,.007f),body).transform.localRotation=Quaternion.Euler(0,side*35,0);
            Part("Pommel ferrule",pivot,new Vector3(0,0,-.2f),new Vector3(.033f,.028f,.018f),steel);
            Part("Tsuba guard",pivot,new Vector3(0,0,.11f),new Vector3(.075f,.004f,.075f),body,PrimitiveType.Cylinder).transform.localRotation=Quaternion.Euler(90,0,0);
            Part("Blade collar",pivot,new Vector3(0,0,.13f),new Vector3(.014f,.038f,.033f),accent);
            Hull("Closed curved katana blade",pivot,steel,S(.13f,0,.007f,.033f),S(.28f,.002f,.007f,.034f),S(.48f,.009f,.006f,.033f),S(.68f,.021f,.005f,.03f),S(.83f,.039f,.004f,.025f),S(.89f,.055f,.001f,.002f));
            // 单侧细能量刃沿着同一弯曲曲线，与主体连续相接。
            Hull("Katana energy edge",pivot,energyFlow,S(.145f,-.015f,.0075f,.002f),S(.28f,-.014f,.0075f,.002f),S(.48f,-.0065f,.0065f,.002f),S(.68f,.007f,.0055f,.002f),S(.83f,.027f,.0045f,.002f),S(.887f,.054f,.0012f,.001f));
            KatanaEngraving(pivot);
            if(FirstPerson)Part("Katana firing glove",pivot,new Vector3(.005f,-.025f,-.025f),new Vector3(.065f,.055f,.1f),rubber,PrimitiveType.Capsule);
        }
    }
}





