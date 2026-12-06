using UnityEngine;

namespace PulseDuel
{
    public sealed partial class EquipmentModel
    {
        // 小型机械件贴合已有封闭机匣。暗色凹槽是覆面，不切开承力主体。
        void Fastener(Transform parent,Vector3 position,float radius=.003f)
        {
            var pin=Part("Countersunk hex fastener",parent,position,new Vector3(radius*2,.0014f,radius*2),steel,PrimitiveType.Cylinder);
            pin.transform.localRotation=Quaternion.Euler(0,0,90);
            Part("Fastener drive slot",parent,position+Vector3.right*Mathf.Sign(position.x)*.001f,new Vector3(.001f,radius*.35f,radius*1.2f),rubber);
        }
        void Rail(float start,float end,float y)
        {
            Part("Dovetail rail foundation",transform,new Vector3(0,y,(start+end)*.5f),new Vector3(.028f,.009f,end-start),body);
            int count=Mathf.Max(2,Mathf.FloorToInt((end-start)/.014f));
            for(int i=0;i<count;i++)Part("Machined rail cross lug",transform,new Vector3(0,y+.005f,Mathf.Lerp(start+.005f,end-.005f,(float)i/(count-1))),new Vector3(.033f,.006f,.007f),steel);
        }
        void SidePort(float x,float y,float z,float length,Transform parent)
        {
            Part("Recessed ejection port bed",parent,new Vector3(x,y,z),new Vector3(.002f,.018f,length),rubber);
            Part("Ejection chamber polished bolt",parent,new Vector3(x+Mathf.Sign(x)*.0012f,y,z),new Vector3(.001f,.01f,length*.72f),steel);
            for(int side=-1;side<=1;side+=2)Part("Port machined lip",parent,new Vector3(x,y+side*.01f,z),new Vector3(.003f,.0025f,length+.004f),body);
        }
        void Selector(float x,float z)
        {
            Fastener(transform,new Vector3(x,-.018f,z),.005f);
            Part("Fire selector paddle",transform,new Vector3(x,-.023f,z-.008f),new Vector3(.004f,.006f,.021f),steel).transform.localRotation=Quaternion.Euler(22,0,0);
            for(int i=0;i<3;i++)Part("Selector index engraving",transform,new Vector3(x,-.006f,z-.01f+i*.009f),new Vector3(.0015f,.003f,.002f),i==1?accent:steel);
        }
        void MachinedDetails(WeaponKind kind)
        {
            switch(kind)
            {
                case WeaponKind.Sniper:
                    // AWP 式长机匣、枪机导轨、调节托腮板与折叠脚架。
                    Tube("Precision action sleeve",new Vector3(0,.012f,-.005f),.047f,.245f,steel);
                    SidePort(.025f,.017f,-.005f,.067f,transform);
                    for(int side=-1;side<=1;side+=2)
                    {
                        if(side<0)Hull("Stock sculpted side inlay",transform,rubber,S(-.382f,-.044f,.0685f,.064f),S(-.32f,-.039f,.067f,.06f),S(-.235f,-.03f,.055f,.028f));
                        Fastener(transform,new Vector3(side*.0345f,-.04f,-.325f),.004f);
                        Part("Cheek adjustment stem",transform,new Vector3(side*.018f,.013f,-.29f),new Vector3(.009f,.025f,.023f),steel);
                        Part("Bipod folding hinge",transform,new Vector3(side*.024f,-.024f,.165f),Vector3.one*.018f,steel,PrimitiveType.Sphere);
                        Part("Folded bipod leg",transform,new Vector3(side*.024f,-.027f,.225f),new Vector3(.012f,.013f,.13f),body);
                        Part("Bipod rubber foot",transform,new Vector3(side*.024f,-.027f,.286f),new Vector3(.016f,.017f,.017f),rubber);
                    }
                    var optic=transform.Find("Compact optic assembly");
                    for(int i=0;i<9;i++)Ring("Focus ring knurl groove",optic,new Vector3(0,0,-.087f+i*.0035f),.031f,.028f,.0015f,i%3==0?steel:rubber);
                    for(int side=-1;side<=1;side+=2)
                    {
                        Fastener(transform,new Vector3(side*.022f,.065f,-.0935f));Fastener(transform,new Vector3(side*.022f,.065f,.0235f));
                        for(int i=0;i<4;i++)Part("Scope etched range index",optic,new Vector3(side*.029f,.009f,-.084f+i*.008f),new Vector3(.001f,.005f,.0015f),accent);
                    }
                    Part("Windage turret neck",optic,new Vector3(.033f,.005f,0),new Vector3(.021f,.024f,.024f),steel,PrimitiveType.Sphere);
                    Part("Windage cap",optic,new Vector3(.043f,.005f,0),new Vector3(.009f,.026f,.026f),body);
                    break;
                case WeaponKind.Pistol:
                    // 套筒上的所有新部件都随 Bolt 运动，避免换弹时饰件留在原地。
                    SidePort(.024f,.043f,.044f,.048f,Bolt);
                    Part("Slide center sighting rib",Bolt,new Vector3(0,.063f,.035f),new Vector3(.012f,.004f,.227f),body);
                    Part("Rear sight dovetail",Bolt,new Vector3(0,.065f,-.089f),new Vector3(.044f,.007f,.019f),rubber);
                    for(int side=-1;side<=1;side+=2)
                    {
                        Part("Rear sight wing",Bolt,new Vector3(side*.012f,.072f,-.089f),new Vector3(.009f,.014f,.011f),body);
                        Part("Rear sight energy dot",Bolt,new Vector3(side*.012f,.073f,-.095f),new Vector3(.003f,.003f,.0015f),energyFlow);
                        for(int i=0;i<6;i++)Part("Forward slide scallop",Bolt,new Vector3(side*.023f,.038f,.096f+i*.009f),new Vector3(.002f,.022f,.003f),rubber).transform.localRotation=Quaternion.Euler(16,0,0);
                        Fastener(transform,new Vector3(side*.024f,-.13f,-.08f),.004f);
                    }
                    Part("Front sight pedestal",Bolt,new Vector3(0,.058f,.169f),new Vector3(.016f,.008f,.022f),body);
                    Part("Front fiber optic",Bolt,new Vector3(0,.065f,.169f),new Vector3(.004f,.006f,.013f),energyFlow);
                    Part("Hammer pivot housing",transform,new Vector3(0,.012f,-.12f),new Vector3(.027f,.031f,.027f),body);
                    Part("Skeleton hammer spur",transform,new Vector3(0,.035f,-.126f),new Vector3(.026f,.013f,.022f),steel);
                    Part("Slide release lever",transform,new Vector3(-.028f,-.018f,-.028f),new Vector3(.007f,.009f,.04f),steel);
                    Selector(-.028f,-.075f);
                    break;
                case WeaponKind.Rifle:
                    Rail(-.115f,.29f,.034f);SidePort(.03f,.008f,.003f,.067f,transform);Selector(-.03f,-.067f);
                    Tube("Buffer tube collar",new Vector3(0,-.002f,-.205f),.041f,.048f,steel);
                    for(int i=0;i<5;i++)Ring("Buffer locking serration",transform,new Vector3(0,-.002f,-.224f+i*.006f),.022f,.019f,.002f,body);
                    for(int side=-1;side<=1;side+=2)
                    {
                        if(side<0)Hull("Tapered handguard inset panel",transform,rubber,S(.135f,0,.056f,.024f),S(.17f,0,.054f,.032f),S(.285f,0,.0495f,.024f));
                        for(int i=0;i<7;i++)
                        {
                            Part("Handguard cooling slot",transform,new Vector3(side*Mathf.Lerp(.027f,.025f,i/6f),.001f,.15f+i*.021f),new Vector3(.002f,.014f,.009f),steel);
                            Part("Inset energy cooling slit",transform,new Vector3(side*.026f,-.013f,.15f+i*.021f),new Vector3(.002f,.0025f,.011f),energyFlow);
                        }
                        Fastener(transform,new Vector3(side*.028f,.018f,.142f));Fastener(transform,new Vector3(side*.025f,.015f,.278f));
                    }
                    Part("Forward assist housing",transform,new Vector3(.031f,.009f,-.062f),new Vector3(.025f,.025f,.036f),body);
                    Part("Forward assist button",transform,new Vector3(.043f,.009f,-.077f),Vector3.one*.018f,steel,PrimitiveType.Sphere);
                    Part("Magazine release button",transform,new Vector3(.032f,-.024f,.036f),new Vector3(.006f,.011f,.017f),steel);
                    Part("Folding front sight base",transform,new Vector3(0,.04f,.276f),new Vector3(.028f,.012f,.024f),body);
                    Part("Folded sight blade",transform,new Vector3(0,.049f,.257f),new Vector3(.008f,.009f,.047f),steel);
                    break;
                default:
                    Tube("MP5 cocking tube",new Vector3(-.012f,.038f,.067f),.018f,.205f,steel);
                    Part("Cocking tube welded bridge",transform,new Vector3(-.01f,.028f,.14f),new Vector3(.028f,.025f,.03f),body);
                    SidePort(.027f,.015f,.018f,.055f,transform);Selector(-.029f,-.067f);
                    Part("Drum sight welded saddle",transform,new Vector3(0,.046f,-.099f),new Vector3(.035f,.019f,.035f),body);
                    Part("Rotary rear sight drum",transform,new Vector3(0,.06f,-.099f),new Vector3(.028f,.011f,.028f),steel,PrimitiveType.Cylinder);
                    for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Part("Drum sight knurl",transform,new Vector3(Mathf.Cos(a)*.014f,.061f,-.099f+Mathf.Sin(a)*.014f),new Vector3(.003f,.01f,.003f),body);}
                    Part("Front sight welded tower",transform,new Vector3(0,.035f,.174f),new Vector3(.025f,.039f,.018f),body);
                    Ring("MP5 hooded front sight",transform,new Vector3(0,.06f,.174f),.018f,.0135f,.009f,steel);
                    Part("Front sight post",transform,new Vector3(0,.052f,.174f),new Vector3(.003f,.02f,.006f),energyFlow);
                    for(int side=-1;side<=1;side+=2)for(int i=0;i<8;i++)Part("Foregrip molded traction groove",transform,new Vector3(side*.0255f,-.012f,.072f+i*.012f),new Vector3(.002f,.021f,.003f),rubber);
                    break;
            }
        }
        void KatanaEngraving(Transform pivot)
        {
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<10;i++)Part("Tsuka inset diamond",pivot,new Vector3(side*.016f,0,-.165f+i*.024f),new Vector3(.0015f,.007f,.01f),accent).transform.localRotation=Quaternion.Euler(35,0,0);
                for(int i=0;i<6;i++)Part("Habaki engraved stroke",pivot,new Vector3(side*.0075f,.002f,.12f+i*.003f),new Vector3(.001f,.022f,.001f),rubber);
                if(side<0)Ring("Engraved tsuba rim",pivot,new Vector3(0,0,.111f),.035f,.031f,.002f,accent);
            }
        }
    }
}
