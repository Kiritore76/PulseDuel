using UnityEngine;

namespace PulseDuel
{
    public sealed partial class EquipmentModel
    {
        public string MagazineProfile {get;private set;}
        public Vector3 MagazineGripOffset {get;private set;}
        // Shell 的轴从 +Z 转为 -Y，截面的 Y 偏移对应前后弯曲量。
        Transform VerticalShell(string name,Transform parent,Material material,params Vector4[] sections)
        {
            var shell=Hull(name,parent,material,sections).transform;shell.localRotation=Quaternion.Euler(90,0,0);return shell;
        }
        void PistolFrame()
        {
            // 连续握把根部直接嵌入机匣，不再把通用步枪握把与外露电池叠在一起。
            var grip=VerticalShell("Continuous pistol grip frame",transform,body,S(0,0,.049f,.068f),S(.028f,-.004f,.048f,.071f),S(.09f,-.016f,.049f,.07f),S(.13f,-.023f,.047f,.064f));
            grip.localPosition=new Vector3(0,-.018f,-.065f);
            Hull("Pistol frame transition",transform,body,S(-.133f,-.018f,.043f,.035f),S(-.096f,-.017f,.051f,.042f),S(-.02f,-.018f,.049f,.039f),S(.075f,-.016f,.043f,.033f));
            Part("Guard rear joint",transform,new Vector3(0,-.06f,-.049f),new Vector3(.031f,.053f,.019f),body);
            Part("Guard lower bow",transform,new Vector3(0,-.087f,.005f),new Vector3(.032f,.012f,.105f),steel);
            Part("Guard front joint",transform,new Vector3(0,-.053f,.054f),new Vector3(.032f,.077f,.013f),body);
            Part("Trigger shoe",transform,new Vector3(0,-.056f,-.005f),new Vector3(.009f,.038f,.013f),steel).transform.localRotation=Quaternion.Euler(-15,0,0);
            {
                var panel=VerticalShell("Pistol sculpted grip panel",transform,rubber,S(.035f,-.005f,.049f,.054f),S(.075f,-.013f,.051f,.058f),S(.115f,-.021f,.049f,.052f));panel.localPosition=grip.localPosition;
                // 左右侧板由一个封闭壳体表示，避免重复网格。
                
                for(int row=0;row<8;row++)for(int face=-1;face<=1;face+=2)
                {
                    float d=.035f+row*.01f;
                    Part("Grip machined traction cut",transform,new Vector3(face*Mathf.Lerp(.0255f,.0245f,row/7f),-.018f-d,-.065f-d*.18f),new Vector3(.0018f,.003f,.043f),steel);
                    Part("Grip energy conductor",transform,new Vector3(face*.023f,-.018f-d,-.044f-d*.18f),new Vector3(.002f,.008f,.003f),energyFlow);
                }
            }
        }
        void ProfileMagazine(WeaponKind kind)
        {
            bool pistol=kind==WeaponKind.Pistol,smg=kind==WeaponKind.Smg,rifle=kind==WeaponKind.Rifle;
            MagazineProfile=pistol?"Grip-insert straight pistol magazine":smg?"MP5 curved narrow magazine":rifle?"STANAG curved rifle magazine":"AWP short box magazine";
            float length=pistol?.123f:smg?.19f:rifle?.17f:.085f;
            float width=pistol?.031f:smg?.027f:rifle?.037f:.043f;
            float depth=pistol?.044f:smg?.045f:rifle?.069f:.077f;
            float z=pistol?-.065f:smg?.025f:rifle?.035f:.005f;
            float bend=pistol?-.023f:smg?.051f:rifle?.033f:0;
            float top=pistol?-.034f:-.042f;
            MagazineGripOffset=new Vector3(0,-length*.7f,bend*.5f);
            Part("Magazine well collar",transform,new Vector3(0,pistol?-.144f:-.048f,pistol?-.088f:z),new Vector3(pistol?.05f:width+.014f,pistol?.014f:.027f,pistol?.062f:depth+.012f),body);
            Magazine=new GameObject("Detachable magazine").transform;Magazine.SetParent(transform,false);Magazine.localPosition=new Vector3(0,top,z);
            Vector4[] sections=new Vector4[9];
            for(int i=0;i<sections.Length;i++){float t=i/8f;sections[i]=S(t*length,bend*(pistol?t:t*t),width*(1-t*.07f),depth*(1-t*.08f));}
            VerticalShell("Energy cell solid spine",Magazine,steel,sections);
            Part("Magazine feed tower",Magazine,new Vector3(0,.004f,0),new Vector3(width*.9f,.015f,depth*.85f),body);
            for(int side=-1;side<=1;side+=2)
            {
                Part("Magazine feed lip",Magazine,new Vector3(side*width*.43f,.012f,0),new Vector3(.003f,.006f,depth*.8f),accent);
                for(int row=0;row<8;row++)
                {
                    float t=(row+.5f)/8,offset=bend*(pistol?t:t*t);
                    float x=side*width*(1-t*.07f)*.5f;
                    if(!pistol)
                    {
                        Part("Stamped magazine reinforcement",Magazine,new Vector3(x,-length*t,offset-depth*.28f),new Vector3(.002f,length*.11f,.004f),body).transform.localRotation=Quaternion.Euler(-Mathf.Atan(2*bend*t/length)*Mathf.Rad2Deg,0,0);
                        Part("Inset magazine energy window",Magazine,new Vector3(x,-length*t,offset+depth*.14f),new Vector3(.0017f,length*.105f,depth*.22f),cellFlow);
                    }
                    if(row<6)
                    {
                        float g=(row+1)/7f;
                        Vector3 p=pistol?new Vector3(side*(width*.5f+.002f),-length-.001f,bend-depth*.3f+row*depth*.12f):new Vector3(x+side*.001f,-length*g,bend*g*g+depth*.14f);
                        var gauge=Part("Cell charge segment",Magazine,p,pistol?new Vector3(.002f,.004f,.003f):new Vector3(.002f,.004f,depth*.18f),cellFlow);cellGauges.Add(gauge.GetComponent<Renderer>());
                    }
                }
                for(int i=0;i<3;i++)Part("Magazine witness recess",Magazine,new Vector3(side*width*.51f,-length*(.3f+i*.22f),bend*Mathf.Pow(.3f+i*.22f,2)-depth*.12f),new Vector3(.001f,.004f,.004f),rubber,PrimitiveType.Sphere);
            }
            Part("Magazine floorplate",Magazine,new Vector3(0,-length,bend),new Vector3(width+.007f,.011f,depth+.004f),body);
            Part("Floorplate energy seal",Magazine,new Vector3(0,-length-.004f,bend),new Vector3(width+.008f,.002f,depth+.005f),energyFlow);
            Part("Floorplate locking catch",Magazine,new Vector3(0,-length-.007f,bend-depth*.25f),new Vector3(.011f,.004f,.012f),steel);
        }
        void EnergyChassis(WeaponKind kind)
        {
            bool pistol=kind==WeaponKind.Pistol,sniper=kind==WeaponKind.Sniper,smg=kind==WeaponKind.Smg;
            float width=pistol?.052f:sniper?.065f:smg?.052f:.058f;
            float start=pistol?-.025f:sniper?-.09f:-.075f,end=pistol?.14f:sniper?.12f:smg?.14f:.28f;
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*width*.51f;
                // 分段母线、接头和陶瓷隔热座附着在机匣上，保持主轮廓纤细。
                for(int i=0;i<5;i++)
                {
                    float z=Mathf.Lerp(start,end,(i+.5f)/5);
                    Part("Reactor bus ceramic socket",transform,new Vector3(x,-.025f,z),new Vector3(.004f,.014f,.014f),rubber);
                    Part("Energy bus coupling",transform,new Vector3(x+side*.002f,-.025f,z),new Vector3(.002f,.008f,.009f),accent);
                    Part("Pulsed bus conductor",transform,new Vector3(x+side*.003f,-.025f,z),new Vector3(.0015f,.003f,(end-start)/5*.82f),energyFlow);
                }
                float coreZ=pistol?.1f:sniper?.09f:smg?.08f:.09f;
                Part("Induction chamber inset",transform,new Vector3(x,.012f,coreZ),new Vector3(.003f,.019f,.034f),rubber);
                for(int i=0;i<4;i++)Part("Induction chamber light louver",transform,new Vector3(x+side*.002f,.012f,coreZ-.012f+i*.008f),new Vector3(.002f,.012f,.003f),energyFlow).transform.localRotation=Quaternion.Euler(25,0,0);
            }
            if(sniper)
            {
                for(int i=0;i<6;i++)Ring("Barrel acceleration winding",transform,new Vector3(0,0,.24f+i*.047f),.0147f,.0128f,.003f,i%2==0?energyFlow:accent);
            }
        }
    }
}
