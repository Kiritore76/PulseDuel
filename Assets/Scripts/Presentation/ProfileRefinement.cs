using System.Collections.Generic;
using UnityEngine;

namespace PulseDuel
{
    public sealed partial class EquipmentModel
    {
        void RefineProfile(WeaponKind kind)
        {
            if(kind==WeaponKind.Pistol)
            {
                // 只压低上部总成，握把与弹匣插槽保持原尺寸；所有套筒附件一起缩放。
                var roots=new List<Transform>();foreach(Transform child in transform)roots.Add(child);
                var upper=new GameObject("Low profile pistol upper assembly").transform;upper.SetParent(transform,false);
                foreach(var child in roots)
                {
                    string n=child.name;
                    // 枪身可以降低，枪管与制退器仍保持圆形截面，仅同步轴线高度。
                    if(n.StartsWith("Muzzle") || n.StartsWith("Barrel") || n.StartsWith("Bored energy muzzle") || n=="Continuous barrel" || n=="Inset induction band")
                    {
                        child.localPosition+=Vector3.down*.0045f;continue;
                    }
                    if(n=="Continuous pistol grip frame" || n=="Pistol sculpted grip panel" || n.StartsWith("Grip ") || n.StartsWith("Guard ") || n=="Trigger shoe" || n.StartsWith("Pistol grip medallion") || n=="Magazine well collar" || child==Magazine || child==SupportHand || n=="Firing glove")continue;
                    child.SetParent(upper,false);
                }
                upper.localPosition=new Vector3(0,-.0045f,0);upper.localScale=new Vector3(1,.82f,1);
                return;
            }
            if(kind==WeaponKind.Rifle)DorsalRailDetails();
            if(kind==WeaponKind.Smg)SeatedSmgLighting();
        }
        void DorsalRailDetails()
        {
            // 导轨两侧的窄承载肩同时连接机匣和顶部附属结构。
            for(int side=-1;side<=1;side+=2)
            {
                if(side<0)Hull("Upper rail machined shoulder",transform,body,S(-.1f,.029f,.049f,.013f),S(.13f,.028f,.048f,.014f),S(.285f,.025f,.043f,.012f));
                for(int i=0;i<9;i++)
                {
                    float z=-.088f+i*.041f;
                    Part("Dorsal rail recessed index",transform,new Vector3(side*.021f,.036f,z),new Vector3(.004f,.0015f,.008f),rubber);
                    Part("Dorsal rail energy index",transform,new Vector3(side*.022f,.0365f,z),new Vector3(.002f,.001f,.004f),energyFlow);
                    if(i%2==0)Fastener(transform,new Vector3(side*.024f,.029f,z),.0025f);
                }
                Part("Rear rail reinforced hinge",transform,new Vector3(side*.013f,.043f,-.103f),new Vector3(.009f,.015f,.02f),steel);
            }
            Part("Folded rear sight bridge",transform,new Vector3(0,.048f,-.091f),new Vector3(.031f,.008f,.044f),body);
            Part("Rear sight inset emitter",transform,new Vector3(0,.0525f,-.091f),new Vector3(.011f,.0015f,.02f),energyFlow);
            Part("Rail diagnostic housing",transform,new Vector3(0,.045f,.073f),new Vector3(.022f,.009f,.038f),body);
            for(int i=0;i<4;i++)Part("Rail diagnostic charge tick",transform,new Vector3(0,.0505f,.061f+i*.008f),new Vector3(.013f,.0015f,.003f),energyFlow);
            for(int i=0;i<6;i++)Part("Upper handguard heat separator",transform,new Vector3(0,.031f,.155f+i*.021f),new Vector3(.04f,.003f,.004f),accent);
        }
        void SeatedSmgLighting()
        {
            // 旧灯条固定在 x=±.019、y=.038，超出圆管截面；改为有实心承座的侧槽。
            for(int side=-1;side<=1;side+=2)
            {
                if(side<0)Hull("SMG upper light mounting saddle",transform,body,S(-.075f,.025f,.038f,.018f),S(.02f,.025f,.037f,.018f),S(.14f,.024f,.034f,.018f));
                // 两条发光槽分别接入上圆管侧面，灯条内面与承座交叠。
                for(int i=0;i<6;i++)
                {
                    float z=-.061f+i*.033f,x=side*Mathf.Lerp(.0185f,.017f,i/5f);
                    Part("SMG seated energy strip",transform,new Vector3(x,.025f,z),new Vector3(.002f,.004f,.028f),energyFlow);
                    Part("SMG strip retaining lug",transform,new Vector3(x,.025f,z+.015f),new Vector3(.004f,.008f,.004f),steel);
                }
            }
            // 机匣侧面原能量线的前端也接入护木，消除微小悬空缝。
            for(int side=-1;side<=1;side+=2)
            {
                Part("SMG side light recessed carrier",transform,new Vector3(side*.025f,.012f,.025f),new Vector3(.005f,.011f,.226f),body);
                Part("SMG side light inset conductor",transform,new Vector3(side*.0278f,.012f,.025f),new Vector3(.0015f,.003f,.212f),energyFlow);
                for(int i=0;i<3;i++)Fastener(transform,new Vector3(side*.028f,.012f,-.073f+i*.098f),.0025f);
            }
        }
    }
}
