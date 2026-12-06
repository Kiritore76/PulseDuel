using UnityEngine;

namespace PulseDuel
{
    public sealed partial class EquipmentModel
    {
        void TacticalGrip(WeaponKind kind,float z,float width)
        {
            bool sniper=kind==WeaponKind.Sniper,smg=kind==WeaponKind.Smg;
            float length=sniper?.139f:smg?.12f:.128f,lean=sniper?-.026f:smg?-.016f:-.032f;
            var grip=VerticalShell("Integrated grip",transform,rubber,S(0,0,width,.063f),S(.025f,-.003f,width*1.05f,.07f),S(length*.7f,lean*.65f,width,.062f),S(length,lean,width*.96f,.058f));grip.localPosition=new Vector3(0,-.025f,z);
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<7;i++)
                {
                    float t=(i+1)/8f;
                    Part("Grip chevron traction insert",transform,new Vector3(side*width*.505f,-.025f-length*t,z+lean*t),new Vector3(.002f,.003f,.044f),body).transform.localRotation=Quaternion.Euler(sniper?12:smg?-8:20,0,0);
                    Part("Grip power spine inset",transform,new Vector3(side*width*.51f,-.025f-length*t,z+lean*t-.023f),new Vector3(.002f,.009f,.003f),energyFlow);
                }
                Fastener(transform,new Vector3(side*width*.51f,-.025f-length*.8f,z+lean*.8f),.003f);
            }
            Part("Grip heel cap",transform,new Vector3(0,-.025f-length,z+lean),new Vector3(width+.002f,.009f,.058f),body);
            Part("Guard rear joint",transform,new Vector3(0,-.064f,z+.021f),new Vector3(.029f,.057f,.014f),body);
            Part("Guard lower bow",transform,new Vector3(0,-.094f,z+.066f),new Vector3(.029f,.01f,.095f),steel);
            Part("Guard front joint",transform,new Vector3(0,-.061f,z+.109f),new Vector3(.029f,.074f,.013f),body);
            Part("Trigger shoe",transform,new Vector3(0,-.064f,z+.055f),new Vector3(.01f,.037f,.012f),steel).transform.localRotation=Quaternion.Euler(-15,0,0);
        }
        void ShoulderPad(float z,float y,float width,float height)
        {
            for(int i=0;i<8;i++)Part("Shoulder pad molded rib",transform,new Vector3(0,y-height*.4f+i*height*.11f,z),new Vector3(width,.004f,.005f),rubber);
        }
        void ReferenceFurniture(WeaponKind kind)
        {
            switch(kind)
            {
                case WeaponKind.Sniper:
                    Hull("AWP contoured buttstock shell",transform,body,S(-.414f,-.043f,.069f,.124f),S(-.365f,-.03f,.071f,.115f),S(-.285f,-.022f,.061f,.084f),S(-.19f,-.023f,.05f,.061f));
                    ShoulderPad(-.422f,-.045f,.065f,.113f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        Part("Stock adjustment scale",transform,new Vector3(side*.035f,-.033f,-.355f),new Vector3(.002f,.013f,.032f),steel);
                        Part("Stock embedded energy stabilizer",transform,new Vector3(side*.034f,-.055f,-.335f),new Vector3(.002f,.005f,.079f),energyFlow);
                        Part("Forestock grip pad",transform,new Vector3(side*.032f,-.034f,.115f),new Vector3(.003f,.02f,.087f),rubber);
                    }
                    break;
                case WeaponKind.Rifle:
                    // M4 式伸缩托包裹后部承力芯；不是悬空肩托。
                    Hull("M4 telescoping stock cheek shell",transform,body,S(-.362f,-.027f,.065f,.12f),S(-.33f,-.015f,.064f,.105f),S(-.265f,.003f,.052f,.065f),S(-.235f,.001f,.042f,.045f));
                    Part("Stock cheek contact pad",transform,new Vector3(0,.026f,-.295f),new Vector3(.049f,.015f,.104f),rubber);
                    Part("Stock adjustment latch",transform,new Vector3(0,-.065f,-.285f),new Vector3(.037f,.016f,.058f),steel).transform.localRotation=Quaternion.Euler(-12,0,0);
                    ShoulderPad(-.373f,-.032f,.062f,.112f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        Part("Stock recessed adjustment track",transform,new Vector3(side*.031f,-.025f,-.311f),new Vector3(.002f,.016f,.062f),rubber);
                        Part("Stock powered buffer strip",transform,new Vector3(side*.032f,-.023f,-.311f),new Vector3(.0015f,.004f,.052f),energyFlow);
                        Fastener(transform,new Vector3(side*.033f,-.053f,-.34f),.004f);
                    }
                    break;
                case WeaponKind.Smg:
                    Hull("MP5 rounded fixed stock",transform,body,S(-.306f,-.034f,.055f,.105f),S(-.273f,-.024f,.053f,.103f),S(-.225f,-.012f,.047f,.072f),S(-.164f,-.005f,.035f,.044f));
                    Part("MP5 shoulder recoil pad",transform,new Vector3(0,-.034f,-.308f),new Vector3(.055f,.103f,.01f),rubber);ShoulderPad(-.315f,-.035f,.051f,.092f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        Part("MP5 stock side insert",transform,new Vector3(side*.025f,-.027f,-.26f),new Vector3(.002f,.033f,.043f),rubber);
                        Part("SMG recoil capacitor seam",transform,new Vector3(side*.026f,-.023f,-.26f),new Vector3(.002f,.004f,.036f),energyFlow);
                        Fastener(transform,new Vector3(side*.023f,-.005f,-.199f),.004f);
                    }
                    break;
                case WeaponKind.Pistol:
                    Hull("Desert Eagle slide sighting rib",Bolt,body,S(.025f,.063f,.018f,.005f),S(.16f,.059f,.017f,.006f),S(.188f,.049f,.014f,.004f));
                    for(int side=-1;side<=1;side+=2)
                    {
                        Part("Pistol beavertail shoulder",transform,new Vector3(side*.015f,-.022f,-.119f),new Vector3(.017f,.016f,.035f),body);
                        Part("Pistol grip medallion",transform,new Vector3(side*.026f,-.095f,-.08f),new Vector3(.002f,.016f,.014f),accent);
                        Part("Pistol grip medallion core",transform,new Vector3(side*.027f,-.095f,-.08f),new Vector3(.001f,.008f,.006f),energyFlow);
                    }
                    break;
            }
            // 真实通孔的环形制退器；侧面的暗槽用于表达加工细节。
            float end=signatureMuzzle-.024f;
            float radius=kind==WeaponKind.Sniper?.019f:kind==WeaponKind.Rifle?.02f:.018f;
            float length=kind==WeaponKind.Pistol?.022f:.044f;
            Ring("Bored energy muzzle brake",transform,new Vector3(0,0,end+.009f),radius,.009f,length,body);
            float front=end+.009f+length*.5f;
            Ring("Muzzle polished face bevel",transform,new Vector3(0,0,front),radius*.98f,.009f,.003f,steel);
            Ring("Muzzle accelerator exit seal",transform,new Vector3(0,0,front+.002f),radius*.76f,.0093f,.0015f,energyFlow);
            for(int side=-1;side<=1;side+=2)for(int i=0;i<3;i++)
            {
                Part("Muzzle brake recessed gas slot",transform,new Vector3(side*radius*.97f,0,end+.009f+(i-1)*length*.23f),new Vector3(.0015f,.009f,length*.12f),rubber);
                Part("Muzzle brake energy feed",transform,new Vector3(side*radius*.93f,.007f,end+.009f+(i-1)*length*.23f),new Vector3(.002f,.002f,length*.15f),energyFlow);
            }
            signatureMuzzle=front+.009f;
            if(kind!=WeaponKind.Pistol && kind!=WeaponKind.Smg)
            {
                // 顶部导能线沿机匣脊线铺设，避开狙击镜光轴与机械瞄具。
                float start=kind==WeaponKind.Sniper?-.1f:-.075f,finish=kind==WeaponKind.Rifle?.27f:.13f;
                float y=kind==WeaponKind.Sniper?.027f:kind==WeaponKind.Smg?.038f:.032f;
                for(int side=-1;side<=1;side+=2)Part("Receiver dorsal energy conduit",transform,new Vector3(side*.019f,y,(start+finish)*.5f),new Vector3(.003f,.002f,finish-start),energyFlow);
            }
        }
    }
}
