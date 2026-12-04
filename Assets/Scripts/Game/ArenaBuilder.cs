using UnityEngine;

namespace PulseDuel
{
    public sealed class ArenaBuilder : MonoBehaviour
    {
        [SerializeField] Material floor, wall, cover, cyan, orange, metal;
        public const float Width = 72, Depth = 64;
        public static readonly Vector3 PlayerSpawn = new Vector3(-26, .1f, -23);
        public static readonly Vector3 EnemySpawn = new Vector3(26, .1f, 23);
        public static readonly Vector3 WestHighPoint = new Vector3(-13, 6.45f, 1.5f);
        public static readonly Vector3 EastHighPoint = new Vector3(13, 6.45f, -1.5f);
        public static bool ContainsFeet(Vector3 feet, float margin) =>
            Mathf.Abs(feet.x) < Width * .5f - .5f - margin && Mathf.Abs(feet.z) < Depth * .5f - .5f - margin && feet.y >= 0 && feet.y < 12;
        public Transform Environment => transform.Find("Arena Environment");
        public Material EnemyMaterial => orange;
        public Material MetalMaterial => metal;
        public Material CyanMaterial => cyan;
        public void UseMaterials(Material[] materials)
        {
            floor = materials[0]; wall = materials[1]; cover = materials[2];
            cyan = materials[3]; orange = materials[4]; metal = materials[5];
        }

        public Material[] EnsureMaterials()
        {
            if (floor == null)
            {
                floor = MakeMaterial("Floor", new Color(.23f, .3f, .35f));
                // 程序化网格纹理：演示 UV 采样与平铺，无需外部图片。
                var texture = new Texture2D(64, 64) { name = "Arena Grid", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                        texture.SetPixel(x, y, x < 2 || y < 2 ? new Color(.3f, .4f, .48f) : new Color(.7f, .77f, .82f));
                texture.Apply();
                floor.SetTexture("_BaseMap", texture);
                floor.SetTextureScale("_BaseMap", new Vector2(14, 14));
            }
            if (wall == null) wall = MakeMaterial("Wall", new Color(.64f, .72f, .77f));
            if (cover == null) cover = MakeMaterial("Cover", new Color(.24f, .36f, .43f));
            if (cyan == null) cyan = MakeMaterial("Cyan", new Color(.05f, .8f, 1), true);
            if (orange == null) orange = MakeMaterial("Enemy Orange", new Color(1, .25f, .06f));
            if (metal == null) metal = MakeMaterial("Weapon Metal", new Color(.07f, .1f, .15f));
            return new[] { floor, wall, cover, cyan, orange, metal };
        }
        static Material MakeMaterial(string name, Color color, bool emission = false)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
            material.SetFloat("_Smoothness", .25f);
            if (emission)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 2);
            }
            return material;
        }
        public static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }
        public void BuildEnvironment()
        {
            if (Environment != null)
            {
                if (Environment.Find("Riftworks Layout v3") != null) { EnsureLayoutUpgrades(); return; }
                if (!Application.isPlaying) return;
                // 旧场景文件原样保留；Play 时隐藏旧布局并生成新地图，停止后自动恢复。
                var legacy = Environment;
                legacy.gameObject.SetActive(false); legacy.name = "Legacy Arena (inactive)";
            }
            EnsureMaterials();
            var root = new GameObject("Arena Environment").transform;
            root.SetParent(transform, false);
            RiftworksArena.Build(root, floor, wall, cover, cyan, metal);
            ArenaArt.Apply(root);
            ArenaDetailPass.Apply(root);
            ArenaGraffiti.Apply(root);
            ArenaRenderPolish.Ensure(root);
        }
        public bool EnsureLayoutUpgrades()
        {
            EnsureMaterials();
            bool changed = RiftworksArena.StabilizeRoofs(Environment);
            changed |= CentralTower.Ensure(Environment, metal, wall, cover, cyan);
            changed |= ArenaArt.Apply(Environment);
            changed |= ArenaDetailPass.Apply(Environment);
            changed |= ArenaGraffiti.Apply(Environment);
            ArenaArt.ConfigureLighting(Environment);
            changed |= ArenaRenderPolish.Ensure(Environment);
            return changed;
        }
        void RotatedBox(string name, Transform parent, Vector3 position, Vector3 scale, float yaw)
        {
            Box(name, parent, position, scale, cover).transform.localRotation = Quaternion.Euler(0, yaw, 0);
        }
        void Rock(Transform parent, Vector3 position, string name, float mirror)
        {
            var vertices = new Vector3[13];
            var triangles = new System.Collections.Generic.List<int>();
            float[] radii = { 1.8f, 1.2f, 1.6f, 1.35f, 1.9f, 1.1f };
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3;
                vertices[i] = new Vector3(Mathf.Cos(angle) * radii[i] * mirror, 0, Mathf.Sin(angle) * radii[i]);
                vertices[i + 6] = vertices[i] * .65f + Vector3.up * (1.35f + i % 3 * .2f);
            }
            vertices[12] = new Vector3(0, 1.8f, 0);
            for (int i = 0; i < 6; i++)
            {
                int j = (i + 1) % 6;
                triangles.AddRange(new[] { i, i + 6, j, j, i + 6, j + 6, i + 6, 12, j + 6 });
            }
            if (mirror < 0) for (int i = 0; i < triangles.Count; i += 3)
                (triangles[i], triangles[i + 1]) = (triangles[i + 1], triangles[i]);
            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles.ToArray() };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            go.transform.SetParent(parent, false); go.transform.localPosition = position;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = cover;
            go.GetComponent<MeshCollider>().sharedMesh = mesh;
        }
        public FirstPersonController CreatePlayer(Transform parent)
        {
            var go = new GameObject("Player");
            go.layer = 2;
            go.transform.SetParent(parent, false);
            go.transform.position = PlayerSpawn;
            go.transform.rotation = Quaternion.Euler(0, 35, 0);
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = .35f; cc.center = new Vector3(0, .9f, 0);
            cc.stepOffset = .3f; cc.skinWidth = .04f;
            var cameraObject = new GameObject("First Person Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(go.transform, false);
            cameraObject.transform.localPosition = new Vector3(0, 1.6f, 0);
            var view = cameraObject.AddComponent<Camera>();
            view.fieldOfView = 75; view.nearClipPlane = .05f; view.farClipPlane = 150;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.065f, .12f, .17f);
            view.farClipPlane = 300;
            ArenaAtmosphere.Camera(view);
            cameraObject.AddComponent<AudioListener>();
            var player = go.AddComponent<FirstPersonController>();
            player.Initialize(view);
            return player;
        }
        public Health CreateEnemy(Transform parent, WeaponDefinition weapon = null)
        {
            var go = new GameObject("Training Robot");
            go.transform.SetParent(parent, false);
            go.transform.position = EnemySpawn;
            var collider = go.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0, .95f, 0); collider.height = 1.9f; collider.radius = .45f;
            Cosmetic("Body", go.transform, new Vector3(0, 1, 0), new Vector3(.75f, .85f, .5f), orange);
            Cosmetic("Head", go.transform, new Vector3(0, 1.65f, 0), new Vector3(.55f, .4f, .45f), metal);
            Cosmetic("Visor", go.transform, new Vector3(0, 1.65f, .235f), new Vector3(.4f, .12f, .03f), cyan);
            Cosmetic("Left Leg", go.transform, new Vector3(-.22f, .3f, 0), new Vector3(.25f, .6f, .3f), metal);
            Cosmetic("Right Leg", go.transform, new Vector3(.22f, .3f, 0), new Vector3(.25f, .6f, .3f), metal);
            Cosmetic("Left Arm", go.transform, new Vector3(-.49f, 1.02f, 0), new Vector3(.22f, .65f, .3f), orange);
            Cosmetic("Right Arm", go.transform, new Vector3(.49f, 1.02f, 0), new Vector3(.22f, .65f, .3f), orange);
            WeaponModels.Build(go.transform, weapon ?? WeaponCatalog.Get(WeaponKind.Rifle), metal, cyan, false, out _, out _);
            var health = go.AddComponent<Health>();
            go.AddComponent<Armor>();
            go.AddComponent<HitboxRig>().Initialize();
            go.AddComponent<EnemyHitFeedback>();
            return health;
        }
        public Rifle CreateRifle(FirstPersonController player, WeaponDefinition weapon = null)
        {
            weapon = weapon ?? WeaponCatalog.Get(WeaponKind.Rifle);
            var model = WeaponModels.Build(player.View.transform, weapon, metal, cyan, true, out var muzzle, out var flash);
            var rifle = player.gameObject.AddComponent<Rifle>();
            rifle.Initialize(player, model, muzzle, flash, weapon);
            return rifle;
        }
        static GameObject Cosmetic(string name, Transform parent, Vector3 position, Vector3 scale, Material mat)
        {
            var go = Box(name, parent, position, scale, mat);
            go.GetComponent<Collider>().enabled = false;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.layer = 2;
            return go;
        }
    }
}
