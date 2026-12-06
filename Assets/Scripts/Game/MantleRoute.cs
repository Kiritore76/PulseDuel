using UnityEngine;

namespace PulseDuel
{
    // AI 的明确攀爬边沿；上下端均通过 NavMesh 与胶囊体检查才会接入寻路。
    public sealed class MantleRoute : MonoBehaviour
    {
        [SerializeField] Vector3 bottom,top;
        public Vector3 Bottom=>transform.TransformPoint(bottom);
        public Vector3 Top=>transform.TransformPoint(top);
        public void Configure(Vector3 low,Vector3 high){bottom=transform.InverseTransformPoint(low);top=transform.InverseTransformPoint(high);}
        public bool Matches(Vector3 a,Vector3 b)=>
            Vector3.Distance(a,Bottom)<.8f && Vector3.Distance(b,Top)<.8f || Vector3.Distance(b,Bottom)<.8f && Vector3.Distance(a,Top)<.8f;
    }
}
