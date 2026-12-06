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
        readonly List<NavMeshLinkInstance> stairLinks = new List<NavMeshLinkInstance>();
        public int AgentType { get; private set; }
        public int MantleLinkCount {get;private set;}
        public bool Build(Transform environment)
        {
            if (NavMesh.GetSettingsCount() == 0)
            {
                Debug.LogError("PulseDuel: no navigation agent settings found.");
                return false;
            }
            var settings = NavMesh.GetSettingsByIndex(0);
            AgentType = settings.agentTypeID;
            settings.agentRadius = .36f; settings.agentHeight = 1.9f;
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
                {
                    var filter=ramp.GetComponent<MeshFilter>();
                    sources.Add(filter!=null && filter.sharedMesh!=null
                        ? new NavMeshBuildSource { shape=NavMeshBuildSourceShape.Mesh,transform=ramp.localToWorldMatrix,sourceObject=filter.sharedMesh,area=0 }
                        : new NavMeshBuildSource { shape=NavMeshBuildSourceShape.Box,transform=ramp.localToWorldMatrix,size=Vector3.one,area=0 });
                }
            foreach (var collider in environment.GetComponentsInChildren<MeshCollider>())
            {
                if (!collider.enabled || collider.isTrigger || collider.sharedMesh == null) continue;
                sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh,
                    transform = collider.transform.localToWorldMatrix, sourceObject = collider.sharedMesh, area = 0 });
            }
            data = NavMeshBuilder.BuildNavMeshData(settings, sources,
                new Bounds(Vector3.up * 7, new Vector3(ArenaBuilder.Width + 6, 32, ArenaBuilder.Depth + 6)), Vector3.zero, Quaternion.identity);
            if (data == null) { Debug.LogError("PulseDuel: navigation bake failed."); return false; }
            instance = NavMesh.AddNavMeshData(data);
            if(instance.valid)
            {
                foreach(var route in environment.GetComponentsInChildren<MantleRoute>())
                {
                    if(!NavMesh.SamplePosition(route.Bottom,out var low,.6f,NavMesh.AllAreas) ||
                        !NavMesh.SamplePosition(route.Top,out var high,.6f,NavMesh.AllAreas) ||
                        Mathf.Abs(low.position.y-route.Bottom.y)>.25f || Mathf.Abs(high.position.y-route.Top.y)>.25f)continue;
                    var link=NavMesh.AddLink(new NavMeshLinkData {startPosition=low.position,endPosition=high.position,
                        width=.65f,costModifier=-1,bidirectional=true,area=Mathf.Max(0,NavMesh.GetAreaFromName("Jump")),agentTypeID=AgentType});
                    if(NavMesh.IsLinkValid(link)){stairLinks.Add(link);MantleLinkCount++;}
                }
                // Authored connectors bridge voxel seams on stacked floors. Every connector follows a real stair or ramp crest.
                foreach(var ramp in environment.GetComponentsInChildren<Transform>())
                    if(ramp.name=="Stair Navigation Ramp" && ramp.GetComponent<MeshFilter>()!=null)
                    {
                        var a=ramp.TransformPoint(new Vector3(0,.5f,-.5f)); var b=ramp.TransformPoint(new Vector3(0,.5f,.5f));
                        var direction=Vector3.ProjectOnPlane(b-a,Vector3.up).normalized;
                        Connect(a-direction*.5f+Vector3.up*.05f,b+direction*.5f+Vector3.up*.05f);
                    }
            }
            return instance.valid;
        }
        void Connect(Vector3 from,Vector3 to)
        {
            if(!NavMesh.SamplePosition(from,out var a,.65f,NavMesh.AllAreas) || !NavMesh.SamplePosition(to,out var b,.65f,NavMesh.AllAreas) ||
                Mathf.Abs(a.position.y-from.y)>.3f || Mathf.Abs(b.position.y-to.y)>.3f) return;
            var path=new NavMeshPath();
            if(NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete) return;
            var link=NavMesh.AddLink(new NavMeshLinkData { startPosition=a.position,endPosition=b.position,width=.5f,costModifier=1,bidirectional=true,area=0,agentTypeID=AgentType });
            if(NavMesh.IsLinkValid(link)) stairLinks.Add(link);
        }
        void OnDestroy()
        {
            foreach(var link in stairLinks) if(NavMesh.IsLinkValid(link)) NavMesh.RemoveLink(link);
            if (instance.valid) instance.Remove();
            if (data != null) { if(Application.isPlaying) Destroy(data); else DestroyImmediate(data); }
        }
    }
}
