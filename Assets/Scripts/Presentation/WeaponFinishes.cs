using UnityEngine;
using System.Collections.Generic;

namespace PulseDuel
{
    public sealed partial class EquipmentModel
    {
        Material carbon;
        static readonly HashSet<string> compositePanels=new HashSet<string>
        {
            "Continuous receiver backbone","AWP contoured buttstock shell","M4 telescoping stock cheek shell",
            "MP5 rounded fixed stock","Stock sculpted side inlay","Tapered handguard inset panel",
            "Pistol sculpted grip panel","MP5 stock side insert","Flush service panel","Magazine floorplate",
            "Katana diagonal handle wrap"
        };
        Material Finish(string name,Color color,float finish,float metallic,float smoothness,float coat)
        {
            var shader=Resources.Load<Shader>("WeaponComposite");
            var material=new Material(shader){name=name};material.SetColor("_BaseColor",color);
            material.SetFloat("_Finish",finish);material.SetFloat("_Metallic",metallic);material.SetFloat("_Smoothness",smoothness);
            material.SetFloat("_Coat",coat);material.SetFloat("_PatternScale",finish<.5f?420:180);owned.Add(material);return material;
        }
        void BuildPremiumFinishes()
        {
            // 碳纤维为介电复合材料，金属零件单独使用高金属度，避免整枪像塑料或镜面。
            body=Finish("DLC titanium ceramic coating",new Color(.27f,.305f,.35f),2,.78f,.44f,.08f);
            steel=Finish("Satin brushed titanium",new Color(.52f,.57f,.63f),1,.92f,.61f,.04f);
            carbon=Finish("Clear coated 2x2 carbon twill",new Color(.19f,.215f,.245f),0,.04f,.57f,.48f);
        }
        void ApplyCompositePanels()
        {
            foreach(var renderer in GetComponentsInChildren<MeshRenderer>(true))
                if(compositePanels.Contains(renderer.gameObject.name))renderer.sharedMaterial=carbon;
        }
    }
}
