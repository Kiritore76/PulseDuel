using UnityEngine;

namespace PulseDuel
{
    public static class RuntimeMaterial
    {
        public static Material Create(string resource,string shaderName)
        {
            // 显式资源引用防止独立构建剔除仅由 Shader.Find 使用的 Shader。
            var prototype=Resources.Load<Material>("PulseDuelRuntimeShaders/"+resource);
            if(prototype!=null)return new Material(prototype);
            var shader=Shader.Find(shaderName);
            if(shader==null)throw new System.InvalidOperationException("Missing runtime shader material: "+resource+". Rebuild with Pulse Duel/Build Windows App.");
            return new Material(shader);
        }
    }
}
