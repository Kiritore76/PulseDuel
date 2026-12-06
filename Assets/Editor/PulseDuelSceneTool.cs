using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PulseDuel.Editor
{
    public static class PulseDuelSceneTool
    {
        public const string ScenePath = "Assets/Scenes/PulseDuel_Riftworks.unity";
        [MenuItem("Pulse Duel/Create or Open Arena")]
        public static void CreateOrOpen()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorSceneManager.OpenScene(ScenePath);
                var arena = Object.FindAnyObjectByType<ArenaBuilder>();
                if (arena != null && arena.Environment != null && arena.EnsureLayoutUpgrades())
                {
                    // 场景保存前持久化程序化材质/法线贴图/网格，重启编辑器后仍可正确渲染。
                    ArenaArtTool.Apply();
                    EditorSceneManager.SaveScene(arena.gameObject.scene);
                }
                return;
            }
            CreateScene();
        }
        // 可从 Unity -batchmode -executeMethod 调用；绝不覆盖已有场景。
        public static void CreateScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null) return;
            System.IO.Directory.CreateDirectory("Assets/Materials/PulseDuel");
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Pulse Duel");
            var arena = root.AddComponent<ArenaBuilder>();
            var materials = arena.EnsureMaterials();
            for (int index = 0; index < materials.Length; index++)
            {
                var mat = materials[index];
                string path = "Assets/Materials/PulseDuel/" + mat.name + ".mat";
                var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (existing != null)
                {
                    var transientTexture = mat.GetTexture("_BaseMap");
                    if (transientTexture != null && !AssetDatabase.Contains(transientTexture)) Object.DestroyImmediate(transientTexture);
                    Object.DestroyImmediate(mat);
                    materials[index] = existing;
                    continue;
                }
                var texture = mat.GetTexture("_BaseMap");
                if (texture != null && !AssetDatabase.Contains(texture))
                    AssetDatabase.CreateAsset(texture, "Assets/Materials/PulseDuel/" + texture.name + ".asset");
                AssetDatabase.CreateAsset(mat, path);
            }
            arena.UseMaterials(materials);
            arena.BuildEnvironment();
            System.IO.Directory.CreateDirectory("Assets/Materials/PulseDuel/Meshes");
            AssetDatabase.Refresh();
            foreach (var filter in arena.Environment.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (mesh != null && !AssetDatabase.Contains(mesh))
                    AssetDatabase.CreateAsset(mesh, "Assets/Materials/PulseDuel/Meshes/" + mesh.name + ".asset");
            }
            root.AddComponent<RoundManager>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            // 保留模板场景，将游戏场景放在构建列表首位。
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                .Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("PulseDuel: arena scene generated successfully.");
        }
    }
}
