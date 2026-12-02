using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PulseDuel
{
    // 使用已安装的 Unity AI 模块；无需 NavMeshSurface 包或手动 Bake。
    public sealed class ArenaNavigation : MonoBehaviour
    {
        NavMeshData data;
        NavMeshDataInstance instance;
        public int AgentType { get; private set; }
        public bool Build(Transform environment)
        {
            if (NavMesh.GetSettingsCount() == 0)
            {
                Debug.LogError("PulseDuel: no navigation agent settings found.");
                return false;
            }
            var settings = NavMesh.GetSettingsByIndex(0);
            AgentType = settings.agentTypeID;
            settings.agentRadius = .45f; settings.agentHeight = 1.9f;
            settings.agentClimb = .3f; settings.agentSlope = 45;
            settings.overrideVoxelSize = true; settings.voxelSize = .15f;
            var sources = new List<NavMeshBuildSource>();
            foreach (var box in environment.GetComponentsInChildren<BoxCollider>())
            {
                if (!box.enabled || box.isTrigger) continue;
                if (box.name.StartsWith("Interior Stair ") && box.transform.parent.Find("Stair Navigation Ramp") != null) continue;
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    transform = box.transform.localToWorldMatrix * Matrix4x4.Translate(box.center),
                    size = box.size,
                    area = 0
                });
            }
            foreach (var ramp in environment.GetComponentsInChildren<Transform>())
                if (ramp.name == "Stair Navigation Ramp")
                    sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, transform = ramp.localToWorldMatrix,
                        size = Vector3.one, area = 0 });
            foreach (var collider in environment.GetComponentsInChildren<MeshCollider>())
            {
                if (!collider.enabled || collider.isTrigger || collider.sharedMesh == null) continue;
                sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh,
                    transform = collider.transform.localToWorldMatrix, sourceObject = collider.sharedMesh, area = 0 });
            }
            data = NavMeshBuilder.BuildNavMeshData(settings, sources,
                new Bounds(Vector3.up * 4, new Vector3(ArenaBuilder.Width + 6, 24, ArenaBuilder.Depth + 6)), Vector3.zero, Quaternion.identity);
            if (data == null) { Debug.LogError("PulseDuel: navigation bake failed."); return false; }
            instance = NavMesh.AddNavMeshData(data);
            return instance.valid;
        }
        void OnDestroy()
        {
            if (instance.valid) instance.Remove();
            if (data != null) Destroy(data);
        }
    }
}
