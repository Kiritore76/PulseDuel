using UnityEngine;

namespace PulseDuel
{
    // 仅视觉抛物线，不添加伤害或碰撞体；游戏暂停时同步冻结，回合结束一起清理。
    public sealed class DroppedEnergyCell : MonoBehaviour
    {
        Vector3 velocity;float age;
        readonly System.Collections.Generic.Dictionary<Material,Material> snapshots=new System.Collections.Generic.Dictionary<Material,Material>();
        public void Initialize(Vector3 direction)
        {
            velocity=direction;
            // 脱离后的旧匣保存自身能量状态，不随枪中新匣补满而重新充能。
            foreach(var renderer in GetComponentsInChildren<Renderer>(true))
            {
                var source=renderer.sharedMaterial;
                if(source!=null && source.shader.name=="PulseDuel/WeaponEnergyFlow")
                {
                    if(!snapshots.TryGetValue(source,out var copy)){copy=new Material(source);snapshots.Add(source,copy);}
                    renderer.sharedMaterial=copy;
                }
            }
        }
        void Update()
        {
            age+=Time.deltaTime;velocity+=Vector3.down*9.8f*Time.deltaTime;
            transform.position+=velocity*Time.deltaTime;transform.Rotate(new Vector3(160,110,75)*Time.deltaTime,Space.Self);
            if(age>3 || transform.position.y<-.7f)Destroy(gameObject);
        }
        void OnDestroy(){foreach(var material in snapshots.Values)if(material!=null)Destroy(material);}
    }
}
