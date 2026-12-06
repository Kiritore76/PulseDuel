using UnityEngine;

namespace PulseDuel
{
    // 高台、集装箱允许从地面直接攀上；普通建筑立面不因此变成无限攀墙。
    public sealed class ClimbableSurface : MonoBehaviour
    {
        [SerializeField] float height=3;
        public float Height=>height;
        public void Configure(float value){height=value+.16f;}
    }
}
